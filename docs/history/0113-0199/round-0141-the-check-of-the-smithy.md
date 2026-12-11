# Round 141: the check of the smithy family's branch

Started 2026-12-11, finished 2026-12-12. State: finished. The branch of round 139, with round 140 on it, is merged into `main`.

## The owner's notes

Given in the assistant's words, as always.

1. They played with the build of the smithy's branch, and everything went without issues.
2. They asked for the log to be checked for anything that does not fit, and then for the work to go on: the branch's merge.
3. They asked for the next steps, and where the sound plan stands.

## What the log showed

- The logs were copied aside before anything else. The newer one ran the branch's build, made from 65d2e5e: 868 lines by its own count, no warning, no error. The older one is the session that round 138 read. `tools/log-privacy.ps1` found nothing private in the newer one or in the sound library's own log. The sound output never opened: the session had no scene.
- The smithy, opened from a town's menu. The tabs one way, back and round again, each switch saying one tab once. On the Smelt tab: the sort row, two weapons with their yields, Space on one, the smith's row, the charcoal and the Smelt button with the game's reason.
- On the Forge tab: Space on "Orders (6)", which took the first order and read its whole weapon, as the manual says; then Free Build, the tier, the blade and its size from 101 to 103 percent with the changes, the guard's "No more pieces.", the handle's pieces with Left and Right up to a locked one, the usage row and the weapon's numbers. On the Refine tab: both rows disabled, each with what is missing.
- The character sheet for the hero and a companion: the rows, a skill's details and perks, H between the headings, a perk chosen for each. The clan screen, the quests, the pause menu's Save, F1 to F4 on the map, a journey to a town.
- Not in the log: Period on a piece or on a weapon; a forged weapon's window, which needs materials the party did not have; a held key on a size row; the game in another language.
- The smithy's spoken lines were compared by their shape, with names and numbers taken out, with the three kept sessions that ran older builds in a smithy: 3ab7760, acc7029 and 550ea60. 35 shapes stand in both. The 3 that only this session has come from the order's weapon: a size change that misses one of the order's needs, and the chosen use on the usage row.
- The 50 shapes that only the older sessions have come from moments this session did not reach, such as choosing the smith, the list of weapon kinds, the crafting history and the hint about orders, or from size changes that moved other numbers.

## What does not fit, and what it is

- The character sheet's level row said "Level: 6, XP 18592/19650", where F4 and the saved game said level 5. The row read the game's text for the next level, which the screen keeps hidden. The screen shows the level beside the hero's name, after the game's icon, whose hint says "Level" (the hero's and the sheet's view models and the sheet's prefab, read from the game, v1.5.7). Mended this round, a test first.
- A perk chosen for a companion: the mod sent "Character sheet." with the sheet's first hero, then with the companion, about 5 ms before the perk's own line, which is spoken at the priority that cuts speech off. The screen stayed on the companion. After each pick the game builds its hero selector again and sets the hero twice in one frame (read from the game's code, v1.5.7). The item went to the backlog.
- A perk's two effects run together where the first ends without a stop: "for sneaking into towns No morale loss from converting bandit prisoners.". The game joins the two with a blank line, and the text cleaner makes every run of spaces and breaks one space. Counted in the game's code: 8 of its 347 perks with two effects.
- The log line of an activated row writes the row's text before it is cleaned, so that perk's line took three lines of the log. The item went to the backlog.
- "Mighty Blow , at 275": the game's own name for that perk ends in a space (v1.5.7), and the mod's comma follows it. The item went to the backlog.
- "Nothing focused" on Space, 19 ms after the town's menu opened on arrival, before any row had the focus. Like round 138's "Paused.", a key that meets an arrival. Left.
- A pick of a perk does not stay when the sheet is closed without Done: the game's cancel takes back the perks chosen (read from the game's code, v1.5.7); the manual says Escape cancels. As the game does.
- The event log opened twice on the town's menu, each time from Enter. The manual says so: there Enter is the game's key for the log, and Space chooses.
- The log's times go back by about a second at one place. Windows' own event log shows its time service setting the clock at that moment. Not the mod's.
- F3 said "Holding position." while the party stood: as built.

## What the watch list found

- No warning and no error. No log line on the game's thread over 1 ms; the slowest took 0.3 ms.
- Slow key presses, 23 lines. The save's load 138.0 and 1346.7 ms; the smithy's opening 703.7 ms, as in round 138 with 739.5; one switch of the smithy's tabs 131.1 ms. The session's first bracket press on the map took 118.3 ms, where round 130's bracket presses on the map took 15 to 41 ms. The others 9.0 to 53.2 ms, the highest Right on the character sheet's hero row, which switched to the companion.
- Each of the five "Screen back in charge" lines was followed by one announcement.
- No sweep, no beacon, no way and no stuck popup: the session had no scene. 13 kinds of the game's layers without rows, as expected.

## What was decided, and why

- The merge, as the owner asked: `main` moved up to the branch without a merge commit, as in rounds 136 and 138. The log agreed with the owner's word, and the shapes of the smithy's lines showed no word changed.
- The branch was deleted on GitHub and here once `main` was pushed, as in round 138.
- The level row reads what the screen shows: the icon's own hint, "Level", with the level beside the name, then the level bar's text. Plain wording that mirrors the screen, so it was built without a question.
- The run-on went to the owner as Q72. Its cure changes the text cleaner that every spoken line passes through. A period at every line break was tried in a scratch clone and split two labels the game wraps, "New Campaign" and "Walls Level 2"; a period only where the game leaves a blank line passed every test.
- The two hero names, the log's line and the space before a comma went to the backlog. The first needs a change in when a screen speaks again, which every screen with that option shares.
- What the check did not reach stays on the field tests. W1 keeps the part under a window; W4 adds the Smelt tab's weapons, which round 139 moved behind a seam; P7 leaves, since the log shows it; P8 keeps the party screen; P29 is new. To make room in the first part, the seven clan items that need a fief, a workshop, an alley or supporters moved to the second: the clan lists in the log hold none of them.

## What was done

- `main` was pushed with the 17 commits of the branch, 7 of round 139 and 10 of round 140, and the branch was deleted.
- The character sheet's level row, with its test.
- The field tests: the clan items in the second part; W1, W4 and P8 brought up to date; P7 out; P29 new. The test comments that waited on P7 say what the log showed.
- The manual: the level row's words.
- The plan: step 8 has the smithy merged; the board game is its last work.
- The backlog: the two hero names on a perk pick; the log line of an activated row; the space before a comma; the translation's sixth family waits for nothing now.
- The open questions: Q72.
- The status, written anew.

## How it was verified

All of it verified on the development machine.

- Red first: with the new test and the fakes' levels, exactly two tests failed, each for its reason, "Level: 12" where 11 was asked for and "Level: 6" where 5 was. Then both passed.
- Four breaks on purpose, in a scratch clone: the hidden next level read again, the icon's word left out, the bar's own hint put in its place, the bar's numbers left out. All four were caught, each by both level tests.
- The whole suite: 4523 tests.
- The repository's guards after each change of a document: 552 tests. One run failed after a commit had already been made: the first part of the field tests had 20,289 characters. The commit, not yet pushed, was made again with the clan items moved, at 19,342 characters, and then split in two.
- The perks were counted by a script over the game's decompiled list: 374 perks, 347 with two effects, 8 of those with a first effect that ends without a stop.
- The two trials of the cleaner each ran the whole suite in the scratch clone, which was put back afterwards: with a period at every line break 2 of 4523 failed; with a period only at a blank line, none.
- A deploy and a check start: the main menu reached, the game closed by itself when asked, 33 lines and no warning. Its log's build line names b3fc996, the last commit with code.
- Each of the round's commits built and passed by itself: 4523 tests each, 4522 before the level's test.
- The comparison of the commits found no run of lines written twice. Four files are changed by two commits each, each time for another concern: the backlog, the first part of the field tests, the character sheet's tests, first the level's test and then the comments that waited on P7, and this record.
- The privacy scan found nothing open.

## Left open

- Q72, the perk's two effects.
- The two hero names, the log line and the space before a comma, in the backlog.
- The rest of the smithy: W4 needs only Period; W1 under a window, W2, W3, W5 to W8 and W10 need charcoal and hardwood.
- Which call of the game stops the time on the way into a town, from round 138; "Nothing focused" is the same kind of moment.

## What awaits the owner

1. The next steps, put to them with this round's answer: step 8 for the board game; the translation's sixth family, which another agent can build; the sound plan's next step; Q72.
2. On the character sheet: P29.
3. In a smithy: W4, and with the materials the rest of the W items.
4. As before: the battle's items, S26, S25, the trade's T8 to T10, and X26 to X30.

## The commits

`git log --grep="^Round 141:"` lists them, newest first: 11 in all, this record the last.
