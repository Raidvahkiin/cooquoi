---
name: backlog-run
description: Run a story, task or the whole backlog (autopilot with cleanup, direction checks and usage caps) from docs/backlog/ token-efficiently — the parent session keeps a small context and hands each task to a fresh session or subagent with a self-contained brief, then verifies it from its report, diff stat and done-when command, and closes the story with a review. Also holds the worker rules for a session running one task. Use when asked to run, do, execute or continue a story, task or backlog item.
---

# Backlog run

Format: `docs/backlog/README.md`. Brief shape: `.agents/prompts/task-brief.md`.

Why: every tool call re-reads the whole context. A parent that only reads plans and reports stays near its starting size; each worker starts fresh and grows only for its own task.

## Parent: running a story

### 1. Load

Read `story.md` and the task files of the open tasks. Nothing else: no code, no ADRs, no other stories. If a task file lacks Reference or Done when, fix it first (`backlog-plan` §4); a vague brief makes the worker explore.

### 2. Choose how each task runs

| Run it | When |
|---|---|
| **Here** | Under ~10 tool calls, and this session is still small |
| **Explore** subagent | A question, not a change: where or how something is done across files, what exists, which command verifies an area. Ask for `file:line` plus ≤10 lines, no file contents; `medium` breadth unless the question spans several naming conventions |
| **Subagent** (`Agent`, general-purpose) — **default** | A normal task (~10–40 calls) nobody needs to watch: `haiku` and `sonnet` tasks, a subtask, a test group, the review. Starts at ~51k context against ~71k+ for a session, so each call is cheaper. Brief = the task brief; the worker rules apply unchanged |
| **Session** (fresh) | An `opus` task, a task likely past ~40 calls, one that may block on a user decision, or when the user asks to watch or steer |

- Subagent: one per task, in dependency order, `model` from the task. Its report enters this context, so ask for the ≤5-line report only.
- Session tool available (desktop app): start one per session-row task, `context: fresh`, brief = the task brief pointing at the task file. Otherwise print the filled brief for the user to paste into a new session, and stop.
- **Model**: start each worker on the cheapest model that fits, passed as `model` to the session or `Agent` call (`context: fresh`; a fork ignores it). Use the task's `Model:` line; without one, pick by backlog-plan §4 (`haiku` mechanical, `sonnet` follows a pattern, `opus` new design). `Explore` lookups run on `haiku`; the story review on `sonnet`. The user's prompt wins: a named model, or "same model" / "no downgrade", replaces this rule for that run.
- **Escalate, don't retry blind**: a worker that comes back red twice or `blocked` on a design question restarts on the next tier up (`haiku` → `sonnet` → `opus`) with its report as the brief's first line. Note the change in the story table.
- Parallel only for `parallel-safe` tasks with no file overlap; parallel writers get their own worktree. Default: sequential in dependency order.
- Set the task `Status: doing` and its session name in the story table before starting it.

### 3. Verify each task (cheaply)

1. Read the task's **Report** and status.
2. `git diff --stat` (or the worker's branch) and run the **Done when** command in its quiet form.
3. Open a file only when the stat or the command looks wrong. Never re-read the whole diff in the parent.
4. Red or incomplete → send the same session or subagent (`SendMessage` to its id) a short follow-up (what failed, the command output tail), not a new session.

### 4. Close the story

1. Review in a subagent with the matching skill (`dotnet-review`, `webapp-review`) on the story's diff; ask for findings only (≤10 lines). Fix findings through the owning task's session or a subagent.
2. Tick the acceptance criteria you verified, write the story **Summary** (≤5 lines), set statuses in `story.md` and `epic.md`.
3. Manual run: report to the user in a few lines; suggest the next story. Stop. Autopilot: go on to §5.

### 5. Cleanup pass (after every story)

A subagent (`sonnet`) on `.agents/prompts/cleanup-pass.md`; the brief names the story's commit range (`<first>^..HEAD`). It refactors (the `refactor` skill: dead code, pass-throughs, readability, duplication), works the quick items of `docs/backlog/debt.md`, runs the full checks, commits once (`refactor: <story id> cleanup`) and records what it could not fix in `debt.md`. Verify it like a task (§3).

### 6. Direction check (at each epic close, and when 3 stories are done since the last entry)

A subagent (`opus`) on `.agents/prompts/direction-check.md`. It reads plans and summaries, not code, and appends a dated entry to `docs/backlog/direction.md`: keep going, adjust (it edits the briefs of stories not yet started), or **stop** (a decision only the user can make). Stop → the entry carries `Verdict: stop`; autopilot halts and asks the user, and a resumed loop that finds an unanswered `stop` on top halts again.

## Autopilot

Started with `/loop` and `.agents/prompts/autopilot.md`. The parent runs, without asking: story (§1–§4) → cleanup (§5) → direction check when due (§6) → next `todo` story in the epic order of `docs/backlog/README.md`. Agents coordinate through the parent and these files: workers report to the parent; cleanup writes `debt.md`; the direction check writes `direction.md` and the briefs; the next story's workers read only their briefs.

**Usage caps**: before starting each worker, read `mcp__ccd_session_mgmt__get_usage` (no data: continue and note it in the report). Stop starting new work when the 5-hour limit is ≥90%, the weekly limit ≥85%, or a monthly limit (when the app reports one) ≥90%. 5-hour cap: write state into `story.md`, then `ScheduleWakeup` (≤1 h at a time; only available under `/loop`, otherwise stop) until the reset and continue. Weekly or monthly cap: write state and stop the loop.

**Stop and ask the user** on: a direction check that says stop, a worker `blocked` on a decision after escalation, red checks the cleanup cannot fix, an unplanned story (`todo to plan`; planning needs the user), or the end of the backlog.

**Push** only when the autopilot prompt says `Push: auto`, and only after the story's full checks pass; otherwise commits stay local and the report lists them.

### Budget rule

If this parent session has grown long (many tasks verified, large outputs), write the state into `story.md` (statuses, what is next) and stop: a new parent session continues from the file.

## Worker: running one task

1. Read only the task file and its **Read only** list. Invoke the skills it names.
2. Run the task's **Lookups** first, each as an `Explore` subagent (`file:line` plus ≤10 lines, no file contents). Then do the subtasks in order; tick each `- [x]` as it passes. A new question that spans more than ~3 files or you cannot place with one `grep` → `Explore` the same way. A file you are about to edit, or one named in Reference, you read yourself.
3. Stay out of scope. Something needed outside it → stop and record it in the report as `blocked (<why>)`, do not widen the task.
4. Run **Done when** (quiet form), then the `refactor` skill's verification on what changed.
5. Write **Report** (≤5 lines: changed, verified, left or surprising) and **Status**. Commit only if the brief or the parent says so: one commit per task, conventional message with the task id.
6. Stop. Do not start the next task.
