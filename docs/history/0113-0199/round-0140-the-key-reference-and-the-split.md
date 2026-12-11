# Round 140: the key reference's test and the translation's split

Started and finished 2026-12-11. State: finished, on the branch `refactor/smithy`, which is pushed as a backup. The branch waits for the owner's check in a smithy: `main` stays as it is until then, and this round's commits reach it with the branch's merge.

## The owner's notes

Given in the assistant's words, as always.

1. The tour's first full run, Q71: not now. The tour stays aside, with no full run, on an Ironman save or any other. This and the next were their answers to the question that ended round 139.
2. Beside their check of the smithy's branch, two subagents: the standing test of the manual's key reference, and the split of the translation's document by purpose.
3. When both subagents were done: review their work before any of it is taken in.
4. After the review, through the question dialog: both join the branch, with the small check of F1 that the review proposed. And the key reference names W, A, S and D in a scene.

## What was decided, and why

- The round's commits stand on the branch `refactor/smithy`, after round 139's. A commit on `main` now would have the branch rebuilt before its merge, and the build in the game's folder names a commit of the branch as it stands.
- The tour waits, with no full run. Q71 stays open and is asked again when the tour is taken up: the owner's answer defers it and does not settle it.
- The translation's document is split by purpose. `docs/TRANSLATION.md` keeps how the mod's words are translated: the research, the proposal, the size of the work, the trial, the check against the game's engine, and what is open. `docs/TRANSLATION-FAMILIES.md` holds each family after the trial, the other languages, the signs and the game's own marks. A new family's account is added there.
- The key reference's test lists the keys it treats apart as data, each with its reason, and an entry that nothing needs any more fails. Five stand: Ctrl plus O and Ctrl plus F11 under "Anywhere", where both work; F1 under the smithy, the one place with a summary; Backspace in the encyclopedia's search, which is typing; and Backspace in a battle, which the order panel reads through the game's own key setting.
- F1's reason rests on other files than the one that reads F1, so the test could not see it go wrong. A check of its own holds it now, the review's proposal, taken on the owner's word.
- W, A, S and D are named in the reference on the owner's word, the way its place for the campaign map names the same keys. The test's four exceptions for them went with that.
- The rule file for keys names the test, though nobody asked for that sentence. It was kept: a session that adds a key reads that file first.

## What was done

### The tour's word

The decisions say that the tour waits. Q71 says what the owner answered and stays open, and the tour's own document says so beside what the owner decided before.

### The translation's document, split by purpose

A subagent's work, taken in after the review.

- `docs/TRANSLATION.md` has 16,955 characters now, and `docs/TRANSLATION-FAMILIES.md` 23,767. Each opens with a line that names the other. The old document had 39,869, at its limit of 40,000.
- Six places in the two documents said "below" or "above" of a part that is now in the other one: they name the other document. So do the backlog's two lines on the translation, the plan's, and the comments of four German tests, where they meant a family.

### The key reference's test

The test and its line in the rule file are a subagent's work, taken in after the review. The check of F1 and the line of W, A, S and D are the assistant's.

- The test reads the manual's "Every key, by where you are" and every file of the mod's that reads keys, and holds the two to each other both ways. A key that a file reads and that its place does not name fails. So does a key that the reference names as the mod's where no file of that place reads it. Each problem names the key, the file and the place, and what to do.
- How it reads the reference and the code stands in its comment. 52 tests: the real manual against the real files, and samples that each find a planted fault of one kind.
- It failed first with ten problems from six causes. Each became an exception with its reason, until W, A, S and D left for the manual.
- The check of F1 reads which files give a screen a summary, outside comments and strings. It fails unless the smithy's file is the only one. A sample pins what counts as giving one.
- The manual's line under "In a scene": the game's keys to walk, and what a press says while you sit. The test's four exceptions for those keys are gone.

### The documents

The decisions have the owner's word on W, A, S and D. The backlog's standing test is built: in its place stands the one gap the test leaves, a key read apart from its modifier. The code map's line on the key tables names the test, and the status is written anew.

## How it was verified

All of it verified on the development machine.

- The review came first, and nothing was taken in before it. Both subagents' branches were fetched into the repository as local branches for it, never pushed, and deleted afterwards.
- The split, by a script of the assistant's own that shares no code with the subagent's proof: it put the families' document back into the old one at the place of fewest differences. 8 lines differ: the new line with its blank line before it, and the six changed words. Nothing else moved or changed. The subagent's own proof reports the same, with 14 planted faults refused.
- Every pointer to `docs/TRANSLATION.md` that the split left as it was points at a part that stayed. No skill or rule names the document.
- The key reference's test was read whole, and each exception's reason held against the code. Both key tables of "Anywhere" run on every frame of the game, from the start's tick. Only the smithy's two screens declare a summary. The encyclopedia's search takes its Backspace as typing, as the manual says there. The scene reads W, A, S and D only for the seated notice. The order panel reads the game's own key setting, with Backspace where the game names none.
- Only the order panel reads a key past the mod's own list of keys. One more file reads every key, to time a press for the log, and acts on none.
- With its nine exceptions emptied, the test's check of the real manual failed with exactly the ten problems from six causes that the subagent reported.
- The subagent's 48 breaks on purpose, run again in a scratch clone of its final commits: all 48 caught. It had run them on an earlier pair of its commits, redone afterwards with new messages and the same trees.
- The check of F1: 5 breaks on purpose in a scratch clone, all caught. Two were in the screens' code: a summary planted on the Barter screen, and the smithy's two summaries taken away. Against the subagent's version of the test, both passed all 52 of its tests.
- W, A, S and D: without the four exceptions, the check failed on exactly those four keys. With the manual's line it passes.
- Each commit taken from a subagent carries its patch unchanged: git's patch ids agree.
- 4522 tests pass, 54 more than at the round's start: 52 from the subagent and 2 for F1. Each subagent's suite had passed in its own copy: 4468 with the split, and 4520 with the test.
- No code of the mod changed, and no file of its module: no deploy and no check start were needed. The build in the game's folder is still the one made from 65d2e5e.
- Each of the round's 10 commits built and passed by itself before the push.
- The comparison of the commits found no run of lines written twice. 5 files are changed by more than one commit, each time for another concern; this record by its opening and its end.
- The privacy scan, with this computer's private terms, over the working folder and every branch: nothing open, once with the subagents' branches before anything was taken in, and again before the push.

## Left open

- The key reference's test reads a key apart from its modifier: a reference that dropped "Ctrl plus" before a key would still pass. It is on the backlog. And it checks that a key is named in its place, not that the line about it is right.
- The translation's next family, "Selected:" and "you have", after the smithy's merge. Its account goes into `docs/TRANSLATION-FAMILIES.md`.
- The tour, until the owner takes it up, and Q71 with it.

## What awaits the owner

Nothing new in the game: this round changed no code of the mod, and a player hears nothing new. The smithy's check of round 139 decides the branch's merge, and this round's commits go to `main` with it. Round 139's record says what to do in the smithy.

## The commits

`git log --grep="^Round 140:"` lists them, newest first: on the branch `refactor/smithy` until the merge, and on `main` after it. 10 in all, this record the last: this record's opening, the tour's word, the split, the key reference's test and its line in the rule file, the check of F1, W, A, S and D in the reference, the documents, the status, and this record.
