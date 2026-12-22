# Round 161: the answers of round 160

Started 2026-12-23, finished 2026-12-23. State: finished.

## The owner's notes

Their answers to the questions that closed round 160. They came after its record was finished, so they opened this round.

1. The Retreat, where the player's character can retire, goes into the backlog for now (Q104).
2. At a town's gate the sentence on the nearest settlement says "your party is here" too, as the brackets do (Q105).
3. F1 in character creation says "increased" where the screen shows its arrow, as on a child's education (Q106).
4. After a story notice without buttons the screen behind it is named again. Over the open map nothing is said (Q107).
5. After these three small changes nothing new is built until the owner has played and sends notes.

While it was built: the five agents of rounds 158 to 160 are not used any further. None of them was running.

## What the game does (read from its code, v1.5.7)

- In character creation the panel has an arrow beside an attribute, and one beside the marks of a skill's focus points, where the answer of the step gives them. On a skill the game's flag for it has another name than on a child's education.
- The game sets those arrows anew only as an answer is chosen. So a step that the player has just come to still shows the arrows of the step before, and the review shows those of the last step.
- A story notice is down before its own close returns, and one that waits behind it comes up two frames later at the earliest. So the screen behind can be named at once.
- The notice takes the keyboard and leaves the screen behind it active. That is why nothing else had named that screen.

## What was decided

The owner's answers stand in `docs/DECISIONS.md` with [161], and the one on the Retreat in `docs/BACKLOG.md`. The assistant's choices within them, all easy to undo:

- "Your party is here" is said of the nearest settlement only while the camera is on the party. From any other point the sentence gives the way from there, as before, because it tells of that point.
- The review says "increased" too, since the screen has the arrows there.
- Where a notice does not close, nothing is named: it is still up.

## What was done

- The nearest settlement at a town's gate: aba7fa52.
- What a choice has raised, at F1 in character creation: d81e6967.
- The screen behind every story notice: c727f008. The rule became shorter than it was, since it no longer asks whether the notice had buttons.
- The documents: 10dea56f. One thing was found on the way and is in the backlog: the pictures of the traits that the steps of character creation show, which nothing says.

## What was verified, and how

Verified on the development machine:

- The whole suite, 7587 tests, none failed. The round began with 7579. Each of the round's commits was built and tested by itself, and passed.
- Each of the three changes was seen failing first, in seven tests. Then six rules were broken once on purpose, in scratch copies, and a test catches every one.
- One older test failed when the whole suite ran: it held the silence after a notice over a siege's menu, which is what the owner's answer ends. It expects the menu's words now.
- The three check starts of the build from 10dea56f passed: the main menu, no warning, and the game closed by itself each time.
- The commits compared with each other: no run of lines is written twice.
- The privacy scan found nothing in what is pushed.

Not verified: none of it has been heard in the game. M43, T24, X42 and X55 ask for it.

## What is left open

- The owner plays first. Their notes open round 162.
- What rounds 158 to 160 brought has not been heard in the game either; the status names it.
- The troop deployment mode, with the siege engines, stays the first proposal for what is built next.
