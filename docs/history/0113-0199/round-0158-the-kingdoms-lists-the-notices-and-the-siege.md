# Round 158: the kingdom's lists, the map's notices and the siege

Started 2026-12-22, finished 2026-12-22. State: finished.

## The owner's notes

The notes after playing with the build of a67f714, given in the assistant's words.

1. The prisoners in a dungeon are reached now.
2. A side observation: after battles and in towns the mod says "Their troops" and "Their prisoners", where the screen shows the town's name. The question is whether other screens have the same difference.
3. The kingdom's pages. The list of policies becomes a selector row like the others, since browsing it selects anyway; the same for the clans on the first page, and the same for diplomacy.
4. The Controls tab works: Objectives moved to G, Backspace on a row put its own key back, and putting all keys back works too.
5. Whether a settlement can be clicked from far away, for basic information or its encyclopedia page. To be confirmed. Also whether villages carry an icon for what they have, such as a sheep.
6. A new idea: on the campaign map, say when a party comes into sight and when one goes out of sight.
7. A short, odd piece of music, like a notification, with nothing on the screen and nothing in the event log.
8. Whether the game shows a siege's progress while the party waits outside a town or a castle. If so, it becomes a part of the menu.
9. In a barter the quality of a thing is not told.
10. Whether the votes over a conquered fief can be reached: a town was taken, and it is not clear where to vote.

The owner also asks for a check of the log against the field tests, and for work that can be done independently to go to subagents, up to five, which are kept for later tasks.

## The log, held against the field tests

The session ran on the build of a67f714. Its log has one warning, the slow opening of the sound output, and the game closed cleanly.

What leaves the lists:

- By the owner's word and the log: a dungeon's prisoners from its door (S39, its first half), and both ways back to a key's default (A29).
- By the log alone:
  - The options screen opens on the tab used last (A16).
  - A story notice is said once (A26).
  - An encyclopedia page opened over another screen is read at once (P30).
  - F on a busy person from behind says why nothing happens (S9).
  - On a horse, a second M turns nothing that is turned already (H6).
  - Shift moves gold by a hundred in a barter (X7).

What is shown in part stays, shortened to the rest: A23, A25, A27, A28, A32, S10, S17, T12, T14, T19, X2, X14, X36.

What else the log shows:

- The sound output opened slowly a thirteenth time: 8524 ms. Of them 5056 went into loading the library, and 3065 into deleting the library's old log, the first of that step's five parts to be slow. Both wait for the drive that the game lies on. `docs/LOG-WATCH.md` has it.
- Two ways to a door ended in "none", from outside a besieged town's walls to a door inside. The walls lie between, and it is no fault.
- The deployment screen, in a siege: a formation of the kind Ranged held 119 troops, and none of them was a ranged one. The game's share row then says 0 of 0, and the mod's own words after it, "All your ranged are here", were wrong. Mended in this round: 2021091.
- "Infantry are using siege weapons." came twice. It is the game's own line, one for each of two infantry formations.

## What the research found

Read from the game's code and its screens' files, v1.5.7, unless it says otherwise.

- Note 2: every title of the mod's was held against the screen's own files. 26 differed, on 10 screens. 14 are mended, five stay by the plan the owner answered, such as "Your troops", and seven are in the backlog.
- Note 3: browsing one of the kingdom screen's lists does select, on all five tabs, and choosing there changes nothing in the campaign.
- Note 5: confirmed. The mouse resting on a settlement shows a tooltip at any distance, and a right click on its name opens its page. A village's plate carries the picture of its main product, and each plate the banner of its kingdom; the name's color tells whose side it is on.
- Note 6: the game's own event for a party that comes into sight is raised before anyone can see the party, and not at all for the parties of a loaded game. The mod looks at every frame.
- Found with note 6: F1 said "Playing" while time stood still. The mod read the game's raw time mode, which stays at play while time waits for a party with nothing to do.
- Note 7: by elimination a notice of the map, and not proven. The game plays a short sound with each and shows its text only under the mouse. The mod had no line for them, spoken or in the log. The most likely one is a peace offer. A siege camp's sound was weighed too and ruled out: no siege of the player's stood at that time.
- Note 8: sighted players see the camp as a bar and each engine and wall with its own. A player who commands a siege has to choose the engines, or none is ever built; the mod has no way to it yet.
- Found with note 8: after an event in the siege's menu the game itself stops time. Its keys work again right after it by the code, and no fault of the mod's was found that kept them dead. What the mod lacked was any answer to them and any line of them in the log.
- Note 9: the barter's own table leaves out an item's quality, though the offer's worth counts it and the thing that changes hands has it.
- Note 10: nothing was there to vote on yet. The game says "Election is started" as a town falls, and makes the election in the town's next daily tick, once campaign time runs. The options are the three clans with the best claims, so one's own name is not always among them. A kingdom of one clan holds no election, though the game says so there too.

## What was decided

The owner's answers were given in eleven dialogs. They stand in `docs/DECISIONS.md` and `docs/DECISIONS-KEYS.md`, each with [158]. In short:

- The kingdom's five lists are selectors. The party screen's other side goes by the screen's name, "Dismiss" among them.
- A barter's item has its quality, and its gold can be typed.
- On the map, Period and Ctrl plus Period follow what was turned to last. A row of the brackets says what the plate shows.
- An enemy in sight is said by itself, on the map and in every menu that waits; of a party out of sight, only the one that is followed.
- Notices are said as they come, and Slash opens their list.
- In a menu that waits, Space only chooses, and Shift plus Tab turns to the map's keys. What the key does in a menu that does not wait is asked as Q101.
- Choosing siege engines waits for the troop deployment mode.
- The game's picture of influence is said as its word, once in a sentence that names it itself. The coin stays "Denars".

## What was done

The work was built by five agents, each on a branch of its own, side by side. Every change was read before it was put together with the others.

- The kingdom's lists as selectors: 23e6b88, with the war strategy, 440c942, and the gift popup, e22f0ce. The election popup: a ruler's keys, 2db2a4c, its opening, e7f67c8, Period on an option, 046b523, and the manual on when a fief's election comes, 4061ff3.
- The party screen's other side by its name: b1e96ab and 94d2dec. The encyclopedia's titles: 58831be. A barter's quality: df87b9e, and what lies about in a scene, 3262f7e. Gold typed: 5cafe3e.
- F1 and the time keys in the map bar's words: 38a2683. The plates: 6b1c119 and 552c385. Period and Ctrl plus Period: 3a3b850 and 663a0c2. A warning that cuts off nothing but log lines: 09a024f. In sight and out of sight: 941fee9 and 862db17.
- The time keys in a menu that waits: 2bcfab7. The camp in the siege menu's text: bb8feab. What becomes ready: fe4215b. The encounter panel's numbers: 226db28.
- The notices: each in the log, 1612822; said as they come, 8568e95; how many after a load, 8d7189a; the list on Slash, d3ddc05, from a menu too, 126c4ed and 32fa4ca. What the mod's own screens share: c671c10. The manual: 38df217. A notice gives way to nothing but a key: c6712f9.
- After the last answers: the quest words of a place only in view, 2455d39; a hidden number of troops with its size, 40f69ab; a place that a quest points at itself, and one quest counted once where it was counted twice, d9bb07d; Enter on the two panels beside a menu, ed21a35; Shift plus Tab from a menu that waits to the map and back, 312300c; the picture of influence, 7240a21; who comes into sight in every menu that waits, 9c49587.
- The test of what many voices cost no longer fails on a busy machine: 2c7b91f.
- An agent that had not built them went over the keys of a menu on the map, and found seven faults. Each is mended:
  - Shift plus Tab could end a siege: the question behind "Leave" does not wait, and there the key was the game's Tab again. Now it leaves no menu, acfb91e. An old offer that took one more press went with it.
  - Tab on the panel beside a menu acted twice, ecb15c7. A menu's hint always said "Tab", also where the game's key is another one, 6f63aef.
  - Keys acted on what lies behind a story notice, 93f78df. Home in captivity answered twice, 46afe5d. A key pressed again right after it came up kept its old owner, 2a285f6.
- The tests that the turn to the map had lacked: d8a9941.
- Found on the way and not built: a story notice with buttons, such as the question before a lord is executed, can only be closed, and by the game's code the deed needs its button. The backlog has it, to be mended before a release.
- Before the building, from the log: a share on the deployment screen no longer says that all are here, 2021091.
- The documents: `docs/DECISIONS-KEYS.md`, `docs/FIELD-TESTS-MAP.md`, `docs/FIELD-TESTS-KINGDOM.md` and `docs/CODE-MAP-SCENES.md` were split off from documents that had come near their limit, and `docs/SIEGE-ENGINES.md` keeps what was read for the troop deployment mode.

## What was verified, and how

Verified on the development machine:

- The tests of each change were seen failing first.
- The whole suite passes with everything together: 7210 tests, where the round began with 6425.
- Rules broken on purpose, one at a time in scratch copies: 601, and each was caught but one, a leftover line that changed nothing and was taken out. A few breaks were caught only after a test had been added or mended.
- The reviewer's own 34 tests, on the mended state: 32 pass. In the other two the mod misses several frames on purpose, and a key it keeps goes back to the game, as is meant. By the game's code that gap does not come up in normal running: the keyboard is read once in a frame, and each module gets its turn once in the same frame.
- Each commit was built and tested by itself. Nine of the first 34 failed on one test alone, which timed the sound library by the clock while the machine was busy; it passed alone on each of the nine, and is mended since. One later run failed 677 tests, since its checkout was in no repository; the cause was not found, and the commit passed when it was repeated.
- The build of b7b490f was put into the game's folder, and three check starts passed with it: the main menu each time, no warning, and the game closed by itself. The console's check passed too. The options check read 50 keys of the mod's and 91 of the game's on the Controls tab. The mod's patches, the new one on a barter's Enter among them, were applied without a warning.

Not verified:

- Nothing of it has been heard in the game. The field tests that ask for it are in the status.
- What the mod reads of the running game has no offline tests: the tooltips, the pages, the plates and who is in sight; how the notices are found on the map's screen; the numbers of a siege.
- How a screen reader takes a warning that cuts in, and how often enemies come into sight in play. A model of the map says about 3 a minute at play and 11 in fast forward.
- Shift plus Tab where Steam's overlay has the same key: whether the press reaches the game then.
