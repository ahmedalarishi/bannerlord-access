# Round 116: tests for the screens no test runs

Started and finished 2026-12-04. State: finished.

Step 4 of the plan, `docs/PLAN-2026-12.md`: a test for every line of the seven screens no test ran yet, with no game and no change to what the mod does. The step was too big to check in one go, so it went one screen at a time in the plan's order, and each screen was a checkpoint: tested, committed and pushed. Where a pinned line broke a rule already set, it was mended in a commit of its own; each such mend is named below.

## The owner's notes

Given in the assistant's words, as always.

1. Step 2's numbers pleased the owner, who gave the word for the next steps. The next step that needs no game is step 4.

## How the names are checked

The plan has each builder state which view model types it reads, so that the contract test checks its names exactly. Listing the names a second time beside each builder would drift from the code, as two hand-kept lists in the contract test show. So each fake of a view model names the game type it stands for, and one contract test holds every member of every such fake to that exact type. The screen's tests prove that the builder reads the fake's names; together the two check the builder's names against the game.

## What was done, screen by screen

By the plan's order:

1. The mechanism: the marks on the fakes and the contract check, with planted samples. Done, with the character sheet. Since the journal, a screen's test also fails when the builder writes a warning or an error, as it does for a name its fake lacks: a default can read the same as the right value, and then only the warning tells.
2. Character sheet: done. Nine tests pin every row of the sheet and of a skill's details, and what Space, Left and Right do. Thirteen fakes stand for game types. Twelve breaks were tried in a scratch clone, and each was caught. Two pinned lines wait for an ear: P7.
3. Journal: done. Ten tests pin the quest journal and the saved games, every row at both levels, what Space, Left and Right do, and the save screen's hint. Six fakes stand for game types. Twenty-eight breaks were tried in a scratch clone, and each was caught; one of them, a misspelled read whose default read the same, only the quiet log could catch. Reading the game's prefabs found four places where the lines differ from the screen: Q24 to Q27. They are pinned as they are, each with its question beside it, and are put to the owner at the round's end.
4. Settlement panel: done. Ten tests pin every row the panel reads in a town and in a village, crime and a shipyard only where the screen shows them, what Right and Space do, the issue rows and the panel's hint. Five fakes stand for game types. The two fakes of the game's tooltip moved to the shared fakes, marked with their game types.
   The contract test now also holds a fake's private fields to the game, since the mod reads some of the game's private fields, such as a tooltip's content. Thirty-five breaks were tried in a scratch clone, and each was caught; three first had to be rewritten so that they compiled. Reading the game's prefabs, view models and texts found four places where the panel differs from the screen: Q28 to Q31.
5. Appearance: done. Eighteen tests pin every row of the seven categories, what Left, Right and Space do on them, and the screen's name, hint and Tab key. Five fakes stand for game types. Fifty-nine breaks were tried in a scratch clone, and each was caught. Reading the game's prefabs, view models and texts found three ways the screen differs from the game's: Q32 to Q34.
   The first test found every slider read with two colons, "Eye Size:: 70 percent, high": the game ends each slider's name with a colon of its own. The label rule of round 89 mended it, and the manual already showed one colon. It changes what the mod says, but it mends a line that broke a rule already set, so it needed no question. P14 checks it in the game.
   Left open: whether the game gives a female figure beards is decided in the engine, not in the game's code. The screen hides the beard grid for a female; the mod reads it whenever the game's list has any.
6. Clan panels: done. Twenty-five tests already ran the list and its panels. Fifteen new ones pin every row they left out, forty in all: the strip and the money, every part of the four tabs, the workshop, alley, supporters, garrison and fief panels, a party in an army or disbanding, and the screen's name, hint and card popup. Twenty-five fakes stand for game types, with the game's own texts, icons and links. The game's selector now has one shared fake, held to the game for the options screen, the appearance screen and the workshop's share.
   Sixty-seven breaks were tried in a scratch clone. Sixty-six were caught at once. The last, a disbanding party reading the members and roles the game hides, was caught once the test's party had a hero and a role. Reading the game's prefabs, view models and texts found three ways the screen differs from the game's: Q35 to Q37.
   Two controls broke the rule that a disabled row says the game's reason, and were mended: a garrison's auto recruitment switch, which the game greys out with the other switches while it locks the party's actions, and the wage limit with its box. They change what the player hears, mend a rule already set, and can be taken back. X12 checks them in the game.
7. Board game: done. Ten tests already ran the grid. Eighteen new ones pin the rest: the controls behind Slash with their status, dice, rules and forfeit rows; the dice after a turn and Period's whole board; the screen's name, keys, hint and muted messages, with and without the setting that repeats a move; and on the grid, a board missing or being set up, a pawn without moves or with more than twelve, a captured pawn, and Puluc's track.
   Thirteen fakes stand for game types, among them Konane's board, Mu Torere's and the opponent. Three copies of a board fake became one. Five classes of screen tests each kept a copy of the helpers that read a list's rows; one copy now stands in the base class they share. Forty-three breaks were tried in a scratch clone, and each was caught. Reading the game's prefab, view models and texts found five ways the controls list differs from the screen: Q38.
   One fault was found and mended, test first. In the placing stage of Seega and Bagh Chal, the mod read Konane's list of removable pawns, which only Konane's board has, and the log got a warning. The read is now quiet on a board without the list. It changes only the log. B6 checks it in the game.
   The manual said Home at the board reads the game, the opponent and the bet. It reads the screen's name and whose turn it is; the line with the bet is the first row behind Slash. The manual and B2 were mended. Puluc's two home bases, which the grid reads as spaces 12 and 13, went to the backlog.
8. Kingdom: done. No test ran the kingdom screen. Forty-nine tests now pin it: thirty for the kingdom screen with its five tabs, its category row, its two buttons and its gift popup; six for the election popup; thirteen for the army management screen. Twenty-two fakes stand for game types. The tests of four screens each kept a copy of the game's hover hint, the clan tests one of a hero and the settlement panel's one of a line of text; each now stands once among the shared fakes.
   Reading the game's prefabs, view models and texts, v1.5.7, found lines that broke rules already set. Each was mended in its own commit, test first, and each can be taken back:
   - A fief read a garrison and a militia that the game never fills, 0 for every fief, and a governor it never fills either. It now reads the defenders, which the screen's row shows.
   - The Leave Kingdom button and a party that cannot join an army say the game's reason while greyed out. While the game greys out army management's Done, the keys add Done's reason, as the election popup's do.
   - A clan's, an army's and an army party's numbers follow the screen's columns. A clan's tier lost a stray space.
   - A kingdom at peace reads its agreements in the game's words, and army management its totals and its cohesion boost. The leader and the war strategy join their labels through the shared joiner.
   - With no tab shown, the first stands in, as in the game's own fallback; the mod had the second.
   - The keys of the character sheet, barter and army management promised R as the game's reset. In v1.5.7 the reset is a gamepad button only. The hints and the manual no longer promise it; P15 and X13 check it in the game. A reset for a keyboard player went to the backlog, since a new key is the owner's. So did saying the game's refusal at the moment Enter is pressed.
   Of 110 breaks tried in a scratch clone, 107 were caught at once. The last three each read a button's gate from another button: Support from Expel's, Manage from Create Army's, the cohesion boost from the disbanding's. Their tests had greyed out every button at once; they now grey them out one at a time, and the three were caught. The fifteen breaks those tests had caught before were caught again.
   Six ways the screens differ from the game's await the owner: Q39 to Q44. The manual's kingdom section, X2 and the new X14 say what a player hears.

## Found along the way

Two tests failed by chance in the whole suite while the journal was checked. Each cause was found and mended, tests first.

- The sound cost test failed in four of six whole runs. It times the library by the clock, and the suite runs its classes side by side, so the clock also counted the wait for the processor. Alone, 16 voices read 4.9 percent of a core, the same in three runs; in the suite, from 5.9 to 21.4 percent, against a bound of 16.
- That test now runs alone, after the others, in half-second runs. Inside the suite it reads 4.7 to 5.3 percent, in four runs out of four. The price is about three seconds: the suite's own count went from 18 to 20 seconds to 21 to 24. A guard keeps any test that starts a stopwatch in that collection. It had passed in round 115's runs; what made it fail more often now was not measured.
- A tools test failed once in six runs on a blank first line. The helper that runs another program took the end of each of its two outputs for a blank line, and the two ends can come before the first real line. Lines are now taken one at a time, and an end is no line.

Five breaks of these two mends were tried in the scratch clone, and each was caught.

At the round's end, the code map's steps for a screen, the screen rules and the add-screen skill still said that a hand-built list's names are checked only when the list names its types: the plan's first idea. They now say how this round checks them, and the test rules name the fakes' two marks.

## What was verified, and how

- Each mend was seen failing first, then passing.
- Each screen's tests were broken on purpose in a scratch clone: 359 breaks in all, the five of the two chance failures among them. Each was caught, some only once a test was made stronger, as the items above say.
- The whole suite passes: 2,776 tests, where the round began with 2,629. Its own count in the last two runs: 26 and 22 seconds.
- Each commit was built and tested by itself before its push.
- A deploy and a check start, with the owner's two logs copied aside first: the main menu was reached, the game closed by itself, the log held no warning or error, and its second line named the build.

## What was not verified

- No line of this round has been heard in the game. The field tests hold what changed: P14, P15, X12, X13, B2, B6, X2 and X14. The kingdom screen and army management have never been in the field.
- Whether the game gives a female figure beards: the engine decides it, not the game's code.

## What awaits the owner

- This round's questions, Q24 to Q44, and in the areas it touched, Q4, Q5, Q9 and Q22. They are put with the question dialog at the round's end.
- The field tests above.

## Slips of this round, mended before any push

- Army management first gave your own party the game's reason for a party that cannot join: the game's check holds one, but your party's card takes no hover and shows none. The row now says no reason.
- The kingdom's fakes began the Policies tab on the policies you could propose, from a misreading of the game's code: the game's view model starts on the active policies. The pins, the manual, X2 and Q39 had followed the fake, and agreed with each other. A second reading of the code, and of the prefab, found it, and one commit mended them all. The mod's code reads the game's mode, and was right.
- A commit message counted three long dashes where a count gave five. The commit was the newest and not yet pushed, and its message was corrected.
- The comparison of the commits found the selection of a clan written twice, in the fakes of the Clans tab and of the gift popup. It now stands once, in a commit of its own.

## Pointers

- The plan, with step 4 marked done: `docs/PLAN-2026-12.md`, under "Step 4".
- How a fake is held to the game: `.claude/rules/tests.md`.
- The questions: `docs/OPEN-QUESTIONS.md`. The field tests: `docs/FIELD-TESTS.md`.
