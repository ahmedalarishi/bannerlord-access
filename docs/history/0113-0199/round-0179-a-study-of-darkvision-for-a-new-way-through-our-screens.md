# Round 179: a study of Darkvision, for a new way through our screens

Started 2027-01-01, finished 2027-01-02. State: finished.

## The owner's notes

1. A question: is nothing left of the work on the tests?
2. The quest markers that the backlog names are to be mended.
3. Darkvision, the mod for Pathfinder: Wrath of the Righteous, is to be studied deeply. The owner wants to overhaul how the mod's screens are walked through, with some of its ideas, and wants to hear of anything else there that is interesting.
4. Would a player who owns the War Sails expansion be asked inside the game whether they want it or the plain game?
5. While the study ran: the findings are to be told before there is a plan.
6. On the findings: very deep changes are welcome, and Darkvision's engine may be taken and adapted. Its way through the screens is the better one for a player. The licenses are included.
7. Darkvision's way to explore a map may be the model for the troop deployment mode after all: the movement keys go over the field, and one key sends the troops to the point reached. Its sounds and its other keys belong to it. This comes once everything here is done.
8. Answers by the question dialog: Enter does what it does in Darkvision, and letters find a row as they do there. A question of the game begins on its text. As a screen opens it tells no keys, as in Darkvision, and F1 does not read them. The open field tests hold nothing up. War Sails gets a box in the setup program, off at first. The names of alleys and workshops in a scene, and a word that the troops can be called, are left for later.
9. On the first plan: it held on to our own keys and habits too tightly. The way through the screens is to become Darkvision's in full, and what the mod did before does not matter. How Darkvision keeps the keys from its game is to be looked at too.
10. The plan was then written anew, and approved.
11. A question: does Tanglebeep, where the engine's core comes from, really name no license?

## What was done

The study:

- Five readers, a part each: the engine and its keys, the screens, the world around the player, what players wrote and how it was answered, and our own screens beside them. Darkvision's text lay in a scratch folder, and nothing of it was run. The owner heard 20 findings before there was a plan.
- Its engine was tried in a scratch copy of the mod. It builds there as it is, and the mod's list cursor runs on top of it. 9,399 of 9,406 tests passed then. Five of the seven others are rules for how the code is written, two watch memory, and none is about a spoken line.
- How it keeps the keys: its game has a switch that silences all of the game's own keys, and the mod holds it from the start on. Our filter stands in the same place in Bannerlord since round 148, and held back single keys alone.
- The plan is `docs/PLAN-ROUND-179.md`, in five builds, and `docs/SCREEN-ENGINE.md` is for whoever builds it. The ideas that the plan does not take up stand in the backlog, each by itself.

The licenses:

- Darkvision, Grimdark, Factorio Access and the Oxygen Not Included mod name theirs. Tanglebeep names none: not in its repository's field, in none of its own text files, in none of its commits. Nothing has to rest on it. It is by Grimdark's maker, and its own files say that they come from Factorio Access. Grimdark holds the same logic under the zlib license: the three files in question were read beside it, and of their 67 methods and constructors 62 are the same inside. What is not there we write ourselves.

The quest markers:

- The backlog was half wrong. The game gives a quest's mark to people alone, and those were read already. The true gap was a thing to use that belongs to no machine: the campfire in a hideout where the troops are called. Both lists of a scene have it now (X85).

War Sails:

- The game never asks. The choice is a tick in its launcher, and a campaign loads only with the choice it was started with (read from the game's code, v1.5.7). The mod's own start left the expansion out without saying so.
- The setup program has a box for it now, shown only where the expansion is installed, and off at first. It was never tried with the expansion itself.

Faults of our own that the study turned up:

- The event log and three panels beside a menu kept the cursor at its number, not on its row. A message or a party that came in moved it onto another one (M55).
- F1 on an offer of marriage was answered twice, and the map's date cut off the offer's numbers (M39).
- The mod's table of the game's keys said that P rests on every panel while Ctrl is down. It rests on the party screen alone (read from the game's code, v1.5.7).

The model for placing the troops:

- It is the way Darkvision explores a map, by the owner's word. `docs/DEPLOYMENT.md` has how that works there and what fits here. It comes after the plan.

The round's commits: `git log --grep="^Round 179:"`.

## What was decided

- By the owner: the screens get Darkvision's way in full, with its engine, which is taken and adapted with the license notices. Where Darkvision has a screen or a key like ours, its behavior is taken as it is, and every earlier ruling on keys, order and wording of the screens gives way there. Each holds until the build that changes it.
- By the owner: no keys are told as a screen opens, the open field tests hold the plan up nowhere, and after each build they play before it goes into `main`.
- By the session: the builds go on the branch `refactor/screens`, which begins at `refactor/key-table`, so that branch's open check (A44) comes with the first build.

## The critical reading

- One critical reader, on Fable 5.2 at its highest effort, read the first plan twice. The first reading had 15 points, the second ten. The largest: the keys were to change before the parts, so that the owner would have learned twice; the way back for a key that cannot be kept from the game was a second set of keys; a menu had no key left for its own text; and nobody could have heard that a search was over.
- The third reading was of the notes for build 1, after the plan was approved. It had twelve points, and each was held against the code and taken in. The largest: a conversation could not have gone on in build 1, since the game no longer hears Enter; nothing said which of the mod's declarations count as a screen in front, so a hint could have stopped a player in a scene; a claim by the names of the mod's keys would have left 18 keys of the keyboard to the game; and the second way of holding the keyboard can do less than the notes said.
- The notes now say of each member of a screen's declaration what becomes of it. The reader looked at them once more: all twelve points were answered, and six smaller ones came up and went in.

## What was verified, and how

- The build of the branch `refactor/key-table` with this round's first mends was put into the game's folder. Its check start passed without a warning: verified on the development machine. What came after it is not in that build: the War Sails box, which is the setup program and one line of the settings file, and the mend of Ctrl plus P.
- Each new rule was seen failing first, and was broken on purpose once in a scratch clone. Every break was caught.
- Each commit was built and tested by itself. The privacy scan had nothing open at each push.
- The last whole run of the tests: 9364 passed in 22 seconds.

## What is open

- Nothing of the plan is built. A session of its own begins with build 1.
- To be heard in the game: X85, M55, M39. And A44, with build 1 or before.
- The box for War Sails needs a computer with that expansion.
