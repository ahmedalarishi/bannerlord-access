# Round 118: the choices of round 117 answered

Started 2026-12-04, finished 2026-12-05. State: finished.

At the end of round 117 the owner answered Q45 to Q53: whether to keep what that round chose while building, screen by screen, and two proposals. Most of the choices stay. This round records the answers and builds the four that change what the mod does, each a test first, then the code. Two more questions, Q54 and Q55, were put to the owner before the party's popup was built.

## The owner's notes

Given in the assistant's words, as always. Each answer is a line in `docs/DECISIONS.md`.

1. Q45: Space on a party in the settlement panel opens the party's popup and reads its actions as rows; Space on one takes it.
2. Q46, one at a time: the settlement panel's four choices stay. A party's description, food, speed and view distance are read in its popup, not on its row. The encyclopedia key meant is Ctrl plus Period.
3. Q47, one at a time: on the appearance screen, the buttons' order, "Markings" and what the screen hides stay. Change Clothing says "selected" while the figure is dressed.
4. Q48, Q50, Q51 and Q52: the choices on the clan screen, the kingdom screen and the election popup all stay.
5. Q49, one at a time: "Dice, not rolled" and "1 of 2" stay. Right and Left on How to Play stay for now: the owner judges them in the game before they are settled. On the last page, Right says that there is no next page, as the greyed-out arrow shows.
6. Q53: in a siege, the army's cards on army management leave out a party's cost and "in the army", as the screen does.
7. Q54, asked before Q45 was built: the party's popup closes on Left, which goes back to the party's row, and on its last row, "Close", which stands for the popup's X button.
8. Q55: Space reads the whole popup, its name and its lines, then stands on its first action. The name and the lines stay rows above it. A party without actions stops on its last line.

## Progress

1. The record and the decisions: done. Nine questions left the open list, and their answers are lines in the decisions.
2. Q53, Q47 and Q49: done. Three commits answer them, tests first, and one brings the manual, B8, P18 and X14 along.
   Q53: in a siege, the army's cards leave out a party's cost and "in the army", by the game's own flag. The parties that could join keep their cost.
   Q47: Change Clothing says "selected" while the figure is dressed, as its look shows.
   Q49: where the rules window greys out its arrow, Right on the last page says "No next page." Left on the first page says "No previous page." by the same rule.
   Eleven breaks were tried in a scratch clone, and each was caught. One of them, every button saying "selected" while the figure is dressed, was caught only after a fifth commit made the test hold the whole tab.
3. Q45, with Q54 and Q55: done. Two pieces of the engine came first, each with its tests: a list lets go of what it holds open once the focus leaves it, and Space can change what a list shows, as Left and Right already could.
   The panel: Space on a party opens the game's popup in the panel's place, reads its name and its lines, and stands on its first action, or on its last line where there is none. Left on any row and the Close row go back to the party's row. An action is closed by the game itself, and leaving the panel closes the popup quietly.
   The manual, T5 and the code map follow. 28 breaks were tried in a scratch clone, and each was caught. Three of them did not compile at first, and were written again so they did.
4. The round's end: the comparison of the round's commits found four lines written twice in the popup's tests, and one more commit made them a single helper. Nothing was chosen while building that needs the owner's word.
   The build was deployed, and its check start reached the main menu, with no warning in the log. What the round changed waits for the game: T5, B8, P18 and X14.
