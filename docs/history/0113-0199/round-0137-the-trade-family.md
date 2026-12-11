# Round 137: the trade family

Started and finished 2026-12-11. State: finished, on the branch `refactor/trade`, which is pushed as a backup. It is a refactor, so the branch is merged into `main` only after the owner's check in the game. The translation's fourth family went to `main` in this round.

## The owner's notes

None of its own. The work is what the owner chose in round 136: the plan's step 8, one family at a time, each on a branch of its own with their check on its screen, the trade first; and beside it a subagent on the translation's fourth family.

## What step 8 asked of the trade family

- Period on the inventory and trade screen read the game's item popup directly, from the trade family's file: its stats and its trade rumors. That read goes behind a seam, and the folder-order guard's entry for the file goes.
- The family's two list builders were single methods: the trade's 258 lines, the barter's 116. The review of round 112 asks one small function a section.
- Nothing a player hears changes.

## What was decided, and why

- A refactor runs on its own branch. Apart from the translation's family, `main` stays as it was until the owner's check in the game.
- No question went to the owner before the building: a refactor changes no key, no word and no default.
- One seam for the popup, with both its parts: the stats and the trade rumors stand in one popup on the sighted screen. Its adapter reads the stats through the adapter the smithy shares; the smithy keeps its own reads until its branch.
- The registration that the tests and the catalog's checks use has a popup that reads nothing. The screen's own tests hand in a fake.
- Each list became a class of its own, moved whole first. In a commit of its own, each then read the game through the short names of `ScreenRows`, as the code map asks of a hand-built screen that grew into a class.
- Those short names trim the game's texts, as the smithy's are trimmed. A screen reader does not speak the spaces, so this was taken without a question.
- Breaking the moved code found cases no test held. The code behind each is needed, so the tests got the cases, as in round 135.
- The branch's check stands in the status and in this record, not in the field tests, as for the refactors before it.
- The translation's commits were read here before they reached `main`, as in round 132. The branch was then rebuilt on `main`'s tip, so that the build the owner checks is the one the merge gives.
- Two choices the subagent made while building, each easy to undo, are kept as wording. "Unnamed" is NVDA's word for unlabeled in each language, such as "Unbeschriftet" beside round 131's "Unbenannte Auswahl". And a perk's "locked" joined the family while its four other states stay English, as a translation that comes one family at a time allows; the guard of one home holds every "locked" to its home. A native speaker reads both first.

## What was done

### The seam

- Period's two parts are joined by a tested builder, `ItemPopup` in `Services/TradeWords.cs`.
- The seam is `Abstractions/IItemPopup.cs`. Its adapter, `Abstractions/Adapters/ItemPopupAdapter.cs`, is the rumor adapter moved whole under a new name; its fake stands in the tests. The root hands the seam to the screens, and the start makes the adapter.
- The folder-order guard lists four screens now, not five. With the trade's entry planted back, it fails.

### The cut

- `Narration/TradeList.cs` has 18 functions with its constructor, the longest 22 lines, 301 lines in all. `Narration/BarterList.cs` has 7, the longest 25 lines, 142 lines in all. The family's file went from 548 lines to 153.
- Each part was moved whole. Held line by line against the old method, the differences are declarations, the fields, the calls between the functions, and the table of slots that the loop wrote inline.
- The rewrite into the short names was held to the commit before token by token, twice: once with the rewrite's own rule, and once the other way round, by counting brackets. Both found the same 9 and 6 stretches, each an edit made by hand.
- Five scripts did the moving and the checking. They stand in the round's material, `docs/history/0113-0199/round-0137-the-trade-family-material`. Each checker was seen catching a planted change before its result was trusted.

### The cases no test held

- Each moved function was broken once: 63 breaks, and 13 of them were not caught. At the trade: the equipment set row's three sets, a slot's item, a row the game cannot trade, the stealth set's refusal, a row the game's filter hides, and a filter number the game does not have. At the barter: the two offers, the order of a side's pools, a bare Left on the game's spinner, and the step that never offers less than one.
- The tests got 10 cases for them, 6 at the trade and 4 at the barter. The fake of the inventory got the game's three set methods as the game's code has them.
- A filter number the game does not have is held only to still read as the filter row. Which filter it then names is not pinned: the game has six.

### The translation's fourth family, on `main`

- 20 commits from a subagent, tests first, in a scratch copy: "locked", "unlocked" and "you" after a row's own words; "Category", "Unknown" and "Unnamed" where the game gives no name; and the tutorial's five trainers. All in the 12 languages. Their homes are `Services/ShortWords.cs` and `Services/PersonNames.cs`, and `docs/TRANSLATION.md` has the family.
- "selected" was a word of the row already, and 20 lines in 9 files glued it by hand; 4 of them in a form the guard did not search. They take it from the row's words now, which moved to Services: two sentence builders there glue it too. The guard searches both forms.
- The kingdom's category row lost a fallback that could never be reached.
- Each word is the game's own for the same use, or else NVDA's, 2026.3. The rookie and the veteran trainer were read again here from the game's objectives: they agree in all 12 languages.
- The commits were rebuilt on `main`'s tip. Each kept its message, author and date, and the new tip's files differ from the subagent's only by what `main` gained in round 136.
- In a commit of the assistant's: the manual, X26 and X27 in the field tests' second part, and the backlog. The manual had not said that a tab's word is in the game's language since round 132. It does now.
- Round 136 left the translation guide's paragraph on step 6 to this family. It says now where the scene's sentences stand since rounds 135 and 136, and how a later family takes them on.

### The documents

- The plan's step 8 is in progress. The plan and the backlog count four screens past a seam. The code map leads to the two lists and to the popup's seam.

### Found in passing

- The rule for documents has no long dash, and no check looked for one. The manual held nine. The guard of a document's form names a long dash with its line now: it named those nine, and a sample with one planted in it, first. Each became a colon, a comma or a full stop, on the branch, since the rule was the owner's already.

## How it was verified

All of it verified on the development machine.

- The tests came first: 4410 pass, 63 more than at the round's start: 46 from the translation, 16 for the trade and the barter, and 1 for the documents' form.
- Every build had no warning and no error.
- The 5 new rules were broken on purpose once each, in a scratch clone: all caught.
- The moved functions were broken on purpose 63 times, and 50 of the breaks were caught at first. With the new cases, all 68 breaks ran again on the branch's last code: all caught, each of the 13 by its new case.
- The translation's subagent broke its rules 37 times, in a scratch copy of its own. 34 were caught at once and one was refused by the compiler. One, a row that cannot be read said as an empty line, passed every test until the subagent added the case. One broke no rule: a grammar mark that the game's engine reads.
- The check against the game's engine, run here on `main`'s tip: the engine of v1.5.7, 30 texts of the mod's, all 30 in each of the 12 languages, and no finding.
- The build made from ee14e1e passed a check start: the main menu was reached, the game closed by itself when asked, and the log had 33 lines, with no warning or error and nothing private. Its second line names the commit. After the branch was rebuilt on `main`'s tip, the build made from 550ea60 passed one the same way: the main menu, the game closed by itself, 33 lines with no warning or error and nothing private. That build is in the game's folder, with the 12 language files. The owner's two logs were copied aside first, and both check starts left them as they were.
- The rebuilt branch carries the same changes as before: its whole patch against `main` is the one it had against the old base, but for one line of context in the code map, which `main` changed.
- Each of the round's commits built and passed by itself before its push: the 21 on `main`, and the branch's 12.
- The comparison of the commits named 4 runs of lines written twice, all in this round's scripts: the like beginnings that read two files, the report of a changed stretch, and the table of short names that the token check takes from the rewrite. Each script runs by itself, so each keeps its own. That shared table is why the bracket check was written: it shares nothing with the rewrite. 14 files are changed by more than one commit, each time for another concern; this record by its opening and its end.
- The privacy scan, over the working folder and every branch, found nothing open, before each push.

## Left open

- The message of the commit that cut the trade list says that the trade's tests pin every row. The breaks found 8 cases there that no test held; a later commit gave the tests those cases. A commit's message is not rewritten.
- What the adapter reads of the game for Period runs only in the game, so no test runs it. The owner's check of Period covers it.
- The smithy and the board game come next for step 8, each on its own branch.
- The translation's next family, as the backlog lists it. No native speaker has read the words of any family yet; `docs/TRANSLATION.md` says what to read first in the fourth.

## What awaits the owner

The branch's build is in the game's folder. Its check decides the merge. Everything should sound and read as it did, and any difference is a finding.

1. In a town's market, a trade: every row once, from the Filter row to the last slot. Left and Right on the Filter row (T8), and on the Equipment set row.
2. Period on an item of theirs and on one of yours: its stats, then its trade rumors where there are any.
3. Right to buy one and Left to give one back. The last one of an item (T9). U on an item of yours, once in the civilian set.
4. A barter, if one comes: Left and Right on gold or a stack, Space to offer it, and the appeal row.
5. Afterwards, the log has no warning, and its last line counts its lines.
6. Whenever the game is in German: X26 and X27, the short words and the trainers. They are on `main` already, so any build after this round has them.

On the owner's word the branch is merged into `main` without a merge commit, and pushed. Then the branch is deleted.

## The commits

`git log --grep="^Round 137:"` lists them, newest first: on the branch `refactor/trade` until the merge, and on `main` after it. 34 in all, this record the last. 22 are on `main`: this record's opening, the translation's 20, and the assistant's commit of its documents. 12 are on the branch alone: the seam, the cut, the scripts, the tests, their documents, the manual's long dashes, the status and this record.
