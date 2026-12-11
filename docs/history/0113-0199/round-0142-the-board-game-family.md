# Round 142: the board game family

Started and finished 2026-12-12. State: finished, on the branch `refactor/board-game`, which is pushed as a backup. It is a refactor, so the branch is merged into `main` only after the owner's check at a tavern's board. Q72's answer, the translation's sixth family and the move of the field tests' watch list went to `main` in this round.

## The owner's notes

Given in the assistant's words, as always.

1. Through the question dialog at the end of round 141, they chose the next work: the plan's step 8 for the board game, and the translation's sixth family.
2. On Q72 they chose to leave a perk's two effects as they are, also where the two run together.

## What step 8 asked of the board game family

- The board game was the last screen that called one of the game's reads past any seam. Its narration made the game's adapter itself, on every call, and the folder-order guard listed it with that reason. It goes behind a seam, and the guard's list is then empty.
- Two of its builders were single methods: Space on a square, 98 lines, and the controls behind Slash, 44. The review of round 112 asks one small function a section.
- Nothing a player hears changes.

## What was decided, and why

- A refactor runs on its own branch, as the trade's and the smithy's did. `main` gets the record's opening, Q72's answer, the translation's family and the documents that are not the board game's; the rest waits for the owner's check at a board.
- No question went to the owner before the building: a refactor changes no key, no word and no default.
- One seam, the board game's side of the game, with nine questions: finding the board, whether it is ready, the placing stage, whose turn it is, the board's pawns and squares, a pawn's moves, a move, and in Konane's opening the pawns that may come off and the taking off of one. How the adapter finds the game's logic stays inside it.
- The board's pawn and its picture of the board moved beside the seams first, whole and in a commit of their own, so that the seam can name them and git follows the files.
- The board game's own tests keep running the real adapter, over a board of plain objects: what the adapter reads is names, and those objects are what test them offline. The other screens' tests hand in a fake with no board.
- Where no game stands behind the screens, the stand-in finds no board, as it reads nothing for the other seams. The tests of the root and of the other screens hand in that same stand-in: the comparison of the commits found a copy of it among the tests' fakes, and the copy went.
- The setting that repeats a move is read when the screens are registered, as before.
- The board game stays a class of plain functions, with what it keeps for each screen beside it. Making it a class of rows, as the smithy and the trade are, would change more than step 8 asks.
- The family's other longer members stay as they are. The composer's three, 48, 46 and 42 lines, each build one sentence. The adapter's reading of the board, 55 lines, is no screen builder: it reads the squares in one pass, and each side has a function of its own already.
- Four rules of Space on a square that no test held got a test each, in a commit before the cut, so that the cut is proven against them. Two did not, on purpose: see "Found in passing".
- The field tests' first part would have passed its limit of 20,000 characters with the branch's two items. Its watch list, what every log is read for, moved whole to the end of the second part, on `main`: its items too wait for something a sitting cannot walk to. No item was cut to make room.
- The sixth family's words got a home of their own, as the fifth's did: the guard of every word of a family names a home whole.

## What was done

### The seam

- `Abstractions/IBoardGame.cs` holds the nine questions. Its adapter, `Abstractions/Adapters/BoardGameAdapter.cs`, is the one the screen used to make itself. The root hands the seam to the registration, the start makes the adapter, and the tests hand in a fake.
- The folder-order guard's list of uses that wait for a seam is empty.

### The cut

- Space on a square went from 98 lines to 31. It asks in turn about the board and the turn, Konane's opening, a selected pawn's move, an empty square, and last a pawn, each in a function of its own; the four facts of the square that those share stand in one small class.
- The controls went from 44 lines to 18: the turn's row, the dice's rows, the rules' rows and Forfeit each have a function.
- The lines moved whole. A small script found every line of the two methods in the new file, with the square's names, apart from the two lines that the square now gathers, two comments that became summaries, and one branch that became a return.
- In the family's files the longest member is now the adapter's reading of the board, 55 lines; then the composer's three sentences; then Space on a square, 31.

### The tests

- Three tests run the screen through its registration, with a fake of the game's side: the board it is handed is the board it reads; the setting that repeats a move, heard now as the move's words; and a screen with no game behind it. They take the place of four checks that the registration named the narration's functions: a function made at the registration cannot be compared.
- Four tests hold rules of Space that no test held: in Konane's opening a pawn that is not removable stays; outside the opening Konane's list is not asked; a move lets go of the selection; a placement is not told again by the turn line, on a square off the diagonal.

### The translation's sixth family, on `main`

- 15 commits from a subagent, tests first, in a scratch copy, taken onto `main` as they were, with their messages, authors and dates. "Selected:" and "you have" have one home, `src/BannerlordAccess/Services/LabelWords.cs`. Six lines in three files wrote them by hand: the Smelt and the Refine tab's chosen item, a weapon's count, a short material's count, a trade row's count, and the order panel's chosen formations.
- The two counts now go in as the game's numbers, so that a translation can decide by them. English is unchanged: a whole number reads the same either way.
- All in the 12 languages, each language in a commit of its own. Of the 24 words, 20 are the game's, 2 are NVDA's and 2 are plain words built from the game's. `docs/TRANSLATION-FAMILIES.md` has the family, with where each word came from and what a native speaker should read first.
- The assistant read the commits' code: the home, the six lines, the guard's new forms and cases, and the German tests.
- In commits of the assistant's: the manual, X31 and X32 in the field tests' second part, and the backlog. The English words that the family found beside its own wait in the backlog for a later family.

## Found in passing

- Puluc's waiting pawns. Every Puluc pawn starts beside the track and enters after a roll, and Puluc declares no placing stage (read from the game's code, v1.5.7). The mod marks "place here" and takes a pawn from off the board only in a placing stage. So Space may have no way to bring a Puluc pawn onto the track. The rule is older than this round, and no test pins it now: a test would hold a rule that may be the fault. B10 asks it at the board, and the backlog keeps it. A fix would change what a player hears, so it waits for the owner's word and for the merge.
- A pawn without a handle cannot come through the adapter, which reads every pawn with one. The screen's refusal for it stays as a guard of the seam's type, and no test reaches it.

## How it was verified

All of it verified on the development machine.

- The tests came first: 4546 pass on the branch, 23 more than at the round's start: 17 from the translation, 2 for the seam and 4 for Space's rules. 4540 pass on `main`. The three tests of the seam failed first, each with the screen reaching for the game's libraries. The folder-order guard then named the board game as in order, and it left its list.
- Breaks on purpose in a scratch clone. On the seam, 8, all caught: the screen handed no game's side in four places, the setting forced either way, the stand-in finding a board, and the adapter handing its logic for the board. On the cut's functions, 26: 20 caught at first; with the four new tests 24, each new test by the break it was written for; the two left are named above.
- The translation's subagent broke its rules 28 times in a scratch copy of its own, all caught. All 28 ran again here, in a fresh clone of its branch: all caught, each by tests of the words it broke.
- The four new tests also pass over the narration as it stood before the cut.
- Read from the game's code, v1.5.7, in the installed library: Puluc's waiting pawns, their move from beside the track, and that Puluc has no placing stage. Round 131's decompiled copy says the same. Konane's list of removable pawns is filled only in its opening, and its unfocus step empties it.
- Read from the game's files, v1.5.7: three of the family's sources, German "Ihr habt" and "ausgewählt" and Russian "У вас", and the German word for smelting that X31 names.
- The check against the game's engine, run here on `main`'s tip: 47 texts of the mod's, all 47 in each of the 12 languages, and no finding.
- Every build had no warning and no error.
- The build made from e703fae passed a check start: the main menu was reached, the game closed by itself when asked, and the log had 33 lines, with no warning or error and nothing private. Its build line named that commit. The branch's last build, made from 13c9120 after its rebuilds, passed one the same way: 33 lines, no warning or error, nothing private, and a build line that names 13c9120.
- That build is in the game's folder, with the 12 languages' files, all 24 the same as their sources. The owner's two logs were copied aside first, and the check starts left them as they were.
- The branch was rebuilt on `main`'s tip, with the four tests' commit moved before the cut, and once more to fold the shared stand-in into the seam's commit. Each time `git range-diff` found every other commit's change the same. Each count in a message is the one measured at its commit.
- Each of the round's commits built and passed by itself before its push: the 19 on `main`, and the branch's 9.
- The comparison of the commits found one run of lines written twice: the stand-in, copied among the tests' fakes. The copy went, and the comparison then found none. Six files are changed by more than one commit, each time for a concern of its own.
- The privacy scan, over the working folder and every branch, found nothing open before each push.

## Left open

- What the game's own objects give the adapter is read only in the game. The owner's check at the board covers it (B9).
- Puluc's waiting pawns: B10, then the owner's word.
- No native speaker has read the words of any family yet; the families' document says what to read first in the sixth.
- With the merge the plan is done. What comes after it is the owner's to choose.

## What awaits the owner

The branch's build is in the game's folder. Its check decides the merge. Everything should sound and read as it did, and any difference is a finding.

1. At a tavern's board: one whole game, every kind of key once: the squares, Space to select and to move, Period, Home and Slash's rows (B9).
2. Then Puluc, after a roll, with a pawn still beside the track: can it be brought on, and what does Space say on its square (B10).
3. Afterwards, the log has no warning, and its last line counts its lines.
4. Whenever the game is in German: X31 and X32, the sixth family. They are on `main` already, and the branch's build carries them.

On the owner's word the branch is merged into `main` without a merge commit, and pushed. Then the branch is deleted.

## The commits

`git log --grep="^Round 142:"` lists them, newest first: on the branch `refactor/board-game` until the merge, and on `main` after it. 28 in all, this record the last. 19 are on `main`: this record's opening, Q72, the translation's 15, the watch list's move, and the assistant's commit of the family's documents. 9 are on the branch alone: the pawn and the board's picture, the seam, the four tests, the cut, their documents, the field test of the branch, Puluc's waiting pawns, the status, and this record.
