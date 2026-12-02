# Round 113: the review answered, and the documents rebuilt

Started 2026-12-01, with the owner's answers to the review. The plan was approved on 2026-12-02, and every commit is of that day. State: finished 2026-12-02.

The review of round 112, `docs/CODE-REVIEW-2026-12.md`, named one thing first: the project's whole record was one file, `CLAUDE.md`, of 740,000 characters, and every session loaded all of it. The owner answered the review. This round measured what the review had left unverified, wrote the plan `docs/PLAN-2026-12.md` with the owner, and carried out its step 1, the documents. What the mod does did not change: in its source, only comments did.

## The owner's notes

Given in the assistant's words, as always.

Answers to the review of round 112:

1. Documents. Agreed: `CLAUDE.md` keeps the instructions and what a new session must load. The rest goes to project history, the player manual and other documents. Evaluate what goes where, and whether files should be added or removed.
2. Testing. What the owner's notes do not mention has not been tested yet, which is why it stays tracked. What can be tested depends on where the owner is in the game. The concern about untested work piling up is fair in principle; no ceiling on it.
3. One set of notes is one round. Steps only where the work is too big to check in one go.
4. The folder above the repository may move.
5. Find what the review left unanswered and unverified, write a plan, give it to a critical reviewer, then plan mode.

On the plan's second draft:

1. A file for each round raised a worry: hundreds of files in time. Explain and weigh it.
2. Moving to another place: agreed, and the whole parent folder may move.
3. What continuous integration is, why one would use it, and whether people do.
4. The numbering of the first notes: settled.
5. The wording proposal is fine and can be overruled at any time. New: when a choice needs the owner's opinion, ask with the question dialog in that same round.
6. Translating the mod's words later matters.
7. Break-on-purpose runs of ten to thirty minutes are worth a look.
8. No absurdly huge documents: a person may read them, and an agent should read efficiently.
9. Agreed with the whole plan; a second critical reviewer first.

On the fourth draft:

1. The name for the repository's folder: agreed.
2. Files of 70,000 characters are still big. The owner does not prescribe splitting or joining: weigh costs and benefits with a critical advisor and find the proper engineering answer.
3. Also: the best way to connect all documents to `CLAUDE.md`.

On the fifth draft:

1. The owner's notes are never pasted into the record as they are.

At the stop before the new `CLAUDE.md` replaced the old one:

1. The new file replaces the old one.
2. The cold-start check is run once more afterwards, with a second fresh reader.

## What was decided, and why

The rulings stand in `docs/DECISIONS.md` under this round's number. Their reasons, in short:

- `CLAUDE.md` holds the instructions and nothing else. What always loads is paid for at every step of every session. Everything else is delivered when it is needed: a rule file when a file of its area is opened, a skill when its task comes up, a document when it is read.
- A document's size follows from how it is used. A draft had allowed 70,000 characters. The owner asked whether that was still huge, and it was: two thirds of what one read of a file returns, carried along for the rest of a session.
- One file for each round, in a folder for each hundred rounds. A draft had grouped rounds into shared files, to keep the number of files down. Worked out, grouping only divides that number by four, and every lookup pays for it. A file that is not read costs a session nothing.
- The manual stays one page. A player finds everything with one search, and a session searches it by heading. Chapters are the fallback.
- No list of files kept by hand. The old one was a third of the code map and had gone wrong. Each source file says what it is, and a tool lists a folder from that.
- A rule that a document or a script has to keep is a test, seen failing first. A list kept by hand is what goes wrong.
- The folder above the repository moves to another place, and the repository's folder is named `bannerlord-access`. The owner does the move, between two sessions.

## What was done

Step 1 of the plan, by its numbers. A commit's message says more than its line here: `git log --grep="^Round 113:"`.

1. The record was opened first, and the plan put into the repository (431ddc1).
2. The trial of what the desktop app gives a session by itself: under "What was verified, and how".
3. Line ends (cb4b959, 707c4ae). The repository had always stored one kind; 74 of the 435 working files were mixed. Git's settings now hold every working folder to one kind, and a test holds the tool scripts to plain ASCII.
4. The developer scripts moved from a session's folder into `tools/dev` (05a9678).
5. Guards, as tests (f0e0c91, 3b9b0dc, 8e661ed, aab0f2b, 426aab7, f7465b5, 05c3bea, cce28f1). They hold:
   - the frozen record's checksums, and the history folder's names and indexes;
   - no table, no line over 600 characters, and no document past the size its use allows;
   - every file that a document names exists, and every document can be reached from `CLAUDE.md` in two steps;
   - what always loads stays under 200 lines and 20,000 characters;
   - every rule file's patterns match files, and every skill has a name and a description;
   - every source file says what it is;
   - the manual's stretches between two headings, and its count of long lines;
   - the game's version says the same wherever a document names it;
   - no text file of the project holds a control character.
6. The old record kept whole (fec0a2b): 39 files under `docs/history/0001-0112`.
7. The living documents (bbc2fc1, 6c76eae, 6183b67, 1d5f77a): seven new ones, the code map cut from 35,000 characters to 13,400, and the build guide with what to do after a game update and before a first release.
8. Eight rule files and seven skills (8e661ed).
9. Folders named in letters of many scripts, tested on purpose (2351f9d). Nothing in the mod had to change.
10. The new `CLAUDE.md` went to the owner before it replaced the old one.
11. The cutover, one commit (426aab7): 3,345 lines became 140. With the status it pulls in, a session now loads 170 lines and 14,025 characters.
12. Two cold starts, each with a fresh reader, and their mends (db81b91, 57481df, 74f4508, 5ab83e3, 82d4650). This machine's private notes were pruned: seventeen of eighteen said what the repository now says and were deleted, one was kept, and two were written new.
13. The manual (450c0c4, dfc7787, a150982, 99ce551, 4434e53, aab0f2b): its testing section became the field-test list; its sections stand in the order a player meets things; it opens with the first hour and ends with every key by where the player is.
14. This record.

Beside the plan's points: the per-commit check names the tests that fail and keeps its output (32ddaf6); the guards walk the folders in one place (f7465b5); the status and the plan at the end of the step (863c9f9).

## What the checks found

Writing guards and counting found what reading had missed.

- The guards' first run: eight source files opened without a comment, where an earlier count had said one. Three documents named a folder of another project's repository as if it were this one's.
- The count of what was tracked: two checks had no item at all, a door and a person named in turns (S18) and a travel event with the encyclopedia opened over it (X10). Eight items lacked the log line that settles them.
- Stale in the old status, and dropped with the round that had confirmed each: a travel event's outcome tree, an event arriving with a settlement menu, the prisoner line and the role candidates (round 89); the listening tests of rounds 102, 103 and 105.
- Stale in the manual's old testing section, and dropped the same way: the options screen, the beacon's sounds, the first-person start, tracking, the one-sound beacon, R, a rider's directions and the sound check (rounds 101, 110 and 111).
- The first reader: two documents said the log names its build, which it does not yet. A search for the comment that opens a file returned members' comments too, and 38 of 204 files open with a helper type; the rule now rests on the type a file is named after.
- The second reader: a command in the build guide, for the scan before a release. Started as written, the second file's name became the file the report is written to, and the scan would have written its report over the release's package. The script now stops at a word that belongs to no parameter, and a test holds that. The other seven tool scripts take words the same way; that is in the backlog.
- The second reader also found: the rule file for keys did not arrive with the file where a scene's keys are read; that file's opening comment named keys of an earlier design; "verified" was used for two things; "checkpoint" was explained nowhere; and the full list for the first session after the move stood only in the private notes that the move would have left behind.
- A slip of this round's own, found by reading a mend once more before the push. The edit had been made by a script whose text went through a shell first, and a backslash with the letter b behind it arrived as one backspace character, inside a folder's path in a skill. Nothing shows such a character. The commit was made again without it, and a guard now looks for control characters in every text file. Its first run found one more: an escape character typed straight into a character literal of the setup program, there since round 81.

## What was verified, and how

All of it on the development machine. Nothing in this round is for the owner to check in the game.

- The old record is whole. A second script that shares no code with the split joins the 39 files and compares them with the original: 730,711 bytes, SHA-256 81d9caf4b8636dca97ec4eea7f5e1b8bd849ba76c8583179edbf20698e24d5c6.
- Nothing tracked was lost. `list-old-status.py` cuts the old status and the manual's old testing section into 240 entries, 25 of them with a mark of untested work. `where-it-went.txt` gives each one line: its new place, or why it was dropped. `count-where-it-went.py` holds the two sides against each other: 240 entries, 240 lines, all 84 field tests and all 23 open questions reached, 78 phrases of the log placed. Tried with eleven planted faults, it caught each.
- The manual's sections moved whole: 40 sections and 1,063 lines that are not blank, proven by a script. Its key reference was held against the code by a script: the nine key tables read keys in 157 places, and none is unnamed.
- Each guard was seen failing before it passed. Rules in code were also broken on purpose in a scratch clone: six breaks for the folders named in many scripts, eleven for the guards' one walk, five for the game's version, five for control characters. Each was caught by the test class it was aimed at.
- The whole suite passes: 2,515 tests, where the round began with 2,338. Each commit was built and tested by itself before its push.
- The build in the game's folder was made after the line ends were set right, and passed a check start. After it, only comment lines changed in the mod's source: read from the difference between the commits.
- In the setup program one character literal is now spelled as an escape. The compiled method is the same before and after, by its checksum.
- What the app gives a session by itself. The status came in with `CLAUDE.md`, in this round's own session after its context was rebuilt and for the second reader. A rule file arrived when a file of its area was opened, each with its check word: six of the eight in this session, all eight for the second reader. The six skills that a session may start were listed in both.
- A cold start, twice. One fresh reader before the cutover and one after it each answered eight questions from what a session is given and what that leads to. All sixteen answers were right. The first reader was not fully cold: the app had given it the old `CLAUDE.md` as well. The second opened the frozen record for one question only, the one that asks for an old round's story.

## What was not verified, and what is left open

- A wholly new session has not been seen. The first session after the move checks what it is given: the plan's section "The move of the folder" has the list.
- One commit failed one test once, when it was built by itself. It passed in 17 more runs of that commit, quiet and under load, and the commit after it passed in 9. The tool had kept no output, so the test is not known. It is in the backlog.
- The move of the folder, with its backup before it: prepared, not done. The move's script was tried on scratch copies of the layout in eight cases, and eleven breaks planted in it were each noticed by the trial.
- The owner has not read the manual's three new parts: the first hour, the line on the game's safe-mode question, the key reference. Whether a screen reader reads that question is field test X11.
- Everything that awaited a test in the game before this round still does: `docs/FIELD-TESTS.md`.

## What was measured before the plan

In a scratch copy. These corrected the review, and the plan's first section says how.

- Line ends: the repository stores one kind. Only working folders were mixed, from a setting of Git for Windows. The suite passes with either kind.
- The privacy test that took 21 seconds: 15 seconds are the scan, and 11 of them go to the vendored sound library, which falls into about a million tiny fragments of text. Skipping fragments that are too short for any rule turned 7 of those seconds into 2.
- Reflection: about half a microsecond a read, and an idle frame makes less than one read. No cache is needed.
- Coverage, measured for the first time: 80 percent of the code that can run without the game. Five screen builders are nearly untouched by any test: kingdom, character sheet, appearance, settlement panel, journal.
- Test time: one class sets the clock, the audition tests. Rendering its scenes side by side cut the suite by about 40 percent in a trial, with every test still in it.

## Pointers

- The review: `docs/CODE-REVIEW-2026-12.md`. The plan, with the state of each step: `docs/PLAN-2026-12.md`.
- The rulings: `docs/DECISIONS.md`. What awaits a test: `docs/FIELD-TESTS.md`. What awaits the owner's word: `docs/OPEN-QUESTIONS.md`.
- How the documents are meant to be used: `CLAUDE.md`, under "When you do this, open that", and `.claude/rules/docs.md`.
- This round's one-time material, the scripts and the list named above: the folder beside this record whose name ends in "-material".
