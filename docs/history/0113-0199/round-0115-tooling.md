# Round 115: tooling

Started 2026-12-04. State: in progress.

Step 2 of the plan, `docs/PLAN-2026-12.md`: tooling. It needs no game. Its eight points are one round, pushed at each checkpoint, because each point can be checked when it is whole.

## The owner's notes

Given in the assistant's words, as always.

1. Go on with the next steps: step 2 of the plan.
2. Asked what the setup program should do when a release file comes without a checksum, the owner pointed to another accessibility mod's installer as the model: commits go to its main branch, and its installer takes only published releases. That installer checks each download against GitHub's checksum, refuses a mismatch, and installs a file that has none with a warning in its log.
3. The owner asked for a neutral evaluation of a beta choice in the setup program: the newest build from the main branch, without a release. Evaluated: worth doing once the repository is public and there are testers. The owner put it in the backlog.
4. The owner asked how a file could come without a checksum, and why GitHub would not send one. Answered: GitHub computes one for every file uploaded now; only files from before it began have none, and this project has published none yet. The case is left to the assistant, who chose what that other installer does: install, and say the file could not be checked.

## Progress

The plan's points, by its numbers, each measured before it is changed:

1. The privacy scan made faster: not started.
2. The privacy scan before every push: not started. Waits for point 1.
3. The audition scenes rendered in the background: not started.
4. The break-on-purpose runs and the per-commit check, timed part by part: not started.
5. A check that every member name read from the game exists in the game's files: not started.
6. A count of sentence-like texts in game-facing code: not started.
7. Small repairs: not started.
8. The scripts of step 1 made general and put under tests: not started.

Also for this step, from the backlog: every tool script takes named parameters only.

## Pointers

- The plan: `docs/PLAN-2026-12.md`, under "Step 2. Tooling".
