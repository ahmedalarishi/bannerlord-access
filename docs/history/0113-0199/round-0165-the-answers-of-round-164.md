# Round 165: the answers of round 164

Started and finished 2026-12-24. State: finished.

## The owner's notes

No log opens this round. It comes from the dialogs that closed round 164.

1. No bigger task until the owner has played and sent notes.
2. The troop deployment mode rests. The owner has a design of their own for it and sends it later. Two answers are given already: a formation's place is told from where the player stands, and the order "Move to Position" begins the moving.
3. What is built now:
   - 3.1. Beside a menu, who is at war with the player is called "hostile".
   - 3.2. In a barter Ctrl plus Space on a row offers its whole group.
   - 3.3. The party screen gets a row for each of its two popups, at the head of the player's troops.
   - 3.4. In the inventory U pressed twice slaughters an animal. Horses stay out.
   - 3.5. Space on a person of a settlement's panel opens the popup, as a click does.
   - 3.6. Where a row of the kingdom screen or of an election names several, each name gets a row.
4. What waits: the encyclopedia's extras, which the owner judges in the game first; and the appearance screen, whose colors, styles and shapes are to get words later.
5. On a keyboard that is not a US one the owner cannot judge whose word a key of the game's should have. It stays the game's.
6. Where other tasks stand on their own, helpers build them alongside.

One question had been put wrongly. It said that a visit only leads to the person. The owner said that the talk begins by itself, and it does: their logs show it, and so does the game's code.

## What the game's code shows

Read from the game's code and files, v1.5.7. What the keys do stands in `docs/KEYS.md`.

- The party screen's two popups are always on their buttons for the mouse. By key only a gamepad opens them. What was changed while one is open can be taken back as a whole, and the game asks before it does.
- Whether an animal can be slaughtered the game works out as the mouse comes over its row, and the button asks no more than that. A press by key has to have it worked out anew: in a trade the old answer would let the player keep what they had not paid for.
- A slaughter makes everything done before it on that screen final, a thing on the discard pile too.
- The game makes the kingdom screen's panels anew after a vote and after a press of Support.
- The towns and castles of a ruler's election are links in a text. The mouse shows nothing over them, and a click opens their page.

## What was done

3.1. "Hostile" stands behind the name on a portrait: 0a818a8a.

3.2. The barter:

- Ctrl plus Space puts the row's whole group on the table, and never takes anything back: a5d1d348.
- Its first row ends with the other side's answer. "Higher pleases them" is gone: 6a20e2bd.

3.3. The party screen:

- Two rows, "Upgrade Troops" and "Recruit Prisoners", and a list behind each, with prices, horses and paths, "Recruit All", and F1 for what has changed: 4bf0a227.
- For it, the words a list leaves behind as it closes wait until the game has done with it: 8444e41b. A picture's word for horses is the game's: 14c4ddfd.

3.4. The inventory:

- U asks with the game's warning, and U again slaughters: cb7a2055.
- U says "Equipped" only where the thing was put on. On grain it had said so, and nothing had happened: 08b4b1a5.

3.5. The popup of a person opens as a party's does, and Space stands on "Visit": 6033a989. Its quests are those that the game lists there: 551e0c79.

3.6. The names:

- A title is a heading, and each name under it a row with its own details and page: 2c45c359. So are the leaders of a vote and the places of a ruler's election: dee953a4.
- The cursor stays on its row while the game makes the panel anew: 423eaae5.

The project's own:

- A declared popup that the mod could never hear about is refused at the start: 2e44e457.
- The decisions on the game's screens have a file of their own, `docs/DECISIONS-SCREENS.md`, since the page was near its limit: 8d04f61e.

Faults of the mod's own that came to light, none of them in a note or a log:

- What a popup left behind as it closed could be said of a screen that had gone in the same moment: 08c17a34.
- After Support or a vote on the kingdom screen the cursor could stand on another row than before.
- U on grain in the inventory said "Equipped Grain."

## What was decided

The owner's answers stand in `docs/DECISIONS-SCREENS.md` and `docs/DECISIONS-KEYS.md` with [165], and beside them the choices of the assistant's within them. What is left of the questions is Q113, Q116 to Q118 and Q123 in `docs/OPEN-QUESTIONS.md`. Q127 to Q129 there are new and came up while building.

## What was verified, and how

Verified on the development machine:

- The whole suite, 8331 tests, none failed. The round began with 8195. Each of its commits was built and tested by itself, and passed.
- Each change was seen failing first. Then the rules were broken on purpose, in 133 ways. No test noticed eight of them at first. Five were rules without a test, and have one now. One was a question that the code need not ask, and it is gone. One showed the small fault told above, and one a rule that was missing, the one on declared popups. A second run over those places caught all ten of its breaks.
- Two helpers built 3.4 and 3.6. Each of their commits was read by the assistant and held against the game's code before the work was joined, and the joined work was tested anew as a whole.
- The three check starts of the build from b7f1e1ee passed: the main menu, no warning, and the game closed by itself each time.
- The commits compared with each other: 28 files were changed by more than one of them, as the work grew. 5 runs of lines stand twice: three are steps that tests beside each other share, one is a list of numbers that two tests have in common, and one is a piece of a test that moved into a helper.
- The privacy scan found nothing in what is pushed.

Not verified: none of it has been heard in the game. The tests run over stand-ins for the game's screens, which are held to the game's types by name.

## What the field tests gained

- New: T37, T38, P67 to P76, X80 to X84. Changed: P57, X18, X20, X52, X67, X70, X74.
- None left the list: the owner did not play in between.

## What is left open

- What was seen on the way and not built is in `docs/BACKLOG-SCREENS.md`.
- The next bigger task waits for the owner's notes, and the troop deployment mode for their design.
