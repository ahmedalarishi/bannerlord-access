# Round 132: the next tasks, weighed for subagents

Started 2026-12-10. Finished 2026-12-10. State: done. The wiring stands on its branch, refactor/wiring, pushed as a backup; it is merged into `main` only after the owner's check in the game.

## The owner's notes

Given in the assistant's words, as always.

1. Offered three next tasks after round 131, they asked which of them can run on their own and so go to subagents, and which one the assistant should take on directly as the main task.
2. Asked how to split them, they chose: the wiring for the assistant, on its own branch; the game's full stop in Japanese and Chinese for one subagent, and the words of a tab with the signs for another.

## What was decided, and why

- The three tasks touch different files: the words and the rules for a period on one side, how the mod's parts are made on the other. Each worker was told which files the others change, and no two changed one file.
- The subagents worked in scratch clones with no remote, each on a branch of its own. Neither deployed, started the game or pushed. The assistant read every change of the code and of the guards before taking it onto `main`, and wrote the documents.
- The wiring went onto its own branch, as the plan asks of a refactor.
- The status and this record were finished on the branch, as in round 125. The branch holds all of `main` and the wiring, and `main` takes both with the merge.
- A question that came up while building: five screens call one of the game's reads directly, where a seam belongs. The choice easiest to undo was taken: they stay listed in the folder guard, each with its reason, and step 8 takes them with their families. Asked at the end of the round, the owner chose that.

## What was done

### The words of a tab, on `main`

- 15 commits from a subagent: the words of a tab in all 12 languages, the period after a group's name, and the colon before a reason from the language file. `docs/TRANSLATION.md` has them as the third family, and X24 waits in `docs/FIELD-TESTS-SPECIAL.md`.
- What the subagent read in NVDA's files was read again there, in version 2026.3. In its Japanese, at the default level, a period that ends a sentence is said "ピリオド" and "。" "マル"; "、" before a word is silent. Its two Chinese say none of them. The translation guide has the signs that follow.

### The game's own full stop, on `main`

- 9 commits from the other subagent: wherever the mod takes a period off a game's text, it now takes off "。" as well.
- Its documents, in a commit of the assistant's: the translation guide, X25 in the field tests' second part, and what was found beside it in the backlog.

### The wiring, on the branch

Step 7 of `docs/PLAN-2026-12.md`. Each part is held by a guard that was seen failing first.

- One way to write a line once. The log writes once for the session at every level; a scene or a sweep keeps a memory of its own and forgets it when it ends. 18 flags and 5 sets in 14 files that remembered by hand go through it now, so a flag shared by several failures no longer silences the others.
- A scene's own state is found through the game's scene, with the game's lookup `Mission.GetMissionBehavior`, read from the game's code, v1.5.7. Two static slots went, and the horse's turn became an object of the scene.
- One way in for the patches. A patch is a static method that the game calls, so nothing can be handed to it: the patches read one static class, which the start opens before the first patch and closes as the mod unloads. Everything else is handed in.
- Static state only where its reason is written: the patches' way in, the language of the mod's words, and the sound library's state, which belongs to the process.
- One clock, handed to everything that waits or counts time. The log's stamp keeps the local time of day, for a person who reads the log beside a clock.
- One place builds the mod's parts: the root, `src/BannerlordAccess/ModRoot.cs`. The start makes the game's side and hands it in; it went from 880 lines to 335. The root needs no game, so 21 tests run it from fakes.
- The folders stand in one order, and a guard holds every use to it. Its red found 13 uses against the order among 189. Eight were mended in nine commits: six types moved to the folders where they belong, the browsing line of a thing within reach moved into the sentence builder, and the map screen's name moved below everyone who checks it. Five screens still call the game's reads directly and stay listed, each with its reason.
- Two catches that kept silent now say what failed: playing one of the game's interface sounds, and unloading the mod. A script went through all 127 catches of the mod. Of the others that write no line, each hands its failure on or belongs to the log itself.
- The comparison of the commits found five runs of lines written twice. Three became one each; a comment that moved and two constructors' arguments stay.
- The documents follow the code: steps 7 and 8 of the plan, the code map, the sound plan, the rule file for code that needs the running game, `CLAUDE.md`, and three lines in the backlog.

## How it was verified

All of it verified on the development machine.

- The words of a tab: 3921 tests pass, 35 more than before. The check against the game's engine, v1.5.7, finds every one of the 19 texts in each of the 12 languages, with no finding. The subagent's own run outputs show each of its commits passing alone, and 37 breaks on purpose, all caught.
- The game's full stop: 3992 tests pass, 71 more. The subagent's counts from the game's files were made again and agree, once the Harmony module and the mod's own file are left out: 8015 of the 21290 Japanese texts in the game's six modules end in "。". Its 35 breaks ran again on the code as it stands on `main`: all caught.
- Each of the round's 30 commits on `main` built and passed by itself before it was pushed.
- The wiring: 4136 tests pass on the branch, 144 more than on `main`. Each new rule was broken on purpose in a scratch clone: 24 breaks, all caught.
- Each of the branch's 24 commits built and passed by itself, from 4004 tests at the first to 4136.
- The branch's build passed two check starts: the main menu was reached, the game closed by itself when asked, and the log had 33 lines with no warning or error. Its opening lines stand in the order of the owner's two sessions before it, but for the check start's own line about its log folder.
- The privacy scan found nothing open.

## What differs from before

- When the root cannot be made, nothing of the mod runs. Before, each part made before the failure went on running. `docs/BACKLOG.md` holds it.
- On a tour start, the tour's line now comes before the line that says the attack timing is logged. No script or test reads that order.
- The two catches were mended without a test of their own: both stand in code that needs the running game. A guard that every catch logs or hands its failure on is in the backlog.

## Left open

- The five screens and their seams: with step 8, by the owner's word. `docs/DECISIONS.md` has it.
- The tour's first full run, from round 131, waits for a save that names the new Harmony.
- Not verified in the game: anything of this round. The two translation tasks have X24 and X25; the wiring has the check below.

## What awaits the owner

The branch's build is in the game's folder. Its check decides the merge. Everything should sound and read as it did, and any difference is a finding.

1. At the main menu: "Bannerlord Access ready." Ctrl plus F11 for the mod's options: change one setting, change it back, then Escape. Ctrl plus Shift plus F11 for the hearing quiz: one or two directions, then Escape.
2. On the map: "Campaign map", then its keys. F1 to F4, and one screen opened from the map and closed again. On the party screen, Ctrl plus Period on a troop for its encyclopedia page.
3. In a town: F11 twice for the sound check. A target chosen with a bracket key, tracked with Equals, and the beacon on Ctrl plus M. A sweep on Slash. F on a door or a seat.
4. On a horse in a scene: M, until "Horse on course."
5. In a fight, if one comes: a swing with J or L and a block with H. In a battle, the order panel on Backspace.
6. Afterwards, the log has no warning, and its last line counts its lines.

On the owner's word the branch is merged into `main` without a merge commit, and pushed.

## The commits

`git log --grep="^Round 132:"` lists them, newest first: on the branch refactor/wiring until the merge, and on `main` after it. 30 are on `main`; 24 are on the branch alone: the wiring, its documents, the status, this record and the owner's answer.
