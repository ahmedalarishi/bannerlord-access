# Round 159: story notices with buttons, and the map from every menu

Started 2026-12-22, finished 2026-12-22. State: finished.

## The owner's notes

Two answers to the questions that closed round 158, given in the assistant's words. They came after its record was finished, so they open this round.

1. Shift plus Tab turns to the map in every menu there, also in one that does not wait, such as a town's first menu (Q101).
2. What is built next: the story notices with buttons, which the mod can only close so far. Such a notice asks before a lord is executed.

Before the building, two more answers:

3. A notice with two buttons: the arrows go to them, and Enter or Space presses the one the player is on. Before that they press none. Escape is always "Forget It". Not chosen: an Enter that executes at once.
4. The card of a lord or companion on the party screen: Left, Right and U, as for a troop's upgrade paths. Not chosen: letters of their own, and leaving it for later.

## What the game does (read from its code and its screens' files, v1.5.7)

Story notices:

- Four of the game's notices have buttons. One has two: the question before the player executes a lord, "Forget It" and "Execute Him" or "Execute Her". Three have one: "Proceed" at the two executions of the family quest, and "Assemble" at the third piece of the Dragon Banner. The backlog had counted three.
- What a button means runs as the notice closes, and only where that button was pressed. With the mod's Enter, which closed, nobody was executed, and in the family quest neither execution took place. The talk with the brother opens from the first of them, so the quest may stand still in a save where it was closed that way. That was not seen in the game.
- After the press the scene plays, the title changes, the buttons go, and a click closes. All of that is known to the screen's own widgets alone, and to no property of the screen's data.
- The question comes from the party screen, and from the talk with a lord just defeated. That talk is over before the notice comes, and "Forget It" there takes the lord prisoner.
- A close before the notice's picture is made breaks off inside the game, behind the close and before the button's deed. The mod presses no button until the picture is there.

The map under a menu:

- The mouse reads the map in every menu, waiting or not. Time and its keys rest in one that does not wait.
- Only captivity's two waits have nothing to choose, and they have no panel beside them.
- A menu that follows another is put in its place, in the same window of the game. A new window comes only from the open map. So the mod can tell a menu that the game put there from one that the player rode to.

The card on the party screen:

- It has up to three buttons: Talk on every hero but the player, Recruit on a prisoner, and Execute Prisoner on a captured lord. Recruit is grey on every hero.
- The buttons act on the screen's current character and not on their row. So the mod makes the row's hero the current one first, and presses nothing where that fails.
- Execute Prisoner needs that no encounter runs: it works on the screen opened with P on the map, and is grey in a settlement and right after a battle. Talk works in a settlement too.
- After a talk the game makes the screen anew, and the mod begins at its top.

Screens that the mod does not know, found on the way. Every screen that the game's code loads was held against the mod's source:

- Four of the campaign say nothing: an offer of marriage, a child's education, the choice of an heir after the death of the player's character, and the end of a campaign.
- On an offer of marriage the game's own Enter accepts at once, and Escape declines. Since round 158 Space on its notice in the list opens it.
- A child's education goes on only after a choice, and the choice of another heir than the first needs a click. No key of the game makes either.
- The army's panel on the map says nothing either: its men, its food, its cohesion, and what each party's card offers.
- In a scene in which the player sneaks, the game shows how alarmed each enemy is, and the seconds until the mission fails. The mod says none of it.

None of these was seen in the game, and no log at hand names any of them. They are in the backlog, the four screens as something to be mended before a release.

## What was decided

The four answers stand in `docs/DECISIONS-KEYS.md`, each with [159]. The assistant's choices within them, all easy to undo:

- A notice with one button has it on Enter from anywhere, and on Space only on its own row. When a notice with buttons is answered, the mod names the screen that is back.
- A menu that the game put there by itself is read at the first press of Shift plus Tab, and the next press turns.
- On a hero's card a choice counts only while the cursor stays on the row. The grey Recruit button is read by Period and left out of Left, Right and U.

Asked for later: Q102, whether a troop's upgrade path is forgotten as well when the cursor leaves the row, and Q103, what the brackets say of the place where the party stands.

## What was done

Two agents built the turn to the map and the party card, each on a branch of its own. Their work was read whole before it was put together with the notices.

- One way to the buttons of a screen's movie, pressed as a click does it and only where a click would reach them: 36cd9e8.
- A hero's row on the party screen: 342ad29. Shift plus Tab from every menu: 3463234.
- A text of several lines becomes sentences in one place, for the notices, the tooltips and the campaign's options: 4912031.
- The story notices with buttons: e42ec74 and 54b9f34.
- The backlog had come close to its limit. Its part for the languages is a document of its own now, `docs/BACKLOG-LANGUAGES.md`: a3dbb59.
- A script lists every screen that the game loads, the ones first that the mod does not know: `tools/dev/unknown-screens.py`, 08a4658. It belongs to the method for a game update.

## What was verified, and how

Verified on the development machine:

- The whole suite passes with everything together: 7344 tests, where the round began with 7210.
- Of the notices' first 47 tests 39 were seen failing before the code, and the agents' tests too. Tests that came after their code were held against it by breaking it.
- Rules broken on purpose, one at a time in scratch copies: 101 of the notices and of what they stand on, four of them only after a new test; seven of the script; and the agents' own. Each was caught in the end.
- Each commit was built and tested by itself.
- The build of 54b9f34 was deployed, and the three check starts passed on it: the main menu, no warning, and the game closed by itself.

Not verified:

- Nothing of it has been heard in the game. The field tests that ask for it are in the status.
- How the game's scene and the mod's words fall together after a button is pressed, and what the game itself says of the death right after the notice closes.
- What the mod reads of the running game has no offline tests: whether a click would reach a button, and the press itself.
