# E04.S01.T01 — Confirm the licence, import script to a staging file

## Goal

A one-shot import script turns an open food list into a staging file of ~1,000 candidate ingredients in the seed shape, with French names (and en/vi where the source has them), after the licence is confirmed.

## Read only

- [epic](../epic.md) open question OQ1
- `dotnet/src/Cooquoi.Context.Foodpedia/Persistence/Seed/SeedFile.cs:8-21` (seed shape)
- `dotnet/src/Cooquoi.Context.Foodpedia/Persistence/Seed/foodpedia-seed.json` (first two ingredients, the `tags` list)
- `AGENTS.md` "Tooling" (Node pinned in `.node-version`)

## Reference

- Output shape = `SeedFile.cs:8-21`: `code`, `baseUnit`, `names` per locale (primary + synonyms), `tags`, `conversions?`, `expiryKind`, `shelfLife?`. Leave fields the source lacks empty; T02 fills them.
- Candidates: CIQUAL table (ANSES, data.gouv.fr; French names, food groups that map to `category:` tags) and Wikidata (CC0; en/vi labels by matching the French label). Keep raw ingredients a household buys; drop composite dishes and duplicates by preparation ("cuit", "cru", "en conserve" collapse into one ingredient).
- Script: plain Node ESM in `scripts/foodpedia-catalogue/import.mjs` (built-in `fetch`, no dependency), not an Nx project; add the folder to knip's ignore if `pnpm nx run @cooquoi/monorepo:knip` flags it. Output `scripts/foodpedia-catalogue/staging.json` (committed: T02 works from it). The downloaded dataset is not committed.

## Skills

none (no C#, no webapp)

## Model

sonnet

## Lookups

- Licence pages: the CIQUAL dataset page on data.gouv.fr (licence name, attribution text) and Wikidata's CC0 statement. Answer: licence + attribution line.

## Out of scope

AI fill and review (T02); seed file and seeder (T02, T03).

## Subtasks

- [x] T01.1 Confirm each source's licence and record it in the epic's OQ1 row (**Decided** + date) with the attribution line; stop and report if a licence forbids redistribution
- [x] T01.2 Ask the user before downloading the dataset (name, source, size); keep it out of git
- [x] T01.3 `import.mjs`: filter, collapse, map food groups to `category:` tags, generate `code`s (kebab-case English, no clash with the 12 existing codes)
- [x] T01.4 Run it; `staging.json` holds 900–1,100 candidates with `fr` names

## Done when

`node scripts/foodpedia-catalogue/import.mjs <dataset path> && node -e "const s=require('./scripts/foodpedia-catalogue/staging.json');console.log(s.ingredients.length)"` prints 900–1,100, and the epic's OQ1 row is **Decided**.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`chore(foodpedia): catalogue import script (E04.S01.T01)`), stop.

Status: done

Report:
Ciqual 2025 (Etalab 2.0) confirmed and attributed in `docs/attribution.md`; OQ1 Decided. `scripts/foodpedia-catalogue/import.mjs` writes `staging.json` with 951 candidates (fr + en names from Ciqual, `category:` tag, `expiryKind` empty). Wikidata en/vi labels not fetched: left to T02 (vi is empty).
