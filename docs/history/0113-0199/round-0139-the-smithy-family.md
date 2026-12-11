# Round 139: the smithy family

Started and finished 2026-12-11. State: finished, on the branch `refactor/smithy`, which is pushed as a backup. It is a refactor, so the branch is merged into `main` only after the owner's check in a smithy. The translation's fifth family, and what the game does with an Ironman save on the tour's way, went to `main` in this round.

## The owner's notes

Given in the assistant's words, as always. They are the owner's answers to the question that ended round 138.

1. Next in this session: the plan's step 8 for the smithy, on its own branch, with their check in a smithy.
2. Beside it, other agents: the translation's fifth family, and the reading of what the game does with an Ironman save on the way out, which the tour's first full run waits for.

## What step 8 asked of the smithy family

- Three reads of the game went past any seam, from the family's own files: Period's hint on a piece of the Forge tab and Period's stats on a weapon of the Smelt tab, both the game's tooltip, and the game's text dialog that asks a finished weapon's name. The folder-order guard listed the three files. They go behind a seam, and the guard's entries go.
- Two of the family's builders were single methods: the smithy's list, 42 lines, and the finished weapon's window, 35. The review of round 112 asks one small function a section.
- Nothing a player hears changes.

## What was decided, and why

- A refactor runs on its own branch, as the trade's did. `main` gets the record's opening, the translation's family and the Ironman reading; the rest waits for the owner's check in a smithy.
- No question went to the owner before the building: a refactor changes no key, no word and no default.
- One seam for the smithy, with its three reads: the smithy's side of the game, which one adapter holds. The trade's popup stays a seam of its own, so that each screen is handed only what it uses.
- Where no game stands behind the screens, one stand-in serves both seams: it reads nothing and asks nothing.
- The adapter of round 122's name dialog took the seam's name first, in a commit of its own and moved whole, so that git follows the file.
- The window lost the parameter that stood in for the dialog in its tests. Its test now hands the fake seam to the registration, as the trade's tests do, so the registration's own wiring runs in it.
- The family's other longer members stay as they are: each is one section, one reading or one decision, not a builder of several sections.
- The fifth family's words got two homes of their own, where the fourth family's could have taken them. They stay: the guard of every word of a family names a home whole, so each language could come in a commit of its own. One later commit can fold them together with the ids unchanged, and the backlog has it.
- Whether the tour may walk an Ironman save is the owner's to say. It waits as Q71 in the open questions, and not only in the tour's document.

## What was done

### The seam

- `Abstractions/ISmithyGame.cs` holds a piece's hint, a weapon's stats, and the dialog for a name. Its adapter, `Abstractions/Adapters/SmithyGameAdapter.cs`, reads the two through the tooltip adapter that the trade shares, and asks the name as round 122 wrote it. The root hands the seam to the registration, the start makes the adapter, and the tests hand in a fake.
- The folder-order guard lists one screen now, the board game.

### The cut

- The smithy's list builder went from 42 lines to 21: the tab row and the main row each have a function. The window's builder went from 35 lines to 11: the numbers, the verdict with the name, and Done each have one.
- The bodies moved whole. With white space ignored, the diff holds only the calls and the new functions' heads, and the rows come in the same order.
- In the family's six files the longest member is now the registration, 46 lines of one declaration; then the reading of the design for the change line, 32, and what a smelt did, 31. A small script counted every member at the commit before the cut and after it, and found the two builders' lengths that the files show.

### The tests

- Two new tests hear Period on a piece and on a weapon, which no test reached before: the game's tooltip cannot run offline.
- The test of the name's dialog answers the fake seam through the registration, and holds the dialog's title, the game's text with its id.

### The translation's fifth family, on `main`

- 18 commits from a subagent, tests first, in a scratch copy. Names the mod says where the game gives none, "Unnamed item", "Unnamed option", "Character" and the kingdom screen's five tabs, in `src/BannerlordAccess/Services/FallbackNames.cs`. The words of a state that a screen shows by its look alone, a perk's four, a share's lock and a locked troop's reason, in `src/BannerlordAccess/Services/StateWords.cs`. And the scene's "you", which is the short word of round 137 now.
- All in the 12 languages, each language in a commit of its own. `docs/TRANSLATION.md` has the family, with where each word came from.
- Left for a later family on purpose: "Selected:" and "you have", which stand in the smithy's code that this round cut on its branch. Each gets one home after the merge.
- The commits were rebuilt on `main`'s tip. Each kept its message, author and date, and the new tip's files differ from the subagent's only by the tour's document, which `main` gained in this round.
- The assistant read every commit's code: the two homes, the 9 lines in 7 files that wrote "Unnamed item" by hand, the other places that take the words now, and the two guards.
- In a commit of the assistant's: the manual, X29 and X30 in the field tests' second part, the backlog and the code map. The manual's list of a perk's states lacked the fifth, "choose the earlier perk first", which the mod has said all along.
- The comparison of the commits found the test of a perk's states and its German twin building the same skill, nine lines each. One helper builds it now, in a commit of its own.

### An Ironman save on the tour's way, on `main`

- A subagent read the game's code, v1.5.7, from the start with `/continuegame` to the close through the window, for a campaign in Ironman mode. It read and searched only: no game ran, and no save or settings file was opened.
- What it found stands in `docs/UNATTENDED-TOUR.md`, in a commit of the assistant's. In short: the load is the same in both modes and writes no save; every save of such a campaign goes to its one slot; the save at the game's end comes only with the player's own hero dying without an heir; nothing on the way out reads the mode; and the belt stands on the one way a save is written and deleted, in both modes.
- New beside the mode: a load can write the game's settings file, when the clan stands in a kingdom and the game's mark of that playthrough is not set yet. The braces would fail such a run on its settings. The early autosave does not look at the time, and the encounter menu can ask for it with no click.
- The tour as built stops on an Ironman save at the map, before its first screen. Whether it may walk one is Q71: a write past the belt would replace that campaign's only save, and the braces keep no copy.

### Found in passing

- The plan's step 5 still named the kinds of an option as the translation's next family, true only until round 131. It says now where the families stand, on the branch.

## How it was verified

All of it verified on the development machine.

- The tests came first: 4468 pass, 58 more than at the round's start: 56 from the translation and 2 for the smithy. The three tests of the seam failed first, each with the screen reaching for the game's libraries. The folder-order guard then named the three files as in order, and they left its list.
- 18 breaks on purpose in a scratch clone, all caught: 5 on the seam's use, 1 on the folder guard, and 12 on the cut's functions.
- The translation's subagent broke its rules 86 times, in a scratch copy of its own. 84 were caught at once. Two took out a form of the guard of one home that another form's case also held, until it gave each its own case. All 86 ran again here, in a scratch clone of `main`'s tip with the shared setup of the perk tests: all 86 caught, each by tests of the words it broke.
- Read from the game's code, v1.5.7: the five states of a perk that the character sheet's words name, and the kingdom screen's five tab labels, each set from the game's own text.
- Read from the game's files, v1.5.7: the mod's five tab names in the 12 languages, against the game's own words for those tabs. 53 of the 60 are the game's to the letter. 6 differ only by the game's grammar marks, in Italian and Polish, where the Polish mark asks for the plural that the mod's word is. One is the choice that the translation's document gives: Russian "Fiefs" written out, where the tab says it short with a period.
- The check against the game's engine, run here on `main`'s tip: the engine of v1.5.7, 45 texts of the mod's, all 45 in each of the 12 languages, and no finding.
- Every build had no warning and no error.
- The build made from 2a649f8 passed a check start: the main menu was reached, the game closed by itself when asked, and the log had 35 lines, with no warning or error and nothing private. Its second line names the commit. After the branch was rebuilt on `main`'s tip, the build made from 65d2e5e passed one the same way: the main menu, the game closed by itself, 33 lines with no warning or error and nothing private.
- That build is in the game's folder, with the 12 language files of the fifth family, each the same as its source. The owner's two logs were copied aside first, and both check starts left them as they were.
- The rebuilt branch carries the same changes as before: `git range-diff` finds each of its four commits unchanged by the rebuild. The whole suite passed on its tip.
- The subagent's report on the Ironman save was read again here, claim by claim, in the decompiled code: the game's end and its one caller, the save tick's one slot, both autosaves and their callers, the settings write on a load, the time set at a load's end, the menu's init on the map's return, the escape menu's closed rows, the belt's two places, the close, and every read of the mode. Each agreed with the report.
- Each of the round's commits built and passed by itself before its push: the 23 on `main`, and the branch's 7.
- The comparison of the commits named one run of lines written twice: the nine of the perk states' two tests, which one helper builds now. It names the run in three places, since it counts the lines as each commit added them. 12 files are changed by more than one commit, each time for another concern; this record by its opening and its end.
- The privacy scan, over the working folder and every branch, found nothing open before each push.

## Left open

- What the adapter reads of the game runs only in the game, so no test runs it. The owner's check of Period and of the name covers it.
- The finished weapon's window and its dialog need a forged weapon, and so the materials for one: charcoal, refined from hardwood. Without them the check reaches the tabs and Period, not the window.
- The board game comes last for step 8, on its own branch. With it the plan is done.
- The translation's next family, "Selected:" and "you have", after the smithy's merge. `docs/TRANSLATION.md` is at its size limit, so it is split by purpose first. No native speaker has read the words of any family yet; the document says what to read first in the fifth.

## What awaits the owner

The branch's build is in the game's folder. Its check decides the merge. Everything should sound and read as it did, and any difference is a finding.

1. In a town's smithy: every row of each tab once. Left and Right on the tab row, then the game's own Q and E (W1).
2. Period on a piece of the Forge tab (W4), and on a weapon of the Smelt tab: the game's own numbers, as the mouse would show them.
3. With the materials for a weapon: forge one. In the window with it, every row once, H, Space on "Name:" and a new name (W10), then Done.
4. Afterwards, the log has no warning, and its last line counts its lines.
5. Whenever the game is in German: X29 and X30, the fifth family. They are on `main` already, and the branch's build carries them.

On the owner's word the branch is merged into `main` without a merge commit, and pushed. Then the branch is deleted.

## The commits

`git log --grep="^Round 139:"` lists them, newest first: on the branch `refactor/smithy` until the merge, and on `main` after it. 30 in all, this record the last. 23 are on `main`: this record's opening, the tour's document, the translation's 18, the assistant's commit of its documents, the shared setup of the perk tests, and Q71. 7 are on the branch alone: the adapter's new name, the seam, the cut, their documents, the status, the plan's line on the translation, and this record.
