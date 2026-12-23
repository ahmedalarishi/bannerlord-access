# Round 164: other keyboards, and what menus, trades and pages kept to themselves

Started 2026-12-23, finished 2026-12-24. State: finished.

## The owner's notes

One note, while round 163 was being built.

1. Independent work goes to helpers, where there is any.
2. What is left of the input plan is looked up and told.

## What the backlog gave

No log opens this round. It takes items of the backlog that need no word of the owner's, sorted so that four helpers did not meet in the same files. A fifth read round 163 with fresh eyes, and its findings are in that round's record.

Of the input plan stage six was left, other keyboards, and it is built here. The troop deployment mode is left, for which Q113 to Q115 are asked first; and Alt in a chosen key, which round 153 put back.

## What the game's code shows

Read from the game's code and files, v1.5.7. Lasting facts about keys stand in `docs/KEYS.md`.

- The game reads a key by its place on the keyboard, on every layout. Its own names for the keys are those of a US keyboard for many signs.
- A tooltip of the game's fills itself and need not come onto the screen: the mod asks for it by the thing it is about, a person, a place, a party or a troop.
- A click on a portrait leads to a page only where the game gives the portrait a pointer for it. Its method can be called all the same, and opens nothing.
- In the encyclopedia's list of a troop's facts the text is a picture's file, and the hint beside it is the words.

## What was done

Other keyboards:

- A key is said as the player's keyboard has it, a letter by its capital and a sign by its word: 82364503. Hints follow, a50d9c29 and 11e5e608. On a US keyboard every word is what it was.
- On the Controls tab an answer says a key of the game's as its row does, and a sign beside the game's word by its name, so that "Numpad minus" is heard: dd4921ad, eb449f6f.
- The log tells which keys have another word, and the manual's list of keys says whose names it has: 39aa88e7, 4852bfcb.

Menus, panels, the kingdom screen and town management:

- Period reads what the mouse shows: over a menu's option, 42215ed8; over a portrait, a5e003d3; over shops and villages, 7c08f21e; over the people and places of the kingdom screen and of an election's panel, ab0a09d8.
- What was a picture alone is said: a quest beside an option, a prisoner's bars, a blood feud. The same commits.
- A row that has nothing for a key says so, on every screen: ae1dc900 for Period, 348d980d for the page, ddde6fe7 for the second action.
- Space on a person says why the game does not let you visit them: 4c7a23d1.

The trade, the barter, the party screen and recruiting:

- A barter says whether the other side would accept, in its first row and as it changes: 6f75e905, 72aa1c76, ffaaa73a. "Auto Offer" is a row that names what the game added: b1b49d3f.
- Enter on a grey button of the game's says so where the game has no reason: b308732b.
- Where nothing is bought or sold a row says the item's value: ddfa0159.
- The party screen: F1 says what the changes do and how many of each kind there are, Period on a hero begins with the hit points, the other side's prisoners no longer speak of recruiting, and after a talk the cursor is back on the hero: 042f523f, def5664f, 558a026d, 7e216252.
- Period on a list's first row there also tells what its limit is made of, and in the inventory, on "Equipping", the skills of whoever it is: ffead8ee.
- Recruiting: Period on a volunteer and on the speed, and how much relation is missing: 76914ca0, e44e5bee. In Manage Troops Ctrl plus Space takes the whole stack: be65e1f2.

The encyclopedia, the character sheet and character creation:

- The encyclopedia says a clan's blood feuds, a troop's tier and kind, a person's rank and a pregnancy: d6579e9c, d5b5fe01, b2526fbf.
- On the character sheet Left and Right go on from hero to hero, a perk for a companion is answered by the perk alone, and no space is spoken before a comma: 6eab22c6, a4ce3976, 5be2d5b1.
- In character creation Enter says what a stage asks for, a culture says what it is good and bad at, and F1 names the traits of the answers: fc3ec0e5, 0ff2ac2e, 2f8cd704.

The project's own:

- The check of each commit runs two side by side, each in a clone of its own: 2a947011. Its test had tried it on a repository less bare than it said, and does as it says now: bbb80b06.
- A test holds every catch to writing what failed: 49076053, and in the line itself, 8ca3b909. None of the mod's 171 kept silent.
- The field tests have two more files: 592e9203.
- Two helpers had built the same read of a tooltip. It is one now: 578eb1ed.
- What Windows' answers about a keyboard mean is a class of its own, so that keyboards which no computer here has can be tested: 9b9e66d5. A hint gets its keys' names in one place: a3a28dd3.

Faults of the mod's own that came to light by reading, none of them in a note or a log:

- A troop's page in the encyclopedia said the name of a picture's file where the tier and the kind stand.
- On the character sheet the first press of Right took the cursor off the hero's row, and the second one did nothing.
- In the army's panel Ctrl plus Period on a party without a leader of its own closed the panel and opened nothing.
- In Manage Troops the hint promised the whole stack with Ctrl, and Space did not do it.
- The list of governors opened with an English word in every language.

## What was decided

Nothing here was asked first: each piece makes the mod say what the screen shows, or say that there is nothing. The choices of words and order stand in `docs/DECISIONS.md` and `docs/DECISIONS-KEYS.md` with [164], each as the assistant's and easily undone. What would go beyond the screen, take something away or add a step was not built. It is asked: Q116 to Q126 of `docs/OPEN-QUESTIONS.md`.

## What was verified, and how

Verified on the development machine:

- The whole suite, 8195 tests, none failed. The round began with 7891. Each of its commits was built and tested by itself, and passed.
- Each change was seen failing first. Then the rules were broken on purpose, in 264 ways. No test noticed twelve of them at first. Ten of those are caught now, by tests that are new or were mended. The other two broke one of two lines that did the same, and the second line is gone.
- Each of the helpers' commits was read by the assistant before the work was joined, and the joined work was tested anew as a whole.
- The other keyboards: the rule against the tables of seventeen layouts, read out of Windows. The part that asks Windows was run, and what the answers mean is held to keys of a German, a Russian and a Lithuanian keyboard.
- The three check starts of the build from 8ca3b909 passed: the main menu, no warning, and the game closed by itself each time.
- The commits compared with each other: 74 files were changed by more than one of them, as the work grew. 7 runs of lines stand twice: five where a piece of code moved into a file of its own, one where a commit wrote the lines of an earlier one anew, and one is the opening that two tests happen to share.
- The privacy scan found nothing in what is pushed.

Not verified: none of it has been heard in the game. The tests run over stand-ins for the game's screens, which are held to the game's types by name.

## What the field tests gained

- New: A40 to A43, F29, M52 to M54, P52 to P66, T30 to T36, X66 to X79. Changed: P49 and X5.
- None left the list: the owner did not play in between.

## What is left open

- What was seen on the way and not built is in the backlog, most of it in `docs/BACKLOG-SCREENS.md`.
