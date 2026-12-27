---
name: finish-round
description: Close a round of work on Bannerlord Access. The checks, the documents, the commits, the round's record, the push and the reply to the owner. Use when a round's work is done, and before any push.
---

# Finishing a round

A round is one set of the owner's notes. Its number is the next one after the newest record under `docs/history`.

## 1. Check the work

1. `dotnet test`: the whole suite passes. The count and the seconds of the last such run go into the record; `.claude/rules/history.md` has the line's form.
2. Each new rule was seen failing first. A rule in code was also broken on purpose once, in a scratch clone (`tools/dev/break-on-purpose.py`; with `--at-once 3` it runs three breaks side by side).
3. If the mod's code changed: run `tools/deploy-and-start.ps1` with a scratch folder for `-Out`. It deploys and makes the one check start, with both checks. The check start writes its log into a folder of its own, so the owner's two logs stay as they are. Never end the game by force.
4. If the round changed a cue's loudness, a gain, or how many sounds may play at once: run `tools/render-auditions.ps1` before the last push. It refuses a scene that is all but silent or reaches full scale, and no test renders a whole scene.

## 2. Bring the documents up to date

Only the ones this round touched:

- `PLAYING.md`: a key that changed, and what a player has to know to use what is new. `.claude/rules/docs.md` says what stays out.
- `docs/FIELD-TESTS.md`: a new item for each thing that awaits its first check in the game, under the place where it can be tested; its first lines name its other files. An item has a short id, what to do, the words to expect, a "Log:" line where the ear cannot tell, and at its end the round in square brackets. Take out only what the owner confirmed or a log showed.
- `docs/OPEN-QUESTIONS.md`: what awaits the owner's word. `docs/DECISIONS.md`, `docs/DECISIONS-SCREENS.md` for a screen of the game's and `docs/DECISIONS-KEYS.md` for keys: what they ruled in this round.
- `docs/BACKLOG.md`, `docs/KEYS.md`, `docs/SOUND-ENGINE.md`, `docs/CODE-MAP.md`, `docs/BUILDING.md`: where the round changed their subject.
- `docs/STATUS.md`: written anew. It is replaced, never added to. One line counts what awaits a test, and `python tools/dev/field-tests-by-round.py docs` gives its two numbers. It names an item only where the item is open, and holds no list by round.

## 3. The commits

- One commit for each concern. Each message begins "Round N:" and ends with the co-author line.
- One file that carries two concerns is staged piece by piece: `tools/dev/stage-by-hunk.py`.
- The round's record is its own commit, and the last.

## 4. The record

`docs/history/<hundred>/round-NNNN-short-title.md`, first line "# Round N: title", and one line in that folder's `README.md`, newest first. What a record holds is said in one place, the rule file for the history folder: `.claude/rules/history.md`.

## 5. Before the push

`python tools/dev/checks-before-push.py <scratch folder>` runs the three checks in this order and names how each ended. It judges no finding: the scan's own last line and the comparison are still read.

1. Build and test each commit by itself: `python tools/dev/check-each-commit.py <scratch folder> <commit> ...`. It checks two side by side; `--at-once 1` in front of the folder takes one after another. The script above finds out by itself which commits the push sends.
2. Compare the commits with each other: `tools/compare-commits.ps1 -Round <N>`. It has no pass or fail. A file that two commits change is often right; a run of lines written twice usually wants to become one.
3. Look for private things: `tools/privacy-scan.ps1`. A finding is told to the owner before anything is done about it.
4. Push to the private repository.
5. Make the round public. `docs/BUILDING-PRIVACY.md` has the steps, under "Making a round public". Every new line is read before it goes out. Its last step looks for reports and changes that others wrote there.

## 6. The reply to the owner

- Under their own numbers, in their order.
- What others reported or offered in the public repository since the last round, or that there is nothing new.
- For each: what was done, what was verified and how, and what could not be verified here.
- Which field tests left the list, each with what it was and what cleared it: the owner's word or the log.
- What now awaits them in the game, by the ids of the field-test list.
- A choice that needs their opinion is asked with the question dialog, one proposal first. Never "this or that?" in running text.
- Short sentences, headings, lists. No tables.
