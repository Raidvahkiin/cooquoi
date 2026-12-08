# E02 — Findings

Verified on 2026-12-08 under `aspire start`, signed in as `dev@cooquoi.local` through the API only: `scripts/verify-foodventory.sh` (curl + jq), exit 0, every step prints its check. Passed on a clean database and on four reruns against existing stock (assertions use deltas and totals read just before the step).

## Token path (E02 open question E02-OQ1)

- Dev-only public client `cooquoi-dev-cli` in `aspire/keycloak/realms/cooquoi-realm.json`, password grant, audience mapper `cooquoi-api`. Keycloak imports one realm file, and the dev users file only imports users, so the client lives in the realm file and is switched on by the placeholder `${COOQUOI_DEV_CLI_ENABLED:false}`, which `Identity.cs` sets to `true` only in development. Without it the client is disabled.
- The password is the Aspire parameter `dev-user-password`; the script reads it from `COOQUOI_DEV_PASSWORD`. `aspire describe` masks parameter values, so take it from the parameter's source (user secrets or the default).
- The script also needs `KEYCLOAK_URL`: Aspire gives Keycloak two ports and the realm answers on the second one listed by `aspire describe` (ports change on every start). The API is `https://localhost:7281` (not :5281).

## Data reset (E02 open question E02-OQ3)

The dev Postgres volume predated E02.S02: the API failed to start (`42P07 relation "pantries" already exists`, Foodventory migration). The volume was deleted by the user, then the fresh database got the default Fridge, Freezer and Dry goods after `POST /v1/me:sign-in`.

## What worked

- Restock: milk `printed` + `expiryMissing`, zucchini `estimated` + proposed date, rice `longLife`. `stock-items?pantryId=none` lists them with suggested Pantry aggregates.
- Move whole with date (`manual` source), split 400 g to the Freezer (600 g remain), put away, consume with shortfall (1000 g), threshold with `If-Match` (`version` from `GET /v1/stock/{id}`), low list.
- `GET /v1/stock/summary`: milk `expiringAmount` +1000 ml, rice `low` with `unknownExpiryAmount` 0, `stateHash` present and identical on a repeat call.

## Surprises and follow-ups (bugs are not fixed here)

1. **Default Pantry aggregates appear after sign-in, not with it.** `POST /v1/me:sign-in` answers 204 and `GET /v1/pantries` right after returns `[]`; the pantries show up a moment later (created by the `HouseholdCreated` event). The script polls. A client that lists pantries immediately after the first sign-in sees none: decide whether that is acceptable.
2. **A split-off item loses the proposed expiry date.** Moving 400 g of an `estimated` item to another Pantry aggregate gives a moved item with `expiryMissing: true` and no `expiry`, while the remainder keeps the proposed date. Likely a bug in `MoveItem` (split path): follow-up task.
3. **A split keeps the entered unit** (0.4 kg, not 400 g); `normalized` has the grams. Fine, but clients must compare `normalized`.
4. **Malformed body gives an uncatalogued problem.** A body that cannot be deserialised (`pantryId` missing on a put-away line) answers 400 `https://httpstatuses.com/400` "Invalid JSON format", with no `code`. Follow-up: map to a catalogued validation error.
5. **`StockRunningLow` is not observable through the API**, so step 6 asserts the `low` state through the low list and the summary only.
6. **Foodpedia seed has no carrots**: zucchini stands in for the plan's carrots. The API logs a Wolverine warning (`RejectUnparseableQueryValues` is false: a bad `?page=abc` binds the default); follow-up to set it to true.
7. Docs: `dotnet/AGENTS.md` says API `:5281`; under Aspire it is `https://localhost:7281`.
