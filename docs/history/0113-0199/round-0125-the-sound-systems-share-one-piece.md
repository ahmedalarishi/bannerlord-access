# Round 125: the sound systems share one piece

Started and finished 2026-12-08. State: finished, on the branch `refactor/sound-supply`, which is pushed as a backup. It is a refactor, so the branch is merged into `main` only after the owner's check in the game.

## The owner's word

Given in the assistant's words, as always.

1. In round 124 the owner was asked whether the plan's step 3 should begin, and said: begin it now, on a branch of its own, after that round's other work.
2. When round 124 was pushed, the owner said to go on.
3. At the end three questions were put to the owner. Their answers are under "The owner's answers".

## What the step is

It is step 3 of `docs/PLAN-2026-12.md`, from the finding under "Repetition" in `docs/CODE-REVIEW-2026-12.md`.

- The review named four pieces that each wait for the sound output in code of their own: the path beacon, the sweep, the hearing quiz and the options screen's sound preview. Two of them, the beacon and the sweep, also each have their sounds made away from the game's thread and take a cue by its name.
- One shared piece was to replace the copies.
- Nothing a player hears may change, and no line of the log.
- The review's second point belongs to the same step: the tests of those systems share how they stand in for the sound output, step a frame and name a played cue.

## What the reading found

The four were read whole before the first line of code, with their tests. The count was not four.

- Three wait for the sound output: the beacon, the sweep and the quiz. Each asked the sound check for it and kept the answer in fields of its own. The sweep kept a third state, that the output had failed. The quiz kept only that an answer was owed.
- Two have their sounds made: the beacon and the sweep. Each handed the making away from the game's thread, once, asked whether its sounds were all there, and took a cue by the name a settings file gave, in any case. The sweep's copy was written from the beacon's in round 111.
- The quiz has a cue made as it is first played.
- The options screen's preview was no copy. It asks for the output, and when the answer comes it plays the sound that was chosen last, if the screen is still up. It keeps nothing about the output.
- The tests had the same repeats: four stand-ins for the sound output, two ways to step a frame and write down each sound's time, and three ways to name a played cue.

## What was built

- `CueSounds.NameOf`: a cue sound found by its name, in any case, in one place. It gives the mod's own spelling, or nothing for a name that is no cue sound.
- `OutputWait`, in `src/BannerlordAccess/Audio/OutputWait.cs`: one system's wait for the sound output. It asks once at a time, knows how its last asking ended, and tells the asker after it knows.
- `CueSupply`, in `src/BannerlordAccess/Audio/CueSupply.cs`: one system's own cues, their making away from the game's thread, and whether they are there. A making that fails is written to the log in the system's own words.
- The beacon and the sweep each have a wait and a supply. The quiz has a wait. Each moved in a commit of its own.
- In the tests: one stand-in for the sound output, `FakeSoundOutput`, and one helper that steps a frame and names a played cue, `PlayedSounds`, with 16 tests of its own. The beacon's old naming knew three of the six cues. The shared one knows all six, and throws where two cues share a length.

Where the parts are is in `docs/CODE-MAP.md` and `docs/SOUND-ENGINE.md`.

## What was decided, and why

- **Two parts, and not one class.** Three systems wait, and two have sounds made. One class would have handed the quiz a supply it has no use for.
- **The systems' constructors are as they were**, and so is the place that builds them. Each system makes its own wait and supply from what it was given before. The wiring is the plan's step 7.
- **The options screen's preview stays as it is.** It has no state to share. It was the choice easiest to undo, so it was put to the owner at the end. The owner asked for the cleaner of the two ways, and the weighing has a section of its own below.
- **An asking that throws has ended.** This is the one rule that is new. The asker is told that there is no output, as when the output does not open, and the exception goes on to the caller. A second answer to one asking is dropped.
- What that rule changes. Before, such an asking left its system waiting for good: the beacon stayed on and silent and asked no more, every later sweep waited its four seconds before it answered in words, and the quiz said that the sound output was still opening for the rest of the session.
- Now the beacon switches off, the sweep answers in words on the next frame and the next key asks again, and the quiz's key asks again. In the game it can happen only where the sound check cannot start its opening.
- **Every asking goes to the output**, also one that comes after a yes: whether the output is open is the output's to say. A system that sounds on every frame reads the wait's answer and does not ask again.
- **The beacon leaves "once at a time" to the wait.** Its guard asked the wait whether an answer was owed, and then asked. The wait does that itself.
- **A quiz without keys that did not come up forgets its mark.** A check start opens the hearing quiz without keys: it plays two sounds and closes by itself. The quiz kept that mark when its output did not open. The next quiz, opened by the player's own key, would then have played by itself and closed. Only a check start sets the mark, so no player has met this. It is the wait's rule again: an asking has one end, and nothing is left half done after it.
- **The check start refuses the quiz and the options screen in one start.** The mod opens neither over the other, so the options check could not pass beside the quiz, and the script reported a failed check for a build with nothing wrong. It now says so before the game starts. `docs/BUILDING.md` has it.

## The owner's answers

Asked with the question dialog at the round's end, one proposal first each.

1. The preview: the owner asked for the cleaner of the two ways, weighed. The weighing is in the next section. The preview stays as it is.
2. The two old logs in the game's folder are deleted after the owner's next session, once its log has been read from the new place. The sound library's own log stays there.
3. The branch is pushed as a backup, and so is every later refactor branch once it has passed the three checks. `main` is not touched until the owner's check. `CLAUDE.md`, `docs/DECISIONS.md` and `docs/BUILDING.md` say so.

## The two ways for the preview, weighed

The other way was built once in a scratch clone: the options screen asked for the sound output through a wait of its own. The whole suite was run on it.

- It changed one file: 8 lines in, 6 out. One statement went, the screen's own guard against playing twice, because the wait passes on one asking at a time. All 3453 tests passed, as they do without it.
- It made the screen engine name a sound class. No file under `src/BannerlordAccess/Narration` does that today. The sound code names the screen engine, for the hearing quiz, so the two would have named each other.
- The wait holds what a system keeps of the answer: asked, there, failed. The preview keeps none of that.
- Nothing a player hears differs between the two. While the output opens, the preview asks once for each choice. The sound check is built to tell several askers, and only the first of them plays.
- So the preview stays as it is. `docs/DECISIONS.md` has it, under what was tried and decided against.
- The reading found one narrow case, as old as the screen and the same either way: a sound chosen while the output is still opening plays into a screen that was closed and opened again meanwhile. A test in the scratch clone showed it. It is in `docs/BACKLOG.md`, and not mended here: a refactor changes nothing a player hears.

## What was verified, and how

All of it on the development machine. Nothing here is verified in the game by the owner.

- The whole suite: 3453 tests pass. It was 3379 before the round.
- Red first. The 39 tests of the three new parts were run against empty stand-ins: 33 failed. With the code, all 39 passed.
- The moves changed nothing that a test saw. The beacon's tests and the sweep's, each with the auditions that play it, 133 tests each time, passed unchanged through the move.
- Then the promise itself. The tests of the three systems were made to hold the log's lines word for word, and six tests filled gaps. They were run in a scratch clone against the beacon, the sweep and the quiz as they were before the round: 216 of 219 passed, and the three that failed were the tests of an asking that throws.
- The same again at the round's end, with every test the round added and the whole suite: 3448 of 3453 passed against the three systems as they were. The five that failed are the three tests of an asking that throws and the two of the quiz's mark. So the tests see no other difference between the old systems and the new.
- The quiz's mark: two tests, both seen failing first. The quiz closed by itself.
- Broken on purpose in a scratch clone, in three runs. The first: 101 breaks, 89 caught. Of the 12 that passed, 11 showed a rule of the beacon, the sweep or the quiz that no test held. Each has a test now. The twelfth is under "Left open". The second, with four more breaks and without the twelfth: 104 breaks, 104 caught. The third, after the last change to the tests: 104 of 104 again.
- Each commit before this record was built and tested by itself: all pass.
- The comparison of the commits found three runs of lines written twice in the new tests. Each is one named helper now, and no assertion changed.
- The privacy scan: nothing open.
- Five check starts of the build before the last. The first asked for the sound check, the quiz and the options screen at once: the two ticks and the quiz played, and the options screen was refused, as said above. The other four passed: the options screen alone, the options screen with the sound check, and the sound check twice. Every time the main menu was reached, the game closed by itself, and the log held no warning or error.
- One check start of the last build, without the sound check: the main menu was reached, the game closed by itself, and the log's 34 lines held no warning or error. Its last line counted no line over 1 ms on the game's thread.

## What was not verified

- Anything in the game with the owner's ears: that the quiz, the sound check, the beacon and a sweep sound and read as before.
- The rule for an asking that throws. It cannot be provoked in the game, and only its tests hold it.
- A beacon, a sweep or a scene of any kind at a check start: a check start ends at the main menu.

## Measured on the way

Since round 124 the log's line for the sound output's opening names each step. Loading the library file was the longest step there. This round's starts show when it is long.

- At four starts that were each the first after a deploy, loading the library file took 1145, 1265, 516 and 462 ms. The first two are round 124's.
- At two later starts, each with no deploy since the start before it, it took 48 and 8 ms.
- The library file is the same in every deploy, and `tools/deploy.ps1` writes it anew each time. So the slow load follows the writing of the file, and not a change in it.
- No cause is named. What happens between a file newly written and its first load was not measured.
- The owner's openings of several seconds are from logs older than that line. Whether they were such first loads is not known.
- So the last check start left the sound output closed, on purpose. The library's first load after this deploy falls into the owner's next session, and its log names the steps.

`docs/BACKLOG.md` has the two things that follow from it.

## Left open

- The twelfth break. Where the quiz is opened without keys, one condition can be shortened and no test can see it, because the mark is read only as the quiz opens. The line was left as it was before the round, and the break was taken out of the list. It is said here so that nobody takes the list for complete.
- The message of the commit that added the wait says that four pieces each kept flags of their own about the asking, the options screen's preview among them. The preview keeps none. That message was written before the reading was done. The comments in the code were corrected in a later commit. A commit's message is not rewritten.
- The quiz and the preview have a cue made as it is first played, on the game's thread: `docs/BACKLOG.md`.
- Whether the log needs a thread of its own, and which step held the owner's slow openings: both wait for the owner's next log, as after round 124.
- The build in the game's folder names the last commit that changed code. The commits after it change documents only.

## What awaits the owner

The branch's build is in the game's folder. Its check decides the merge.

1. At the main menu: the hearing quiz on Ctrl plus Shift plus F11, a few directions, then Escape.
2. In one town: F11 twice for the sound check. A target tracked with Equals, and the beacon on Ctrl plus M. A sweep on Slash.
3. All of it should sound and read as it did. The options screen's sound preview was not touched.

On the owner's word the branch is merged into `main` without a merge commit, and pushed.

## The commits

`git log --grep="^Round 125:"` lists them, newest first. In short, oldest first:

- The record opened.
- The lookup, the wait and the supply, each with its tests and still unused.
- The beacon's move, the sweep's and the quiz's.
- The tests' shared stand-in and their shared helper, and the tests of an asking that throws.
- The log's lines held word for word, and the tests that the breaks asked for.
- The quiz's mark, and the check start's refusal.
- The documents, and two corrections, of comments and of repeats.
- At the end: the measurement's wording, the preview's decision, the rule for a refactor's branch, the status, and this record.
