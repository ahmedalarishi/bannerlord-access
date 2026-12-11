# Round 137: the trade family

Started 2026-12-11. State: in progress.

## The owner's notes

None of its own. The work is what the owner chose in round 136: the plan's step 8, one family at a time, each on a branch of its own with their check on its screen, the trade first; and beside it a subagent on the translation's fourth family.

## What step 8 asks of the trade family

- Period on the inventory and trade screen reads the game's item popup directly, from `src/BannerlordAccess/Narration/KnownScreens.Trade.cs`: its stats and its trade rumors. That read goes behind a seam, and the folder-order guard's entry for the file goes.
- The family's two list builders are single methods: the trade's 258 lines, the barter's 116. The review of round 112 asks one small function a section.
- Nothing a player hears changes.

## How

1. On `main`: this record, opened.
2. On the branch `refactor/trade`, tests first: the popup's two parts joined by a tested builder; the seam, its adapter and the wiring; then each builder cut by section, each part moved whole first and compared with the commit before.
3. The translation's fourth family reaches `main` once its changes are read and checked here. The branch is then rebuilt on `main`'s tip before its first push.
4. A deploy, a check start, the three checks, and the branch pushed as a backup. The owner's check on a trade screen decides the merge.

## Progress

- The record is opened. The subagent works on the translation in a clone of its own.
