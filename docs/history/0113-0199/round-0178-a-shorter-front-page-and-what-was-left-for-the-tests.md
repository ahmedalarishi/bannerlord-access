# Round 178: a shorter front page, and what was left for the tests

Started 2027-01-01, finished 2027-01-01. State: finished.

## The owner's notes

1. The front page is to be tidied up the way the guide was. Its credits begin with the mods for Civilization V, Civilization VI and Pathfinder, and Terraria's stands at the very end.
2. After that, what is left for the tests: how many there are, how long they take, and the pieces that the helpers of round 171 had worked out and nobody had tried. A helper of its own for each. It was taken as the word to begin with all that the status had waiting for one: these pieces, the sound output that fails, and what section 7 of round 169's review still named.
3. Where something is built, look whether the checks on GitHub are needed for it.

## What was done

The front page:

- It has 950 words where it had 1,670. What the guide and the build guide say already is a link now. The credits stand in the owner's order, and a test holds the order.
- The mod for Civilization VI is new there. The line says what that mod is, and no more: the project's documents name no idea that came from it.

The sound output, as ruled in round 175 (Q138):

- Where it does not open, the path beacon and pulses are off for that session alone. The settings file is not touched, so they are on again at the next start. Switched off and on again on the options screen, each asks for the output once more.
- What follows from it: where the output never opens, the reason is said once in every session, until the player switches the cues off.

The time of the tests:

- The privacy scan examines each different line once. In the history nearly every line stood in the version before. A rule's own pattern is dear, so each rule names a word or a sign that its findings hold, and only a line with one of them is asked about. What it finds is the same.
- The scan of a push reads only what the push sends: it asks git for those objects by their names. Before, git gave every object there is, and the scan passed over the others.
- The sound library's cost is timed only until the answer is sure. The tests that play the cue sounds share one bank of them, and a test that runs after all others looks whether somebody changed it: at every recipe and at each cue as it is made, not at each of its far and darker versions.
- The game's libraries are opened once and handed from test to test. The names that the mod reads by reflection are looked up in the tables of the game's files. The sweeps over every key share the table of the keys.
- Most guards over the repository share one reader: it reads a file once in a run, and works out its code once.
- The longest class that plays cue sounds began wherever the lot put it, and ran on at the end. The classes of its folder begin right behind the tools now.

The number of the tests:

- Every theory was read row by row, and every test was held against the others. 68 cases of 9,317 held nothing of their own and are gone. Two more went once a sweep over every key asked what they had asked of one or two. Each rule that they held was broken first, and the test that stays caught it. One more had gone and is back: it held a rule that no break had asked for and no other test held. The critical reader saw it.
- 15 members of the stand-ins that nobody reads are gone, and two members of the code that only tests called, with one test.
- One gap was found on the way and closed: the sizes of the smithy's four kinds of piece.
- 9,317 cases before the round and 9,334 after it: what is new holds the mends and the guards.

The check scripts and the guards, after section 7 of `docs/CODE-REVIEW-ROUND-169.md`:

- All that the section named is mended. Its points say how.
- A break on purpose is believed only where the same tests pass with nothing broken, in that clone.
- A link to a heading has to find that heading. Before, only the file was looked for.
- A name of the game's that an adapter or a hook writes as text is held to the type that has it. Before, an update could take one away and every test passed. All 113 are in v1.5.7. So are the four parameters that a patch takes by their names: the names of three of them were changed on purpose, and every test had passed.
- A method of a stand-in is held to how many things the game's takes, and a method that a screen declares to how many the mod hands it. Before, the names alone were compared.
- Comments of the source and of the tests that told what was overtaken since say what is so.

The round's commits: `git log --grep="^Round 178:"`.

## What was decided

- No test is skipped, as ruled in round 113. The one place where something is asked no more is the last line of this list.
- By the session: shared checks on GitHub are not built. At today's speed they gain a whole minute only from eight commits on in one push. `docs/PLAN-ROUND-170.md` has the numbers, and when to look again.
- By the session, and said plainly here because the critical reader asked for that: two cases of the test of the sound library's cost are gone, those with 128 and 256 voices. They were made for the choice of how many sounds may play at once. The mod's device opens with 64 voices, and the director gives out eight. The cases that stay are those of 16 and 64, and the one with 16 comes nearest to the bound. So what the mod plays is held as before.

## The critical reading

- One critical reader, on Fable 5.2 at its highest effort, read the front page: twelve findings, eleven taken. The twelfth asked for a button that GitHub's own help page does not name.
- Another, of the same kind, read the round's first 63 commits whole, and tried the scripts in small repositories of its own. It says that they can go as they are. Its 21 findings are mended, or answered in a document or here. Three more commits mend the last of them. The session broke what those three hold on purpose, and the reader has not seen them.
- On the privacy scan, which was changed the most, it said that the new one can go as it is. It looked for a text that the old one finds and the new one does not, and found none.
- Three things that it saw are left, because nothing does them today: a name with an at sign in front of it, a name of the game's that is put together while the mod runs, and a hidden static member.

## What was verified, and how

- All of it on the development machine. The one thing that a player would notice is what follows a sound output that does not open. It was not seen in the game: it waits for a start at which that happens, as A45 of the field tests.
- The mod as it is now was not put into the game and not started there: the game's folder could not be reached at the round's end. In the mod's own code the round changed what follows a sound output that does not open, took out members that only tests asked for, and mended comments.
- Every new rule was seen failing first, or broken on purpose in a scratch clone. What a test held that went or was rewritten was broken too, but for the one that is back, and that one since. More than 350 breaks in all, and each is caught by a test that stays.
- The scan as it is and the scan as it was were run over the whole history, over three pushes, and over 60,000 made-up texts. They found the same each time, before anything was accepted or left out.
- At the round's end both went over this repository once more, on all its branches. The two reports differ in one line: of several commits of one day, the new one names the one in which the repository's public name came first, and the old one named a later one.
- Each credited project's page was opened once, and each link leads to the right project.
- Each of the 71 commits was built and tested by itself, and all passed. Before each push the comparison of the commits was read, and the privacy scan found nothing open.

## Measurements

- The last whole run of the tests: 9,334 passed in 25 seconds.
- Whole runs before the round and after it, in turn and with nothing else running: 59.2 seconds on the clock before (three runs, 56.6 to 62.4) and 43.3 after (four runs, 42.4 to 44.6). By the run's own count 49 to 54 seconds before and 34 to 36 after. Work of the processor: 326 seconds before and 246 after.
- A whole scan of the history, over 8,460 file versions and 1,670 commits: 213 seconds of the processor before, and 14 after.
- On the clock, with nothing else running, over 8,713 file versions and 1,731 commits on all branches: 206 seconds before, and 13 after.
- The scan of a push of 39 commits: 5.1 seconds of the processor before, and 1.8 after.
- The test that scans the repository: 12.7 to 13.7 seconds of the processor before, and 3.4 to 3.6 after.
- The tests of the sound library's cost: 12 to 14 seconds of the processor before, and 6 after. All tests of sound: 66 to 68 before, and 44 to 46 after.
- The sweeps over every key: 6,536 tables of keys made before, and 2,501 after.
- The guards' reading of the repository: 50 to 52 seconds of the processor before, and 35 to 41 after.
- By the clock one and the same state takes another time on another day. So only runs made in turn are compared here.
- With the sounds begun earlier: 42.1 seconds on the clock in the mean of seven runs (40.9 to 43.7), against the 43.3.
- More classes at once than processors: one and a half times as many took 41.5 seconds against 42.3, three runs each, which two runs of one state differ by too. Twice as many took 44.2. So the number stays as it is.
- The two classes that share one small repository, apart: 40.7 seconds against 41.0, four runs each. Not taken: that is no gain.

## What was seen and left

- The message of 66f10ffa counts four links that lead to a heading. They are five.
- Which pieces of the code each test passes was read for `Services` and `Input` and a part of `Narration`. For `Hooks`, `Abstractions`, the root and the setup program only the other searches speak.
- Thought through and left: one clone for the checks of all commits, each built on top of the last. A file that an earlier commit left in the output could hide that a later one lacks it.
- Left as well: the darker versions of the gliding cues are measured at fifteen distances. Three would save 4.2 seconds of the processor in each run, and let a fault at one distance pass.
- Two inputs of a scripted stretch in the sound tests are set by nobody today, the listener's way and which kinds pulse. They stay for the next sound file.
- A quest marker on a workshop has the log tell an error, though the place is read right, and one on a point to use in a hideout's stealth area would be missing from the list of places. Read from the game's libraries, v1.5.7, and not seen in the game. It stands in `docs/BACKLOG.md`.

## Where lasting facts stand

- The check scripts and what each refuses: `docs/BUILDING.md`.
- How the scan reads a history, and how long it takes: `docs/BUILDING-PRIVACY.md`.
- What was weighed about GitHub: `docs/PLAN-ROUND-170.md`.
