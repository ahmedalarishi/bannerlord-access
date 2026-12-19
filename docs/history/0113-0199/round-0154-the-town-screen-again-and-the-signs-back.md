# Round 154: the town screen again, and the signs back

Started 2026-12-19, finished 2026-12-19. State: finished.

## The owner's notes

From a session with round 152's build, e7ea855, in a town of the player's own. The town's buildings were raised already, which matters for note 4. Given in the assistant's words.

1. On the town management screen it is not clear how a project is boosted.
2. A project should read its description on its row, without Period.
3. Space on "Governor: None" spoke the list's hint, but the game's list never came forward. The owner asks for a way on a deeper level, so that a list the game holds back comes forward wherever that happens.
4. The owner asks whether the buildings and the screen's other texts can be activated for more. One Space said "Siege Workshop", with no way on.
5. As note 2, for the settlement's buildings.
6. A sign typed alone stayed silent at a screen reader's default level: A23 failed. The signs go back to round 150's names. Later: how Prism, the speech library the owner plans to move to, speaks a sign alone.
7. Read the log for oddities, and hold it against the field tests.

## The owner's answers

- The governor's list: the mod leaves the game's record of a click on the list's button before it opens the list, as a real click does. The other way offered was no list at all, with the row itself choosing.
- The plan of rounds 153 and 154 was approved. It also settles: the reserve's row carries the game's explanation, and adding gold says the new construction; a row's description is the game's explanation, with the effects and the cost on Period; round 154 is built by agents, beside round 153.

## What was done

Two agents built the round, each in a worktree and on a branch of its own, beside round 153. I read each branch's diff, and merged both into `main`.

The town management screen and the signs, by the first agent:

- The signs, note 6: a sign alone in a text box is said by round 150's name again, such as "backslash". Round 152's code went back, tests first, and Q80 closed. 10708d7.
- The reserve, note 1: its row carries the game's line on a boost, "Boosting a project adds +50 construction and costs 500 denars / day." Space on the gold says the reserve, then the town's construction after it. cd71de5.
- The descriptions, notes 2 and 5: a project's row and a daily default's end with the game's explanation from the details panel. Period still reads the whole panel, and the answers to Space and U leave it out. 06684a8.
- The queue, note 4: Space on a building at its top level says the game's own words for it, where the row was read again with no reason. e1c5e71.
- The governor, note 3: the game's list shuts itself unless the last mouse click landed on its button (`AutoClosePopupWidget`, read from the game's code, v1.5.7), and the mod opened it without a click. A popup's declaration now names that button, and the mod leaves the game's record of a click on it as the popup opens, as a real click does. b203ae0.
- The deeper part of note 3, for every screen: a popup that the game shuts before any key of the player's says "<name> closed.", such as "Governor closed.", and the log warns once. Such a close is no longer logged as a layer torn down. 019db60.
- The manual, the field tests and the code map: a391cbe.

The owner's log against the field tests, note 7, by the second agent:

- A battle's opening orders were cut off by "No formation selected.": F27. d5c8b8f.
- Space on a disabled talk row said a sentence's period and a comma together: A25. 7ff9ecf.
- A warehouse row that the game cannot move answers the arrows as Space does: T21. 477b076.
- An arrow that takes a row's last ones says what moved, as Space does, where a new price was read: T9. 243a72e.
- A story notice was said twice: A26. df9a536.
- Space on a skill whose focus cannot rise says the game's reason: P41. 27933ca.
- The field tests: M16, T3, P8, P40, P17 and X17 are shown whole by the log and leave; 17 items are trimmed to what is left of them; T16 is rewritten. fde0de3.

Then:

- `main` took both branches: abf3fdb and 0819811. Three documents had conflicts, which were resolved item by item.
- The decisions and the backlog were full, and each was split by purpose: `docs/DECIDED-AGAINST.md` and `docs/BACKLOG-SCREENS.md`. 141ee37.
- The decisions, the questions, the backlog and the log watch: 0b6012d.

## What was decided

- The owner's answers above, now in `docs/DECISIONS.md`: the signs, the reserve, the descriptions, and the record of a click.
- The words "<name> closed." are the assistant's, and so are two choices the second agent made while building: Q90 and Q91 ask whether they stay.

## What was verified, and how

Verified on the development machine, by the agents' reports:

- Each new test was seen failing first, and the whole suite ran before each commit.
- Each of the seven commits of each branch was built and tested by itself.
- Breaks on purpose in scratch clones: 29 by the first agent and 10 by the second, each caught.

Verified on the development machine, by my own checks:

- After each merge the whole suite passed: 6171 tests, then 6183.
- Before the push, every commit not yet pushed was built and tested by itself, the commits were compared, and the privacy scan ran.

Not verified:

- The deploy and the three check starts: not made by the round's end, so the game's folder still has round 152's build. They come next, and round 153's record says how they went.
- Nothing of the round has been heard in the game. A23, A25, A26, T9, T17 to T21, P41 and F27 await the owner.
- Three things that the second agent had read once were not read again: the prefab behind Q88, the English text of the two reasons for focus, and where the grey arrow's text of Q87 comes from.

## Measurements

- The owner's log: 13,926 lines, 10,561 of them spoken, and one warning: the sound output's eleventh slow opening, 4403 ms, of which 2825 went into loading the library and 1228 into opening the device.

## Left open

- Q84 to Q93, from the log and the queue, with a proposal each. They are put to the owner at the end of round 153.
- How Prism speaks a sign alone: the backlog.
