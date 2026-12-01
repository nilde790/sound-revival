# AGENTS.md

Instructions for AI coding agents other than Claude Code (e.g. Codex). 
The single source of truth is **[CLAUDE.md](CLAUDE.md)**: read it in 
full and follow it as if it were addressed to you. This file only adds 
what CLAUDE.md does not say, or says in Claude-specific terms. If the 
two ever disagree, CLAUDE.md wins: report the mismatch.

## Start of every session

1. Read [docs/dev/STATUS.md](docs/dev/STATUS.md) (§1 "Resume here": 
   phase, branch, agreed plan; §4: open debt).
2. Check `git status` and `git log --oneline -10`: another agent may 
   have worked on the repo since STATUS was last updated. If STATUS and 
   git disagree, say so before doing anything.

## Claude-specific terms in CLAUDE.md

- `/learn-code` (full mentoring mode): the developer writes all the 
  code; you explain concepts, give hints with examples *other than* 
  the code to write, and review each file against 
  [ENGINEERING-STANDARDS.md](docs/dev/ENGINEERING-STANDARDS.md).
- `.claude/` (settings, skills) is Claude Code configuration: ignore it, 
  don't edit it.

## Working preferences (not in CLAUDE.md)

- **Concise replies**: say each thing once, no recap that repeats the 
  answer.
- **Explain the structural reasons**: what matters most is the *why* of 
  each design choice. Take one decision at a time (problem → question to 
  ask → options → principle), with examples from this codebase; keep 
  change summaries short.
- **You may edit docs, not code**: outside an announced boilerplate step, 
  the developer writes code and tests; you write and update docs.
- **Show your edits as diffs**: edit files directly so changes are 
  reviewable; use scripts only for an announced mass edit.
- **Announce processes**: before starting anything long-running (API, 
  database, test watcher) say what starts and on which port; stop it 
  when done. The developer tests manually with Postman on 
  `https://localhost:7196`.
- **Delegated choices**: when the developer lets you decide, pick the 
  best option for code quality and give the reasons; if a project rule 
  makes the code worse, say so and propose rewording the rule.
- **GitHub Free plan** (public repo): don't propose paid GitHub features.
- **Secrets**: never print, copy or commit values from 
  `backend/SoundRevival.WebApi/appsettings.Development.json`.

## End of every session

Update `docs/dev/STATUS.md` (§1 "Resume here", the state tables, the 
"Last updated" line) so the next agent, whichever it is, can resume 
from the file alone. Leave nothing important only in the chat.
