# Round 167: a list for trainers, and what the field tests showed

Started and finished 2026-12-24. State: finished.

## The owner's notes

From the game, on the build of round 165:

1. The party screen begins the other side with "Dismiss": heard.
2. Coming to a town says "Arriving.": heard.
3. The popup of a person beside a menu works, and a talk began from it.
4. Period on an enemy's party on the map works.

On the field tests, under their own numbers:

1. A3 is not worth a test.
2. A8 works.
3. A9 works.
4. A17 is too broad to be understood. It has to be explained.
5. A18 works.
6. A19: nothing of the game's console ever held the keys.
7. A20: the pace of a held arrow is right.
8. A21 is fine.
9. A23 works. Its second half was not understood.
10. A24 works.
11. A27: is it needed? The same was tried with G and with Ctrl plus O.
12. A10: yes, the line opens the folder.
13. T5: the first half is clear, the second is not.
14. T22 works, they think.
15. T23 works.
16. T17 works, they think.
17. T19 works, they think.
18. T21 works.
19. T30 works, and is not too long. For later: an option that says such details by itself, without Period.
20. T31 works.
21. T33 works.
22. T37 works.
23. T38 works.
24. W4 works, they think.
25. A7 works, and is not in this log.
26. S25: no more of finding a trainer under Friendly or Hostile. Lists of their own are to come among the brackets' lists, and trainers are the first.
27. Left empty.
28. X6 works, they think.

The log was to be read for the rest.

While it was built they asked where the plans stand. The keys: all six stages are built, and the troop deployment mode waits for their design. The sounds: it stopped behind the pulses.

They also asked whether GitHub cleans up the commits that a forced push replaced. It can still hand them out weeks later. The plan stands, in `docs/BUILDING.md`: the project goes public as a new repository.

## What they decided in the dialog

- Only trainers get a list of their own for now. Everybody else stays where they are, and they name the next list when they miss one.
- Slaughtering is switched off: round 166 has it.
- Everything that waited is built now, with helpers where they are of use.

## What the log shows

The session ran on the build made from b7f1e1ee, with no warning and no error, and ended by itself. Nothing in it is on the list of faults in `docs/LOG-WATCH.md`.

25 items leave the field tests:

- By their word and this log: A8, A9, A18, A21, A24, M47, T17, T19, T21, T22, T23, T30, T31, T33, T37, W4. A daily default, for T17, stands in round 156's log, and a dungeon's menu without a word of Tab, for T22, in round 158's.
- By their word: A3, which is not worth it, A7, A10, A19, A20, A23. A27 too: what it asked was tried with other keys, and A28 and A31 hold what is left.
- By this log alone, since they did not name them: W7 and X80.

Heard in part, and the item now names what is left: M24, M51, M53, P44, P52, P73, T9, T10, W6, W8.

Two items stay on the list:

- T38: the log has nobody at war with the player beside a menu. "Hostile" stood behind parties and places on the map, which is older. The item stays.
- X6: no log that is kept has its words, which take a Trade perk. It stays until the words are confirmed.

A17 is three keys now: no log since round 146 shows Slash or Shift plus Slash in a scene, and a log does not name the numpad's strikes.

Three things looked odd in the log and are right:

- On the smithy's Smelt tab the choice is gone after a change of tabs. The mod drops it on purpose: with two qualities of one weapon the game would choose the other one, and the next press would destroy that.
- "Loading." as the game's options close over the map: the game does show its loading window there.
- Period said little of a Sumpter Horse. The card has few numbers for an animal, and its small pictures were not said. They are now.

## What was done

- The trainers have a list of their own among the brackets' lists, behind the quest markers and before the places: b0d74566. Another character is one line, another list one name.
- For it, what somebody is to the player is kept apart from the list they stand in. A sound goes by the first, so a sweep plays a trainer who fights as an enemy: e04c32d2.
- The small pictures of an item's card are said by Period, behind the numbers: 93be8485. The words come from a card that the game fills for the mod alone. The one on the screen is left as it is, since the next transfer goes by it.
- The field tests say what to do in plainer steps where the owner had asked, and whom "Log:" is for: 16c2e28d.

## What was verified, and how

Verified on the development machine:

- The whole suite, 8475 tests, none failed. Round 165 ended with 8331. Each commit was built and tested by itself, and passed.
- Each change was seen failing first. Then the rules were broken on purpose in scratch copies: 12 for the trainers' list and 17 for the pictures on a card. Every one was noticed.
- Two helpers built the clan screen's names and the card's pictures. Each of their commits was read by the assistant and held against the game's code before the work was joined, and the joined work was tested anew as a whole.
- The three check starts of the build from 363232d4 passed: the main menu, no warning, and the game closed by itself each time.
- The commits compared with each other: 7 files were changed by more than one of them, as the work grew, and no run of lines stands twice.
- The privacy scan found nothing in what is pushed.

Not verified: none of it has been heard in the game. The tests run over stand-ins for the game's screens, which are held to the game's types by name.

## What is left open

- For later, the owner's idea: what Period reads, said by itself. It is in `docs/BACKLOG.md`.
- Q130 to Q132 are new: what the character wears beside an item, a weapon's other uses, and which of the game's two tooltips Period reads. They are put to the owner as the round ends.
