# Round 113: the review answered, and the documents rebuilt

Started 2026-12-01. State: in progress.

The plan this round follows is `docs/PLAN-2026-12.md`. This record is opened first and finished last. Until it is finished, its "Progress" section says where the work stands.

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

## Progress

Step 1 of the plan, by its numbers:

1. The round's record, the plan's copy, the pointer in the old `CLAUDE.md`: done (commit 431ddc1).
2. The trial in the desktop app: done as far as this session can see it. Point 12 has what was observed. A wholly new session has not been seen yet: the first session after the move checks it. `CLAUDE.md` names the rule files and the skills itself, so nothing depends on it.
3. Line ends: done (cb4b959, 707c4ae). The 74 working files were rewritten one by one; a deploy and a check start from the real folder were clean.
4. Scripts into `tools/dev`: done (05a9678).
5. Guards: done for the tool scripts, the history folder, the documents and the source files' opening comments. The document guards found real faults on their first run: eight source files opened without a comment (an earlier count had said one), and three documents named a folder of another project's repository as if it were this one's. Still to write: rule files and skills (with point 8); what always loads, and reach (with the cutover); the manual's sections and long lines (with point 13).
6. The old record kept whole: done and proven (fec0a2b). 39 files; joined they equal the original, 730,711 bytes, SHA-256 81d9caf4b8636dca97ec4eea7f5e1b8bd849ba76c8583179edbf20698e24d5c6.
7. The living documents: done (bbc2fc1, 6c76eae, 6183b67, 1d5f77a).
   - Seven new documents: `docs/STATUS.md`, `FIELD-TESTS.md`, `OPEN-QUESTIONS.md`, `BACKLOG.md`, `DECISIONS.md`, `KEYS.md`, `SOUND-ENGINE.md`.
   - The code map cut from 35,000 to 13,400 characters. The build guide gained "After a game update" and "Before a first public release".
   - The count that nothing tracked was lost: `list-old-status.py` cuts the old status and the manual's old "Testing status" section into 240 entries, 25 of them with a mark of untested work. `where-it-went.txt` gives each one line. `count-where-it-went.py` holds the two sides against each other: 240 entries, 240 lines, all 83 field tests and all 23 open questions reached, 78 phrases of the log placed. It was tried with eleven planted faults and caught each.
   - 49 places of that list are rule files and skills that point 8 writes. The count passes without `--pending` only then.
   - Writing the list found what reading had missed. Two checks had no item: a door and a person named in turns (S18), and a travel event with the encyclopedia opened over it (X10). Eight items lacked the log line that settles them. About ten smaller things were added to the field tests, the backlog and the sound plan.
   - Stale in the old status, and dropped with the round that confirmed each: a travel event's outcome tree, an event arriving with a settlement menu, the prisoner line and the role candidates (round 89); the listening tests of rounds 102, 103 and 105. In the manual's old section: the options screen, the beacon's sounds, the first-person start, tracking, the one-sound beacon, R, a rider's directions and the sound check (rounds 101, 110 and 111).

Each commit is built and tested by itself before a push, and the comparison and the privacy scan are run.

8. Rule files and skills: done (8e661ed). Eight rule files, each under 3,000 characters, and seven skills, with a guard over both. The count of point 7 passes without its allowance since then.
9. Folders named in letters of many scripts: done (2351f9d). The sound library is tried in a process of its own. Six breaks were named first and tried in a scratch clone; each was caught by the test it was aimed at. Nothing in the mod had to change.
10. The owner approves the new `CLAUDE.md`: done. The draft was put before the owner, and their word was to replace the old file with it.
11. The cutover: done, as one commit (426aab7). `CLAUDE.md` went from 3,345 lines to 140.
12. A cold start, checked once before the cutover: one fresh reader answered eight questions from the draft and the files it leads to. All eight answers were right. The check is run a second time after the cutover; this record is finished when its report is in.
    - It was not fully cold: the app had given it the old `CLAUDE.md` as well. The check is run again after the cutover.
    - Two documents said the log names its build, which it does not yet. Mended.
    - The rule on how a source file says what it is rested on a file's first type. It now rests on the type the file is named after, and `tools/dev/list-files.py` lists a folder from it.
    - Smaller gaps in the draft were mended: where a round's commits go, what to do with notes on a round that is still open, where the logs are copied to.
    - Rule files load by themselves in the desktop app: two arrived with their check words. The skills did not show for that reader, which was a helper of this session; a new session has to show it.
13. The manual: done (450c0c4, dfc7787, a150982, 99ce551, 4434e53, aab0f2b). The testing section left it; its sections stand in the order a player meets things, proven to have moved whole; it opens with the first hour; it ends with every key by where the player is, held against the code's key tables; it says what the game's safe-mode question is; two tests hold the stretch between headings and the count of long lines.
14. This record finished: not started.

Where the work stood when the session ended, after the cutover:

- Two commits are made and not pushed: the cutover (426aab7) and one walk through the folders for all guards (f7465b5). Each was built and tested by itself and passed, 2,478 and 2,497 tests. The comparison of the commits and the privacy scan have not been run on them.
- This machine's private notes were pruned: eighteen notes became three. What the others said stands in the repository.
- Seen in this session since the cutover: four rule files arrived by themselves with their check words, the app lists the six skills a session may start, and the status came in with `CLAUDE.md` when the session's context was rebuilt.
- The second cold-start reader was started. Its report was not in yet.
- Since the build that is in the game's folder, only comment lines changed in the mod's source. No new deploy was needed.
- Left to do, in this order: the reader's report and its mends; a line in the backlog for the test that failed once; the plan's state and the full list for the first session after the move; the status written anew; this record finished; the two remaining checks; the push; the backup; the move's script tried on a scratch copy.

One commit of point 13 failed one test once, when it was built by itself. It passed in 17 more runs of that commit, quiet and under load, and the commit after it passed in 9. The tool had kept no output, so the test is not known. The tool now names the tests that fail and keeps the run's output.

## What was measured before the plan

To be written out when the record is finished. In short: line ends, the slow privacy test, what a reflection read costs, which lines the tests run, where the test time goes. The plan's first section has the corrections these made to the review.

## Pointers

- The review: `docs/CODE-REVIEW-2026-12.md`.
- The plan: `docs/PLAN-2026-12.md`.
