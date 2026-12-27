# Round 176: a shorter guide, in a player's order

Started 2026-12-27, finished 2026-12-27. State: finished.

## The owner's notes

1. The player guide is to be read together with a reviewer. Some of it is explained or stressed more than a player needs: it is a guide for players and not for developers.
2. Its order: right after the menus comes character creation, and then all of the gameplay.

## What was decided

- What goes into the guide: a screen's keys, a step that is unlike other screens, and a warning of what cannot be undone. What stays out: what the mod says by itself at that moment, how it works, and everything told a second time. `.claude/rules/docs.md` has the rule.
- The order goes the way the game goes: the menus, the character, walking, fighting, the map, towns, war, the party and the clan, the kingdom. Settings, help and the keys come after that.
- The guide was written whole and is shown whole, where samples could have been asked about first. The notes had asked for both, the shortening and the order. One revert brings the old one back.
- The old text is not lost: `git show b085f4fb:PLAYING.md`. `docs/CODE-MAP.md` names it as the place where the mod's words on each screen are told in full.
- With that Q23 is answered, whether one page is too long. It stays one page.

## What was done

- The guide is written anew (2417c9c5): from 46,341 words to 13,355. Eleven headings stood between the menus and character creation, and the mod's options and keys even before the menus. Now the character comes right after the menus. The longest stretch between two headings has 2,276 characters. Bold print stands on four warnings, where it stood on 210 places.
- Its tests are stricter: a stretch between two headings may have 3,000 characters and no longer 10,000, and the guide keeps to 600 characters a line like every other document.
- What pointed at the old text was fitted: the front page, two field tests, the guide to a release.
- The list of keys says what each key does (49718e1e). In the old guide it said 27 times that something is the game's, for the sake of the test that holds the list to the catalog. The test has a short list of its own now, of the game's keys that the mod does not read, by their place. A key that nobody has fails, and so does one on that list which the guide does not name or the mod has come to read.
- The rule on what belongs into the guide stands in the rule file for documents, and the skills for a round's end and for a new screen say the same (754b2556).

## What was found on the way

- No guide and no line of the mod said how a scene is left: Tab is held for about a second. The game itself says it on the training field alone, and Escape there offers only the main menu. The guide says it now.
- The old guide had the first village of the story in the wrong order. The first visit goes on foot, and only the second one over the panel beside the menu. Read from the game's code, v1.5.7. The guide has the seven steps now.
- Nothing says the player's own health in a fight, nor how many arrows are left. The game shows both. The guide says plainly that it is not done, and the backlog has it: whether a key reads them or a line comes by itself is the owner's to choose.
- A battle can be left early only with the mouse, and after a fall one key of the game's runs the rest faster. The mod says neither. It stands in the backlog too.
- What a player has to be warned of stood in passing before, and stands out now: on the map's inventory and on the party screen from the map, one key puts everything on a pile that Enter then does away with; Tab gives up a siege, and in another lord's siege nothing asks first.
- The setup program has a button that says what is installed, and no guide named it. It is the first answer now where nothing is heard.
- The old list of keys gave a battle's orders all ten digits. The formations go from 1 to 8, 0 is all of them, and 9 does nothing. The test's new rule found it.

## What was verified, and how

All of it on the development machine.

- Two readings of the old guide against the new one: the session's own, line by line, and one by the critical reviewer. The reviewer wrote down 52 points on the draft. Each was held against the old guide or the code before it was taken. Nearly all were right; one on Enter was right in half, and one was answered by the game's own texts: the main menu's row is "New Campaign".
- Every text that the guide quotes was looked for in the mod's code, its tests and the game's texts.
- The changed tests failed on the old guide and pass on the new one. The key list is held to the catalog of the keys, both ways, and its new rule was broken seven times on purpose in a scratch clone: each time a test failed.
- Each commit was built and tested by itself.

Not verified: whether the guide has all that a player looks for in it. That is the owner's to say.

## Measurements

- The last whole run of the tests: 9,317 passed in 30 seconds.

## Where lasting facts stand

- What the guide is for and its order: `docs/DECISIONS.md`. What goes into it: `.claude/rules/docs.md`.
