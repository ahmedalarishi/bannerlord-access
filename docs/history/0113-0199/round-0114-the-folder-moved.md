# Round 114: the folder moved

Started 2026-12-04. State: in progress.

The owner moved the repository's folder, as the plan prepared it in round 113. This round runs the checks that the plan lists for the first session in the new place: `docs/PLAN-2026-12.md`, under "The move of the folder".

## The owner's notes

Given in the assistant's words, as always.

1. Would the move create the repository on GitHub anew, with a new creation date? Answered: no. The move touches only this computer. The link to GitHub lies in git's settings inside the folder and moves with it, and commits keep their ids and dates. The only new repository the plan holds is the one for going public, and that waits for the owner's word.
2. Had the folder moved yet? At that moment it had not: nothing had been changed.
3. The move is done.

## Progress

The plan's checks after the move, by its numbers:

1. Git: done. No changed file, `git fsck` finds nothing, the remote is still named, and after a fetch this folder and GitHub stand on the same commit.
2. What git never carries: done. All 14 files of the backup are in the new place, each equal to its copy by checksum. The rest of the moved folder arrived in the state it had before.
3. The build folders, then the whole suite: done. Ten build folders lay beside the five project files, and 14 of their files still named the old place. Those ten were deleted, and nothing else. After a build from scratch the whole suite passes, 2,515 tests, and no file of the new build names the old place.
4. The privacy scan: done. In the new folder it finds what it found before the move: nothing open, and it still reads the private terms file. A scratch copy with one planted line that names the repository's folder on this computer was caught. Without the line the copy showed nothing open.
5. A deploy and a check start: done. The owner's two logs were copied aside first; both were check starts of round 113. The build was made in the new folder. The main menu was reached, the game closed by itself when asked, and the log holds no warning or error.
6. What a session is given by itself: done. This session was forked from the one of round 113 and started again in the new folder. At its start it was given `CLAUDE.md` with the status pulled in, and the index of its private notes from the new place. Two rule files arrived with their check words when files of their areas were opened, and a skill loaded from the new folder.
7. The status and the private note about the folder: not yet.

One thing learned on the way: a scratch copy cloned from the working folder names that folder in its own git settings, and the scanner reports it there. That is right. For a clean comparison, the copy gets the real repository's remote address first.

## Pointers

- The plan, with the checks: `docs/PLAN-2026-12.md`.
- The round that prepared the move: `docs/history/0113-0199/round-0113-the-documents.md`.
