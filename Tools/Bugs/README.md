# Bug inbox and bug-fix routine

Bug reports reach Discord two ways: the app's **Report a bug** (Cloud Code `SendReport.js` posts the report zip to the
staff channel #app-bug-reports) and posts in the public **#bugs** forum. The watcher also reads the **#help** forum (a
question that shows a bug is filed as one; how-to questions are answered by Proto Bot (`bugs.py answer`), since
2026-12-19), players' messages in **#general** (bugs and ideas are filed silently: Proto Bot posts nothing in #general,
the owner's rule since 2026-12-26, and `bugs.py` refuses it; chat, and anything the owner already answered, is left alone) and the **#ideas** forum
(feature requests: filed as "idea" issues, P3, and the thread is told it's been added to the list of features to add;
the watcher never builds them). It answers a thread only when the post asks for something (a bug, help with something
broken, a feature), once per thread; chatter, thanks and questions already answered are filed quietly (`--quiet`) or
skipped. `bugs.py` turns them into GitHub issues with a
priority, and a scheduled task ("Protobot bug fixes", daily) works through them: it files new reports, fixes the most
urgent bugs, releases a bug-fix build and closes the issues.

Proto Bot reads the channels (it needs the **Message Content** intent: Discord Developer Portal > Proto Bot > Bot >
Privileged Gateway Intents). The GitHub token is git's own sign-in (`git credential fill`), never printed.

## The watcher (fixes start as soon as a report arrives)
`watch.py` runs in the background (started at Windows logon by "Protobot bug watcher.lnk" in the Startup folder; log in
Bug Reports/watch.log). Every minute it asks Discord, without using Claude, whether anything new is in #app-bug-reports
or the #bugs, #help or #ideas forums; when there is, it waits 2 minutes (more may come), then runs Claude Code (`claude -p`, unattended,
bypassPermissions) in stages, each on the cheapest model that does it well (prompts in `prompts/`, `rules.md` first):
1. **triage** (haiku, medium): files the reports and plans the fixes, choosing a model and effort per bug: haiku/low for
   a one-place fix the stack points at, sonnet/medium for an ordinary bug, sonnet/high when it must be reproduced in
   Unity, opus/high for physics, multiplayer, performance, robot code or an unclear cause, opus/xhigh for an unclear P0;
2. **fix** (one run per bug, at most 5, with the chosen model): reproduce, fix, play-test, commit (no push); a fix a
   cheaper model couldn't do gets one more try on opus/high;
3. **release** (sonnet, low), when anything was fixed: notes, build, push, GitHub release, one-line #releases post,
   `bugs.py fixed`.
**Release rhythm (the owner's rule since 2026-12-21: about one update a week, 44 releases a month was too many):** a fix of
a P0 or P1 bug is released the same day (and takes along any P2 fixes that are waiting); a fix of a P2 bug is committed and
written to `pending_release.json` (with its priority and the time), and waits for the next release, at most 6 days
(`RELEASE_MAX_WAIT`; the watcher checks every minute, `--status` says "due now" or "not due"). The player is answered
at once when the report is filed ("tracked as #N, you'll hear here when it's fixed"), but the issue stays open and
"Fixed in build N" is posted only by `bugs.py fixed` in the release run, so nobody hears a fix is out before it is.
Triage leaves waiting issues out of its plan, and `fix_items` skips them. A failed release is retried (not waiting
for the week). Logic test (no Discord, no release): `python -I Tools/Bugs/test_rhythm.py`.

**When it can't work, the owner hears it** (`health.py`, since 2026-12-26; it was signed out for three days and nobody knew): a Windows
notification plus a private message from Proto Bot (the staff's #mod-log if Discord refuses it), never in #general or a forum. Signed
out (checked every hour, also when no report waits) and usage limit: at once; other failures: after two runs in a row; also a release
given up, fixes held for a day, Discord unreachable for an hour (notification only), and once when it works again. At a usage limit
it waits for the reset time in Claude's answer; runs stopped by a limit or a sign-out don't count for the day, and a fix they
interrupt is deferred, not given up. `Bug Reports/health.json` holds the last check, the state and how many reports wait
(`python -I Tools/Bugs/health.py` prints it, `--test` sends a test notice). Test: `python -I Tools/Bugs/test_health.py`.

**A chat that works on the app** makes `Bug Reports/builder at work.txt` first and deletes it when it's done: until then the
watcher files and answers but fixes and releases nothing (a file older than 12 hours is ignored, and the owner is told). It also runs
`bugs.py take ISSUE...` for the issues it fixes: they stay open until their release, and without that the watcher would fix them again
and release the chat's commits on its own. `bugs.py fixed` (at the release) or `untake` ends it.

**Requests**: the **#part-requests** forum is read too (where the part is, or "on the list", or one question), and GitHub issues
without a label (the app's Request a part and Suggest a feature) are labelled by triage, without a comment (`bugs.py unlabeled`, `label`).

One run at a time; at most 6 runs a day fix bugs, filing and answering (triage) has its own 24 a day, a failed run waits 30 minutes; a new post still unanswered after 2 hours gets a holding reply from Proto Bot (acked.json; bugs.py's real answer still follows); each run's stages, answers and cost in
Bug Reports/runs/. Needs the `claude` command signed in (`claude auth login`). `--status` and `--once` check by
hand.

## Privacy (the repository is public)
- Reports stay on this computer: `C:/Dev/ProtobotRebuiltV2/Bug Reports/Inbox/<date> <app|discord> <id>/` (message.txt,
  meta.json, the zip unpacked: report.md, session.log, build.pbb, screenshot.jpg...). Never commit them.
- An issue is a summary you write: what goes wrong, how to make it happen, which version and part of the app. Never the
  player's name, id, Discord name, their own words copied, their files, screenshots or builds. Players under 13 use the
  app too: nothing personal goes public.

## Priorities
| | Label | When |
|---|---|---|
| P0 | priority: P0 blocking | a crash or freeze, lost or broken builds, can't open/save, can't finish a robot, can't play a game or go online |
| P1 | priority: P1 major | a tool or feature doesn't work right and there's no easy way round it |
| P2 | priority: P2 minor | annoying or looks wrong, with a way round it |
| P3 | priority: P3 can wait | polish, ideas and feature requests (`--idea`: labelled "idea", not "bug") |

## The routine (each run)
1. `python -I Tools/Bugs/bugs.py fetch`. For each NEW folder: read message.txt and the unpacked report (report.md,
   session.log: the actions before the bug, errors with stacks). Then:
   - a bug already filed (`bugs.py list`, and the issue texts): `bugs.py same FOLDER ISSUE --body-file F` (F: one or two
     sentences of what's new in this report, no personal details);
   - a new bug or idea: write the issue body to a temp file (what happens, steps, expected, version, area of the app;
     log lines with errors are fine once any user/computer names are taken out), choose the priority from the table,
     `bugs.py issue FOLDER --priority Pn --title "..." --body-file F [--idea]`;
   - not a bug (spam, a question, a test): `bugs.py skip FOLDER --why "..."`.
   UPDATED folders: read what was added; comment on the linked issue if it changes anything.
2. `bugs.py list`. Fix bugs in order: every P0, then P1, then P2, oldest first, as many as fit in the run (at most about
   five; stop before a fix that would be rushed). Never ideas or P3: those wait for the owner.
3. For each fix: reproduce it first (a cs script in `Tools/AgentTesting`, or the report's build.pbb with
   `Tools > Protobot > Open Bug Report…`-style loading), fix it in the original's style (`// V2:` comments in its files,
   American spelling, inches), and play-test the exact case from the report. A bug that can't be reproduced or fixed
   safely: comment on the issue with what was found and leave it open.
4. If anything was fixed: bump the build (`cs/t_bump.cs`), add `Release/Release v2.0 Beta 3 (build N).md` (short, user-facing:
   "Bug fixes:" bullets, one per issue, no personal details), build and release as in CLAUDE.md / AGENT_HANDOFF.md
   ("Build and release routine"): `bash Tools/AgentTesting/release_build.sh`, delete the
   BurstDebugInformation folder, copy the notes into the build folder as "Release notes.md", `vpk pack` (version
   2.0.0-beta.3.N), `vpk upload github --tag v2.0.0-beta.3.N --releaseName "v2.0 Beta 3 (build N)"`, `python -I Tools/Release/tidy_release.py N` (Download table, no portable
   zip), then a one-line
   post in #releases: `python -I Tools/Discord/post_release.py N --short` (the owner's rule: bug fixes get one line, the
   full notes are on GitHub; no ping). Revert the font atlases, commit (no co-author line), push
   `git push origin v2-classic-protobot:main`, then `bugs.py fixed ISSUE --build N` for each fixed issue (closes it and
   tells the forum thread).
5. Never: post in Discord channels other than the bug threads the script answers in and the one-line #releases post, change the server, publish a
   feature release, push the backup/* branches, bring the Unity window to the front (the owner is using the computer),
   or delete reports.
