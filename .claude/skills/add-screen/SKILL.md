---
name: add-screen
description: Make a screen of the game speak, as a registration in the screen catalog of Bannerlord Access, or change how one speaks. Use when a screen is silent, when the log says "No descriptor for", or when a screen's rows, keys or wording change.
---

# Adding or changing a screen

The steps are in `docs/CODE-MAP.md`, under "How to add a screen". That is their one home; this page says what to keep in mind while following them.

## Before any code

1. Find the screen in the log: `No descriptor for <type> (movie '<name>')`.
2. Research it in the game's own code and in its prefab: the skill `game-research`. Write down what a sighted player sees on it: every text, every icon that carries meaning, every button and what disables it.
3. Find out which keys the game itself reads on that screen: `docs/KEYS.md`, and the screen's own view class.
4. Collect what the owner has to decide, and ask with the question dialog before building: a word the screen does not show, an addition nobody asked for, a new key. Plain wording that mirrors the screen needs no question.

## While building

- Prefer what a registration can declare. A list built by hand is for a shape the declared options cannot express; its names are checked through its tests, as `.claude/rules/tests.md` says.
- A new kind of option needs a second screen that sets it, or its reason written beside it: `docs/DECISIONS.md` has the rule, and `OptionsOfOneDeclarationTests` holds it.
- A test first, over a fake view model with the game's own member names and texts, marked with the game type it stands for: each row's spoken line, the disabled reasons, what Space does.
- The screen says what the sighted screen shows, in the screen's order, the distinguishing word first.
- A row that can do nothing says why.

## Afterwards

- Raise the count in `KnownScreensCatalogTests`, and name the screen in the comment above its family file's class.
- `PLAYING.md` gets what is different on this screen: its own keys, its steps, and what cannot be undone.
- `docs/FIELD-TESTS.md` gets an item for it, under the place where the screen is reached.
