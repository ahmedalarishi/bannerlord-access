# Round 132: the next tasks, weighed for subagents

Started 2026-12-10. State: open.

## The owner's notes

Given in the assistant's words, as always.

1. Offered three next tasks after round 131, they asked which of them can run on their own and so go to subagents, and which one the assistant should take on directly as the main task.
2. Asked how to split them, they chose: the wiring for the assistant, on its own branch; the game's full stop in Japanese and Chinese for one subagent, and the words of a tab with the signs for another.

## Progress

- The record opens.
- Two subagents work in scratch clones with no remote, each on a branch of its own. One takes the game's full stop, "。", wherever the mod takes a period off a game's text. The other takes the words of a tab in all 12 languages, with the period after a group's name and the colon before a reason from the language file. Neither deploys, starts the game or pushes.
- Each was told which files the others change, so that no two workers change one file. The documents are left to the assistant.
- The wiring, step 7 of the plan, is the assistant's, on the branch refactor/wiring: one clock, one way to log once, one place that builds everything, one way in for the Harmony patches, the misplaced types moved. Its commits say where it stands.
- The words of a tab came back first: 15 commits, taken onto `main` unchanged. The assistant read every change of the code and of the guards: no guard was loosened. The subagent's own run outputs show each commit passing alone and 37 breaks on purpose, all caught.
- Verified on the development machine after they came in: 3921 tests pass, 35 more than before; the check against the game's engine, v1.5.7, finds every one of the 19 texts in each of the 12 languages, with no finding.
- What the subagent read in NVDA's files was read again there, in version 2026.3. In its Japanese, at the default level, a period that ends a sentence is said "ピリオド" and "。" "マル"; "、" before a word is silent. Its two Chinese say none of them. The translation guide has the signs that follow from it.
- Pushed to `main` after the three checks: the words of a tab, their documents, and the record's progress. Each of those 19 commits built and passed by itself.
- The game's own full stop came back next: 9 commits, taken onto `main` unchanged, with no conflict with the words of a tab. The assistant read the rule and every place it changed. Verified on the development machine after they came in: 3992 tests pass, 71 more. The subagent's counts from the game's files were made again and agree, once the Harmony module and the mod's own file are left out of them: 8015 of the 21290 Japanese texts in the game's six modules end in "。". Its 35 breaks ran again on the integrated code: all caught.
- The wiring, on its branch, not pushed yet: one way to log once, with a guard; the scene's own state found through the game's scene; one way in for the patches, with a guard; static state kept only where a reason is written; one clock; and one place that builds the mod's parts, the root, which runs under 21 tests. The start went from 880 lines to 332.
