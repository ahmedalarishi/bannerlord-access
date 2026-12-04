# Round 114: the folder moved

Started and finished 2026-12-04. State: finished.

The owner moved the repository's folder, as the plan prepared it in round 113. This round ran the checks that the plan lists for the first session in the new place: `docs/PLAN-2026-12.md`, under "The move of the folder". Each passed. Nothing in the mod or its tools changed.

## The owner's notes

Given in the assistant's words, as always.

1. Would the move create the repository on GitHub anew, with a new creation date? Answered: no. The move touches only this computer. The link to GitHub lies in git's settings inside the folder and moves with it, and commits keep their ids and dates. The only new repository the plan holds is the one for going public, and that waits for the owner's word.
2. Had the folder moved yet? At that moment it had not: nothing had been changed.
3. The move is done.

## What was done

- The plan's seven checks after the move, below. The record was opened with the first six (1e508fa).
- The ten build folders beside the five project files still named the old place. They were deleted, and nothing else, and built again from scratch.
- The status was written anew, and the plan's section on the move says it is done (3696584).
- The session's note about the folder was rewritten. It is not in the repository.
- This record, as the round's last commit.

## What was verified, and how

All of it on the development machine.

1. Git: no changed file, `git fsck` finds nothing, the remote is still named, and after a fetch this folder and GitHub stand on the same commit.
2. What git never carries: all 14 files of the backup are in the new place, each equal to its copy by checksum. The rest of the moved folder arrived in the state it had before.
3. A build from scratch in the new folder: the whole suite passes, 2,515 tests, and no file of the new build names the old place.
4. The privacy scan finds what it found before the move: nothing open, and it still reads the private terms file. A scratch copy with one planted line that names the repository's folder on this computer was caught. Without the line the copy showed nothing open.
5. A deploy and a check start, with the owner's two logs copied aside first; both were check starts of round 113. The build was made in the new folder. The main menu was reached, the game closed by itself when asked, and the log holds no warning or error.
6. What a session is given by itself. This round's session was forked from the one of round 113 and started again in the new folder. At its start it was given `CLAUDE.md` with the status pulled in, and the index of its private notes from the new place. Two rule files arrived with their check words when files of their areas were opened, and a skill loaded from the new folder.
7. The status and the private note about the folder say where things stand now.

## What was not verified

- A session started without any earlier history has not been seen in the new folder. The session of check 6 carried round 113's conversation with it. Nothing suggests that a fresh one is given less at its start.

## What was learned

A scratch copy cloned from the working folder names that folder in its own git settings, and the privacy scanner reports it there. That report is right. For a clean comparison, the copy is first given the real repository's remote address.

## Pointers

- The plan, with the checks: `docs/PLAN-2026-12.md`.
- The round that prepared the move: `docs/history/0113-0199/round-0113-the-documents.md`.
