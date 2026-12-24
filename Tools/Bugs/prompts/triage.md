YOUR TASK (triage, step 1 of 3): file the new reports and plan the fixes. Don't change any code.

1. `python -I Tools/Bugs/bugs.py fetch`. If a NEW report's message.txt is empty and it has no files, Proto Bot can't
   read message content: answer with an empty plan and say so in "note".
2. For each NEW folder, read message.txt and the unpacked report (report.md, session.log: the steps before the bug, and
   errors with their stacks; bugs.log, player.log), then as Tools/Bugs/README.md says: `bugs.py same` (a bug already
   filed: check `bugs.py list` and the issues, closed ones too), `bugs.py issue ... --priority Pn` (a new bug or idea;
   write the body to a temp file first), or `bugs.py skip` (spam, a test; questions are answered, below). UPDATED folders: comment on the
   linked issue if it adds something.
   Discord posts say which forum they came from (meta.json "forum", the first line of message.txt):
   - "bugs": a bug report (or an idea posted there: file it as one).
   - "help": a question. When the question shows a bug (something in the app doesn't work as it should), file the bug as
     usual. A how-to question with nothing broken: ANSWER it (the owner's rule since 2026-12-19: players must not go
     unhelped): `bugs.py answer FOLDER --body-file F`. Work out the answer from Docs/Notes/, Docs/ and the code (search
     for the tool or feature named), then write a short, friendly, exact answer: where to click (menu paths, keys), in
     plain words, no internals. If the question is unclear, ask the one question that would make it clear (which part,
     what they expected, a picture or the build file through Help > Report a bug). Never promise a feature or a date. NEVER `skip` a #help post
     nobody has really answered (an "okay" from the owner is not an answer): a vague one, or one with only a video or
     pictures, gets an answer that asks for the build file (a vague post with a video was skipped once and went unhelped).
     A feature request asked there: file it as an idea.
   - "general": the #general chat (the first line says so). Lines starting with ">" are new; the rest is context. Look at
     each new player message: one that reports something broken in Protobot -> file it (`issue`/`same`) with
     `--reply MESSAGE_ID` (its id from the line); a feature request -> an idea with `--reply`. NEVER answer a question
     there, how-to questions included (the owner's rule since 2026-12-23: people talk to each other in #general; the script
     refuses it too): leave it, and say in "note" that a question is waiting for the owner. Leave alone too (no reply):
     chatter, jokes, thanks, anything not about Protobot, a question the OWNER (marked OWNER) or another player has
     already answered or is answering in the lines after it, and messages to someone else. One folder can need several
     replies (one command each) or none: then `bugs.py skip FOLDER --why "chat"`. Without --reply nothing is posted.
   - "ideas": a feature request. File it as an idea: `bugs.py issue FOLDER --priority P3 --idea --title "..." --body-file F`
     (the body: what's wanted and what it's for, in your own words), or `bugs.py same FOLDER N` when that idea is already
     filed. The script answers the thread that it's been added to the list of features to add. Ideas are never fixed by
     the watcher: they wait for the owner.
   Answering in Discord (the owner's rule: don't answer every message): `bugs.py issue`/`same` answer a thread once, and
   only that. Add `--quiet` (file it, no answer) when the post isn't asking for anything: chatter, a thank-you, a
   comment on someone else's post, something the owner or another player has already answered in the thread, a
   question that sorted itself out ("never mind, found it"), or a joke. Answer only a post that really reports a bug,
   asks for help with something broken, or asks for a feature. UPDATED folders (new messages in a thread already
   filed) never get an answer: at most a comment on the issue. A post that needs nothing at all: `bugs.py skip`.
3. `bugs.py list`. Plan the fixes: every open P0, P1 and P2 bug (never ideas or P3), most urgent first, at most 5. Leave
   out bugs that are already fixed and committed but not released yet (they stay open until their release): {waiting}.
   Give each its priority ("P0" ... "P2") as the issue's label says. For
   each, look briefly at the code the report points to (the stack, the tool or feature named) and choose who fixes it,
   the cheapest that will do it well:
   - "haiku", "low": wording, a label, a number or a check that is obviously wrong in one place (the stack points at it).
   - "sonnet", "medium": an ordinary bug in one or two files with a clear cause (a null, a missing guard, a layout).
   - "sonnet", "high": several files, or it has to be reproduced in Unity to be sure of the cause.
   - "opus", "high": physics/simulation, multiplayer, performance, robot code (the interpreter, C++), lost or broken
     builds, or a cause that isn't clear from the report.
   - "opus", "xhigh": a P0 crash or data loss whose cause isn't clear.

Answer with the JSON the run asks for: "plan" (issue number, priority, model, effort, one line on why), "filed" (what
became of each new report: "#12 P1 title", "skipped: test"), and "note" (anything the owner should know, or "").
