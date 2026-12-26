# Round 172: what tells of a person or a computer goes out of the history

Started 2026-12-26, finished 2026-12-26. State: finished.

## The owner's notes

1. The history is to be public one day. What in it tells of a person or of a computer goes out before that, out of every version of every file and out of every commit's message. The owner judged a list by kinds, given in the session. The list stands in no document.
2. Two things stay: the name in `LICENSE` and on the commits, and the time that every commit carries.
3. The old record stays, and is reworded line by line, in a safe way.
4. A plain verdict, such as "good" or "fine", stays where it stands, also in quotation marks.
5. The present repository takes the cleaned history by one forced push. It is the last step, after the owner has seen what changed, and only on their word. The new repository then gets a full copy, so that the work shows with its dates.
6. The library that left in round 104, because its terms are not known, leaves the old commits too.
7. After the full list, which had every place with the words before and after: all of it may go. The swap may be made, and what stands in its way may go with it: the other branches, the old linked working folders, and what git still holds of the old commits here.

## What was known before the work

- `tools/privacy-scrub.ps1` makes a rewritten copy after a private plan, and `tools/privacy-scrub-check.py` proves it a second way. Both date from round 99, when the history was far shorter.
- The scrub renames every commit. The documents name commits by their ids, and a guard holds the frozen record by its checksums. Both have to follow by themselves.

## What was done

- The scrub carries over what its own rewrite makes wrong: the names of commits in the texts, and files of checksums. The commit is eecc72ff, and `docs/BUILDING-PRIVACY.md` says how it works.
- The whole history was rewritten in a scratch copy. At first one test failed on the copy: a guard counts two comments that the rewrite changes. Their new words were mended, and the rewrite was made anew, over the history as it was on the day.
- In all: 1,653 commits rewritten, 1,299 file versions and 73 commit messages changed, 1,097 names of commits carried over, and one file taken out of the old commits. Every commit kept its times.
- The swap was tried with stand-ins first: a bare folder for the repository on GitHub, and a clone of it for the working folder. That showed a fault in the swap's script before it met the real folder.
- Then the repository took the cleaned history by one forced push. Every other branch went, here and on GitHub, and three linked working folders of earlier helpers. Each would have kept the old commits. Only `refactor/key-table` held work of its own. Its one commit was laid on the new history, with the same change.
- The old commits went out of the working folder's git.
- `tools/privacy-allow.txt` lost two entries. What they accepted stood only in the old commits.

## What was decided

- By the owner: what goes, what stays, and the swap. `docs/DECISIONS.md` has it.
- By the session: a text that named a commit names the same commit afterwards, by its new id. Left as they were, the old ids would name nothing that anybody could look up.

## What was verified, and how

All of it on the development machine.

- The copy, by two checks that share no code. The tool's own says that every commit is its original with the plan applied and nothing else. The second one found 0 problems. The scan of the copy found nothing open, in every class.
- The whole suite passes on the copy.
- The times of all commits, compared in the old history and the new: no difference.
- Every distinct line of the copy, 177,259 of them, was searched for words from the list. What it still finds speaks of players, of programs in general, or is a rule of the scan.
- Each new rule of the tool was broken on purpose: 20 breaks, all caught.
- After the swap: GitHub has the cleaned history and no other branch from before it. Git lists no object here that no branch holds. The whole scan in the working folder finds nothing open.
- No code of the mod was changed but for words in comments, so nothing of this round waits for the game.

## Measurements

- The last whole run of the tests: 9,313 passed in 41 seconds.
- The rewrite of the whole history: 538 seconds. The second check: 35. The push of the whole history, with its scan: 221 seconds.

## What was seen and left

- The build in the game's folder was made before the swap. Its log names its commit by the id from before, which the history no longer has. The next build sets that right.

## Where lasting facts stand

- How a cleaned copy is made, proven and put in place: `docs/BUILDING-PRIVACY.md`.
- What goes, what stays, and what comes before the move to a new repository: `docs/DECISIONS.md`, `docs/BUILDING-RELEASE.md` and `docs/PLAN-ROUND-170.md`.
