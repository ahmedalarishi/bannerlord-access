---
paths:
  - "docs/*.md"
  - "README.md"
  - "PLAYING.md"
  - "CLAUDE.md"
  - ".claude/**"
---

# Rules for documents

## How to write here

The project's documents are written for a screen reader as well as for the eye. So:

- Headings, short lists, short sentences, the point first.
- No tables. No long dashes. No line over 600 characters: a search returns whole lines.
- No control character. One arrives when an edit goes through a shell and a backslash with the letter after it is taken for an escape; nobody sees it, and a screen reader does not speak it. A test names the line.
- A file or folder named in backticks has to exist; a test checks it.

## One purpose each, and one home for each fact

- `docs/STATUS.md`: where things stand. Replaced at the end of a round, never added to. It counts what awaits a test and holds no list by round: `tools/dev/field-tests-by-round.py` makes one.
- `docs/FIELD-TESTS.md`: what awaits a test in the game, by where the player is. Its first lines name its six other files, one for each kind of place. An item ends with its rounds in square brackets.
- `docs/LOG-WATCH.md`: what every log is read for.
- `docs/OPEN-QUESTIONS.md`: what awaits the owner's word.
- `docs/DECISIONS.md`: what the owner has ruled. `docs/DECISIONS-SCREENS.md`: its part for the game's screens. `docs/DECISIONS-KEYS.md`: for keys.
- `docs/DECIDED-AGAINST.md`: what was measured or tried, and decided against.
- `docs/BACKLOG.md`: what could be built.
- `docs/BACKLOG-SCREENS.md`: its part for the game's screens. `docs/BACKLOG-LANGUAGES.md`: for the languages. `docs/BACKLOG-CODE.md`: for the code.
- `docs/KEYS.md`: what the game does with each key.
- `docs/SOUND-ENGINE.md`: the sound plan as it stands.
- `docs/INPUT-SYSTEM.md`: the input plan as it stands.
- `docs/CODE-MAP.md`: where to look in the code. `docs/CODE-MAP-KEYS.md`: its part for keys. `docs/CODE-MAP-SCENES.md`: for scenes and sounds.
- `docs/BUILDING.md`: building, testing, deploying, for a person. Its parts: `docs/BUILDING-PRIVACY.md`, `docs/BUILDING-RELEASE.md`.
- `PLAYING.md`: the player's manual. `README.md`: the front page.

A fact stands in one of them, and the others point to it. A procedure that a person also performs stands in the build guide, and its skill points there.

## Sizes

A document's size follows from its use, and a test holds the limits: 5,000 characters and 45 lines for the status, 20,000 characters for the others the owner reads (the field-test files, open questions), 40,000 for the rest, 4,000 for a rule file. `CLAUDE.md` with the status stays under 200 lines. The manual has one for each section, 3,000.

A document that has outgrown its limit is split by purpose. A tracked item is never trimmed to make room.

## What must not be lost, and what must not be written

- An item leaves the field tests only when the owner confirms it or a log shows it. Nothing is verified by silence.
- An item's short name, such as "S4", stands for one item in all the documents together. A test holds it.
- An open question leaves when it is answered, and its answer goes into the decisions.
- The owner's notes go into the repository in the assistant's own words, one or two lines an item. Never pasted or quoted.
- Nothing about the owner as a person, about how they play, or about this machine. No clock times of play sessions.
- A private value is never written. Say what kind of thing it is and where it stands.

## The manual

`PLAYING.md` is for players. With a feature go in: its keys, a step that is unlike other screens, a warning of what cannot be undone. What the mod says by itself at that moment stays out, and so does how it works. It talks as a friend would, tells a thing once, and goes the way the game goes: menus, the character, the gameplay, then settings, help and keys.

It names a file or a folder of the mod's as the code does. `tests/BannerlordAccess.Tests/Repository/ManualTests.cs` holds that for Troubleshooting.

Check word of this file: ledger.
