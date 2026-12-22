# Round 159: story notices with buttons, and the map from every menu

Started 2026-12-22. State: open.

## The owner's notes

Two answers to the questions that closed round 158, given in the assistant's words. They came after its record was finished, so they open this round.

1. Shift plus Tab turns to the map in every menu there, also in one that does not wait, such as a town's first menu (Q101).
2. What is built next: the story notices with buttons, which the mod can only close so far. Such a notice asks before a lord is executed.

## What the game does (read from its code, v1.5.7)

Story notices:

- Four of the game's notices have buttons. One has two: the question before the player executes a lord, "Forget It" and "Execute Him" or "Execute Her". Three have one: "Proceed" at the two executions of the family quest, and "Assemble" at the third piece of the Dragon Banner.
- What a button means runs only where that button was pressed. With the mod's Enter, which closes, nobody was executed, and in the family quest neither execution took place.
- After the press the scene plays, the title changes, the buttons go, and a click closes. All of that is known to the screen's own widgets alone, and to no property of the screen's data.

The map under a menu:

- The mouse reads the map in every menu, waiting or not. Time and its keys rest in one that does not wait.

## Progress

- The record is open. The game's side is read. The turn to the map goes to a subagent, and the notices are built in this session.
