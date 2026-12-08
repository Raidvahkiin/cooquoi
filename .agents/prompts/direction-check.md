Direction check after <E0n.S0n>. Read and write docs only; no code.

Goal: say whether the backlog still heads the right way, and catch dead ends before we build on them.
Read only: `docs/README.md` (ADR table), `docs/backlog/README.md`, the current and next `epic.md`, the Summary of the last 3 stories, `docs/backlog/debt.md`, the last 3 entries of `docs/backlog/direction.md`. Open an ADR's Decision section only when a question turns on it. Use one Explore agent (file:line answers) if a question needs the code.
Model: opus

Answer, each in a few lines:
1. Is what we built still in line with the vision, the ADRs and the next epics (mobile offline, ADR 0023/0024)?
2. Dead ends: a design that the next stories will have to undo, an ADR the code drifts from, a growing debt item.
3. Waste: planned work that no journey needs, or that a cheaper order would avoid.
4. Risk on the next 3 stories.

Write a dated entry at the top of `docs/backlog/direction.md`: verdict `keep going | adjust | stop`, findings, actions.
- adjust: edit the briefs or order of stories with Status `todo` only (never `doing`, `done` or `blocked`, never code), and list the edits.
- stop: write `Verdict: stop` and the question for the user, with the options and your pick. Autopilot halts on it.
Done when: the entry is written; commit it with any brief edits as `docs(backlog): direction check after <E0n.S0n>`. Report ≤5 lines, stop.
