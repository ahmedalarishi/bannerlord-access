# Round 115: tooling

Started and finished 2026-12-04. State: finished.

Step 2 of the plan, `docs/PLAN-2026-12.md`: tooling, with no game needed. Its eight points were one round, pushed at each checkpoint, each point measured before it was changed. What the mod says and does for the player did not change.

## The owner's notes

Given in the assistant's words, as always.

1. Go on with the next steps: step 2 of the plan.
2. Asked what the setup program should do when a release file comes without a checksum, the owner pointed to another accessibility mod's installer as the model: commits go to its main branch, and its installer takes only published releases. That installer checks each download against GitHub's checksum, refuses a mismatch, and installs a file that has none with a warning in its log.
3. The owner asked for a neutral evaluation of a beta choice in the setup program: the newest build from the main branch, without a release. Evaluated: worth doing once the repository is public and there are testers. The owner put it in the backlog.
4. The owner asked how a file could come without a checksum, and why GitHub would not send one. Answered: GitHub computes one for every file uploaded now; only files from before it began have none, and this project has published none yet. The case is left to the assistant, who chose what that other installer does: install, and say the file could not be checked.
5. An antivirus can hold the scanner's program for two or three seconds and then let it go. A program built anew is checked the first time it runs; the build guide says so now.

## What was decided, and why

- The scan before a push reads what the push would send, not the whole repository: the commits that no remote has yet. That takes seconds where the whole scan takes most of a minute, so a push can wait for it. The whole scan stays the check a person runs.
- The cure for the slow developer checks was a fast test suite, not a change to the runners: timed part by part, the tests were most of both.
- The rulings stand in `docs/DECISIONS.md` under this round's number.

## What was done

By the plan's points:

1. The privacy scan passes over a line too short for any rule, cuts lines with a plain loop, and names a line only when a rule gives up on it (a59059a).
2. The privacy scan runs by itself before every push, through `tools/hooks/pre-push` (39313f7).
3. The audition scenes render side by side in the background (2ac6949).
4. The two runners print how long each part took (46a9fa6).
5. Every member name the mod reads by reflection is checked against the game's reference assemblies (be79e7f).
6. The texts that read like a sentence in game-facing code are counted, and the count may only go down (1e3a8f6).
7. Small repairs: the log names its build (2166580); a settings file that cannot be read is no longer taken for the defaults (454f5b1); the setup program checks each download against GitHub's checksum (a80d792); a missing member is warned about once (5266f4d); a slow key press is one line in the log (b06c08e).
8. The developer scripts are under tests (cc7b655).

Beside them: every tool script takes named parameters only, from the backlog (a45b811); the beta choice weighed and put in the backlog (7e55675); the record opened first (6b4fb11).

## What was measured

All on the development machine.

- The privacy scan, old and new program over the same tree, back to back: the working folder and the whole history, 82.4 s, now 43.1 s; the working folder alone, 19.2 s, now 5.6 s; with every built file in `dist`, 359.6 s, now 73.6 s. The detailed reports were the same byte for byte in all three.
- The whole test suite by the clock: 54.8 and 61.9 s, now 20.7 and 22.0 s. The audition class alone: 54.7 and 55.9 s, now 14.8 and 14.4 s. One audition test alone: 7.5 and 7.2 s, now 6.2 and 6.1 s.
- Checking one commit by itself, before: 1.1 s the checkout, 2.8 s the restore, 7.5 s the build, 63.5 s the tests, 0.7 s the removal. After, the tests of a commit take about 20 s.
- One break, before: 3.6 and 4.9 s to build, 6.8 and 5.5 s for its tests. Later runs in this round: about 2 s to build and 5 to 7 s for the tests.
- The hook in the real repository: 8.3, 6.4 and 6.6 s. The first real push with it took 10.8 s in all.

## What was verified, and how

All of it on the development machine.

- Every new rule was seen failing first. Then 37 breaks were planted in a scratch clone: 36 were caught by the test named for each. The one not caught loosened a limit by one while the count sat at it, which changes nothing a test can see; a count that climbs is caught by the same test's other check.
- The hook, in a scratch clone with a scratch remote: a clean push went through after the scan; a push that carried a planted address was refused, and the remote did not get it; with the address taken back out of the history, the push went through. Then it ran on the real push of this round and found nothing.
- The check of member names, replayed once on the source from before the update to 1.5.7, against 1.5.7: of 509 names read, it named two, `ExecuteAssignHeroToRole` and `RelevantSkillValue` on the clan screen. Round 88's own commit had removed exactly those two.
- The seven scripts that now take named parameters only were each started with a stray word, and each stopped before doing anything.
- A deploy and a check start, with the owner's two logs copied aside first: the main menu was reached, the game closed by itself, no warning in the log, and its new second line named the build exactly.
- The whole suite passes: 2,629 tests, where the round began with 2,515. Each commit was built and tested by itself before its push.

## What was not verified

- Whether a desktop client for git runs the hook. Pushes from a terminal do.
- The setup program's check against a real release: none has been published.
- A slow key press in real play: the log shows it when it happens, and the field tests watch for it.
- A settings file the game cannot read, in the game: the loader's test holds a file that another program keeps closed.

## Slips of this round, mended before any push

- The full scan found the invented account name of a test, spelled out in a folder path in a comment of mine. It was no real name. The comment was reworded, and the owner is told.
- The comparison of commits found a comment written twice, in a class and in its test. The two unpushed commits were made again without it.
- A script of mine wrote one file with Windows line ends; `git ls-files --eol` showed it, and the file was put back.

## Pointers

- The plan, with step 2 marked done: `docs/PLAN-2026-12.md`.
- How the scan before a push works and how to switch it on: `docs/BUILDING.md`.
- The beta choice: `docs/BACKLOG.md`. The rulings: `docs/DECISIONS.md`.
