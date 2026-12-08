Cleanup pass after story <E0n.S0n>. Follow the worker rules of the backlog-run skill.

Goal: the code the story touched is clean, readable and free of dead code, with no change in behaviour.
Scope: `git diff --stat <range>` (the story's commit range, given by the parent), plus 2 levels of neighbours (the `refactor` skill's boy-scout scope).
Skills: refactor (always); dotnet-review or webapp-review as a checklist for the area touched.
Read only: the changed files, `docs/backlog/debt.md`, the `AGENTS.md` of each area.
Model: sonnet

Do:
- [ ] Refactor the scope: dead code, pass-through layers, duplication, unclear names, long methods, missing `shortcut:` triggers.
- [ ] Work the `quick` items of `docs/backlog/debt.md` (≤~10 tool calls each); tick them with the commit.
- [ ] Add what you found but could not fix to `debt.md` (one line each: where, what, size `quick | story`, why not now). A `story`-sized item that blocks upcoming work: say so in the report.
- [ ] Run `grep -rn 'shortcut:' dotnet/src ts/apps ts/libs` and add any shortcut missing from `debt.md`.

Out of scope: behaviour changes (debt items may add tests, constants or doc fixes, not change what the API does), contract changes, new features, the next story's tasks.
Needs Docker (Testcontainers, drift). Docker down: stop and report `blocked (docker)`.
Done when: `dotnet build dotnet/Cooquoi.slnx -v q -nologo -clp:ErrorsOnly` (warnings are errors), `dotnet format dotnet/Cooquoi.slnx --verify-no-changes`, `dotnet test --solution dotnet/Cooquoi.slnx -v q --no-progress` and `pnpm nx run-many -t lint typecheck test biome-check knip build drift --skip-nx-cache` all pass and the drift target reports no difference.
Red after 2 fix attempts: `git restore` the cleanup edits, report red, stop.
Then: one commit (this brief says so) `refactor: <E0n.S0n> cleanup` (skip it if nothing changed), report ≤5 lines (fixed, deferred, risk), stop.
