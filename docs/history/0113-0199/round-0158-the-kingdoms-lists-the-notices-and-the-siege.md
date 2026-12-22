# Round 158: the kingdom's lists, the map's notices and the siege

Started 2026-12-22. State: open.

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

## Progress

- The owner's answers were given in nine dialogs. They stand in `docs/DECISIONS.md` and `docs/DECISIONS-KEYS.md`, each with [158].
- Built, tested and on `main`: what notes 2, 3, 5, 6, 7, 8, 9 and 10 asked for, the last answers of round 155, and their documents. `git log --grep="^Round 158:"` lists the commits.
- Still being built: Shift plus Tab, from a menu that waits to the map's keys and back.
- After it: a look at who acts on each key of the map, the documents on that key, this record and the status.
- Not done yet: a deploy and the three check starts. The game's folder could not be reached.
- Two questions wait for the owner: Q99 and Q100.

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
- The deployment screen, in a siege: a formation of the kind Ranged held 119 troops, and none of them was a ranged one. The game's share row then says 0 of 0, and the mod's own words after it, "All your ranged are here", are wrong. To be mended in this round.
- "Infantry are using siege weapons." came twice. It is the game's own line, one for each of two infantry formations.
