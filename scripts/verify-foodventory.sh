#!/usr/bin/env bash
# Exercises Foodventory through the API only, under `aspire start` (E02.S08.T03).
# Needs: curl, jq. Env: COOQUOI_DEV_PASSWORD (the dev-user-password parameter, never committed),
#   KEYCLOAK_URL (the Keycloak URL that answers /realms/cooquoi; see `aspire describe`),
#   API_URL (default https://localhost:7281).
# Tolerates existing stock: assertions use deltas or the totals read just before the step.
set -euo pipefail
: "${COOQUOI_DEV_PASSWORD:?set COOQUOI_DEV_PASSWORD}" "${KEYCLOAK_URL:?set KEYCLOAK_URL}"
API=${API_URL:-https://localhost:7281}
uuid() { cat /proc/sys/kernel/random/uuid; }
step() { printf '\n== %s\n' "$*"; }
ok() { printf '   ok: %s\n' "$*"; }
fail() { printf '   FAIL: %s\n' "$*" >&2; exit 1; }
check() { local msg=$1; shift; jq -e "$@" >/dev/null <<<"$BODY" && ok "$msg" || { printf '%s\n' "$BODY" | head -c 1500 >&2; fail "$msg"; }; }

# -k: the Aspire dev certificate is not trusted by curl
TOKEN=$(curl -sk --fail-with-body -m 30 "$KEYCLOAK_URL/realms/cooquoi/protocol/openid-connect/token" \
  -d grant_type=password -d client_id=cooquoi-dev-cli -d username=dev@cooquoi.local \
  --data-urlencode "password=$COOQUOI_DEV_PASSWORD" | jq -r .access_token)
# api METHOD PATH [JSON]: sets BODY; POSTs carry a fresh Idempotency-Key.
api() {
  local method=$1 path=$2 data=${3:-} etag=${4:-} out
  local args=(-sk -m 60 -X "$method" -H "Authorization: Bearer $TOKEN" -w '\n%{http_code}')
  [[ $method == POST ]] && args+=(-H "Idempotency-Key: $(uuid)")
  [[ -n $etag ]] && args+=(-H "If-Match: \"$etag\"")
  [[ -n $data ]] && args+=(-H 'Content-Type: application/json' -d "$data")
  out=$(curl "${args[@]}" "$API$path")
  STATUS=${out##*$'\n'}; BODY=${out%$'\n'*}
  [[ $STATUS =~ ^2 ]] || { printf '%s %s -> %s\n%s\n' "$method" "$path" "$STATUS" "$BODY" >&2; fail "unexpected status"; }
}
ingredient() { api GET "/v1/ingredients?q=$1"; jq -r --arg c "$1" '.items[]|select(.code==$c)|.id' <<<"$BODY"; }
summary_of() { api GET /v1/stock/summary; jq -c --arg id "$1" '(.ingredients[]|select(.ingredientId==$id)) // {total:0,expiringAmount:0,unknownExpiryAmount:0}' <<<"$BODY"; }
IN_2_DAYS=$(date -d '+2 days' +%F)

step "1 sign in, default Pantry aggregates (created by an event: poll)"
api POST /v1/me:sign-in
for _ in $(seq 1 20); do api GET /v1/pantries; [[ $(jq '.pantries|length' <<<"$BODY") -ge 3 ]] && break; sleep 1; done
check "Fridge, Freezer, Dry goods exist" '[.pantries[].name]|contains(["Fridge","Freezer","Dry goods"])'
pid() { jq -r --arg n "$1" '.pantries[]|select(.name==$n)|.id' <<<"$BODY"; }
FRIDGE=$(pid Fridge); FREEZER=$(pid Freezer); DRY=$(pid "Dry goods")

# Foodpedia seed has no carrots: zucchini (g, estimated) stands in.
MILK=$(ingredient milk); ZUC=$(ingredient zucchini); RICE=$(ingredient white-rice)
[[ -n $MILK && -n $ZUC && -n $RICE ]] || fail "seed ingredients missing"
MILK_BEFORE=$(summary_of "$MILK"); ZUC_BEFORE=$(summary_of "$ZUC"); RICE_BEFORE=$(summary_of "$RICE")
ZUC_PRE=$(jq .total <<<"$ZUC_BEFORE"); RICE_PRE=$(jq .total <<<"$RICE_BEFORE")

step "2 restock milk 1 l, zucchini 1 kg, white rice 2 kg"
M_ITEM=$(uuid); Z_ITEM=$(uuid); R_ITEM=$(uuid)
api POST /v1/stock:restock "$(jq -n --arg m "$M_ITEM" --arg z "$Z_ITEM" --arg r "$R_ITEM" --arg mi "$MILK" --arg zi "$ZUC" --arg ri "$RICE" \
  '{lines:[{stockItemId:$m,ingredientId:$mi,amount:1,unit:"l"},{stockItemId:$z,ingredientId:$zi,amount:1,unit:"kg"},{stockItemId:$r,ingredientId:$ri,amount:2,unit:"kg"}]}')"
check "milk: printed kind, no date, expiryMissing" --arg id "$M_ITEM" '.items[]|select(.id==$id)|.expiryKind=="printed" and .expiryMissing==true'
check "zucchini: estimated, proposed date" --arg id "$Z_ITEM" '.items[]|select(.id==$id)|.expiryKind=="estimated" and .expiry.source=="proposed"'
check "rice: longLife" --arg id "$R_ITEM" '.items[]|select(.id==$id)|.expiryKind=="longLife"'

step "3 items still to put away, with suggested Pantry aggregates"
api GET "/v1/stock-items?pantryId=none"
check "our 3 items listed, each with a suggestion" --arg a "$M_ITEM" --arg b "$Z_ITEM" --arg c "$R_ITEM" \
  '[.items[]|select(.id==$a or .id==$b or .id==$c)|select(.suggestedPantryId!=null)]|length==3'

step "4 move milk to the Fridge (+2 days), split 400 g of zucchini to the Freezer, rest to the Fridge"
api POST "/v1/stock-items/$M_ITEM:move" "$(jq -n --arg p "$FRIDGE" --arg d "$IN_2_DAYS" '{pantryId:$p,expiry:$d}')"
check "milk in the Fridge with the date" --arg p "$FRIDGE" --arg d "$IN_2_DAYS" '.moved.pantryId==$p and .moved.expiry.date==$d and .moved.expiry.source=="manual"'
SPLIT=$(uuid)
api POST "/v1/stock-items/$Z_ITEM:move" "$(jq -n --arg p "$FREEZER" --arg s "$SPLIT" '{pantryId:$p,amount:400,unit:"g",splitStockItemId:$s}')"
check "400 g moved to the Freezer, 600 g remain" --arg p "$FREEZER" --arg s "$SPLIT" \
  '.moved.id==$s and .moved.pantryId==$p and .moved.normalized.amount==400 and .remainder.normalized.amount==600'
api POST "/v1/stock-items/$Z_ITEM:move" "$(jq -n --arg p "$FRIDGE" '{pantryId:$p}')"
check "rest in the Fridge" --arg p "$FRIDGE" '.moved.pantryId==$p'
api POST "/v1/stock-items:put-away" "$(jq -n --arg r "$R_ITEM" --arg p "$DRY" '{lines:[{stockItemId:$r,pantryId:$p}]}')"
check "rice put away" --arg r "$R_ITEM" '[.stocks[].items[]|select(.id==$r)|.pantryId!=null]|any'

step "5 consume 1000 g more zucchini than exists: shortfall 1000 g, our items leave"
EXPECT=1000
api POST "/v1/stock/$ZUC:consume" "{\"amount\":$(jq -n --argjson pre "$ZUC_PRE" '$pre+2000'),\"unit\":\"g\"}"
SHORT=$(jq '(.shortfall // empty) | if .unit=="kg" then .amount*1000 else .amount end' <<<"$BODY")
jq -ne --argjson s "${SHORT:-0}" --argjson e "$EXPECT" '$s==$e' >/dev/null && ok "shortfall ${SHORT:-0} g" || fail "shortfall ${SHORT:-none}, expected $EXPECT"
check "our zucchini items are depleted" --arg a "$Z_ITEM" --arg b "$SPLIT" '[.consumed[]|select(.stockItemId==$a or .stockItemId==$b)|.depleted]|all'

step "6 rice low threshold (3000 g on a clean database)"
api GET "/v1/stock/$RICE"; RICE_VERSION=$(jq .version <<<"$BODY")
LOW=$(jq -n --argjson pre "$RICE_PRE" '$pre+3000') # 3000 g on a clean database; above the total after earlier runs
api POST "/v1/stock/$RICE:set-threshold" "{\"low\":$LOW}" "$RICE_VERSION"
api GET /v1/stock/low
check "rice in the low list" --arg id "$RICE" '[.items[]|select(.ingredientId==$id and .state=="low")]|length==1'

step "7 stock summary"
api GET /v1/stock/summary
check "stateHash present" '.stateHash|length>0'
HASH=$(jq -r .stateHash <<<"$BODY")
MILK_AFTER=$(summary_of "$MILK"); RICE_AFTER=$(summary_of "$RICE")
jq -ne --argjson b "$MILK_BEFORE" --argjson a "$MILK_AFTER" '$a.expiringAmount-$b.expiringAmount==1000' >/dev/null && ok "milk expiringAmount +1000 ml" || fail "milk expiring delta"
jq -ne --argjson a "$RICE_AFTER" --argjson pre "$RICE_PRE" '$a.total-$pre==2000 and $a.unknownExpiryAmount==0 and $a.expiringAmount==0 and $a.state=="low"' >/dev/null && ok "rice +2000 g, unknown 0, expiring 0, state low" || fail "rice summary: $RICE_AFTER"
api GET /v1/stock/summary
check "repeat gives the same stateHash" --arg h "$HASH" '.stateHash==$h'
printf '\nALL STEPS PASSED\n'
