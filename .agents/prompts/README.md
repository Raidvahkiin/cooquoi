# Prompt templates

Copy one, fill the `<…>` parts, paste it as the first message of a session. Agents use the same templates when they write briefs for other sessions or subagents.

| Template | Use it to |
|---|---|
| [plan.md](plan.md) | Start a planning session: turn a doc or an idea into epics, stories and tasks in `docs/backlog/` (`backlog-plan` skill) |
| [run-story.md](run-story.md) | Start a parent session that runs a story task by task (`backlog-run` skill) |
| [task-brief.md](task-brief.md) | Start a worker session or subagent on one task; also the shape of every task file |
| [autopilot.md](autopilot.md) | Run the backlog unattended with `/loop`: stories, cleanup, direction checks, usage caps |
| [cleanup-pass.md](cleanup-pass.md) | After each story (sonnet): refactor, dead code, debt ledger (`docs/backlog/debt.md`) |
| [direction-check.md](direction-check.md) | Every 3 stories and each epic close (opus): is the plan still right (`docs/backlog/direction.md`) |
| [quick.md](quick.md) | A small change that needs no backlog entry |

Rules every template follows: name what to read (paths and line ranges or headings), what is out of scope, what "done" is (a command that proves it), and when to stop.
