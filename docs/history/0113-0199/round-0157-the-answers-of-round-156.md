# Round 157: the answers of round 156

Started 2026-12-21, finished 2026-12-21. State: finished.

## The owner's notes

The owner's answers to the two questions that ended round 156, given in the assistant's words.

1. Q97, Shift, Ctrl or Alt alone on a key of the game's: before a choice, the owner asks for a deeper look, to be sure there is no other way around the game's action acting whenever that key is held for a key of the mod's.
2. Q98: a key of the mod's that a new key of the game's would meet is named in the question, and has no key on Enter. Kept, by the owner's word.
3. Q97, after the deeper look: allowed, with a warning. The question names the mod's keys held with that Shift or Ctrl where the game reads the key, and the other side's as the way around.

## What the deeper look found

Read from the game's code, v1.5.7:

- Three of the game's keys that can move start on a modifier alone: Zoom on Left Shift and Show Indicators on Left Alt in a scene, and Fast Move on Left Shift on the map. The inventory's Switch Alternative, on Left Alt, is a key that never moves.
- All three are read as held, and only change what is seen: the camera's zoom and the free camera's speed, the name markers, the map camera's speed. With the defaults, Shift held for a key of the mod's zooms the camera for that moment, and nothing else.
- A pressed action acts in the frame its key goes down. On a modifier alone, that is before the key of a chord goes down, so nothing can know yet that a chord follows.
- The game asks about a modifier for one of its keys with the same question as for every other read of it, through `Input.InputManager`, which the mod's filter stands in for. The filter cannot hide a modifier from one action alone, and the game reads Shift and Ctrl for choices of its own: `docs/KEYS.md` has four.

Read from the mod's code: its Shift and its Ctrl are either side's, and no key of the mod's uses Alt. A key of the game's is one side only, so a game action on Left Shift does not act with Right Shift.

The ways weighed:

1. The other side: with a game action on Left Shift, Right Shift with the mod's keys leaves it alone. It works today.
2. Hiding the modifier from the game while a chord of the mod's is held. The game owns the press from its first frame; a held action would stop when the chord's key goes down, and a pressed one has already acted. Partial, and against the filter's rule that a press keeps its owner.
3. Holding a lone modifier back from the game for a moment. Every action on it comes late, the game's own reads of Shift and Ctrl go wrong in that moment, and a slow chord still sets the action off.
4. A patch on the game's reading of its keys, so that an action on a modifier alone acts when the modifier comes up with no key joined. The only full way for a pressed action; the action then comes as late as the key is held, and it is a patch on the game's input, the last resort.
5. Refusing Shift and Ctrl alone on the game's rows, and allowing Alt alone, which no key of the mod's uses. Simple, and a departure from the game's own options.
6. Allowing them, as now, with a question that names the mod's keys that use that modifier where the action works, and the other side as the way around.

## What was decided

- Q97: the sixth way. A Shift or a Ctrl alone is asked first, and Alt alone holds at once, since no key of the mod's uses Alt. Both answers are in `docs/DECISIONS.md`.
- The check of where the mod's keys meet the game's gains a third kind of meeting, so the log at the start names a key of the game's moved onto a Shift or a Ctrl as well. The game's zoom and the map camera's speed, on Left Shift from the start, are among the catalog's known meetings, with why.
- The mod's own rows ask nothing more: a key of the mod's with Shift where the game has an action on Left Shift is what every Shift key of the mod's already is with the zoom.

## What was done

- The record was opened with the answers, and Q98's went into the decisions: 1000dc1.
- What the deeper look at Q97 found, put to the owner with the ways weighed: a07002f.
- Q97's answer: on the Controls tab, a Shift or a Ctrl alone for a key of the game's asks first. The question names the mod's keys held with it where the game reads that key, and the other side's as the way around; Alt alone holds at once. The check of where the mod's keys meet the game's has a third kind of meeting for it, so the log at the main menu names such a key too. The manual, A38, the decisions, the open questions, the input plan and a fact of the game's in `docs/KEYS.md` came with it. a67f714.
- The status and this record: the round's last commit.

## What was verified, and how

Verified on the development machine:

- Of the 25 new or rewritten tests, 20 failed before the code. The other five, three on Alt alone and two on the Shift a key starts on, passed before it and failed in the breaks. The list of the catalog's known meetings failed before the code too.
- Breaks on purpose in a scratch clone, each rule broken alone: 18, each caught.
- The whole suite before each commit: 6369 tests at the round's start, then 6393.
- Check starts on the build of a67f714: the main menu, no warning, and the game closed by itself each time; the console's check passed; the options check read 47 keys of the mod's and 91 of the game's on the Controls tab. With the game's keys read live, the log named no meeting of the mod's keys with the game's beyond the catalog's own.
- The owner's two logs were copied aside before the check starts and were unchanged after them.
- Before the push, every commit not yet pushed was built and tested by itself, the commits were compared, and the privacy scan ran.

Not verified:

- Nothing of the round has been heard in the game: A38 awaits the owner.

## Measurements

- The breaks: a build of 5.5 to 6.3 seconds and tests of 6.7 to 7.6 seconds each, over 19 runs.

## Left open

- Round 155's answers are built in a round of their own: `docs/DECISIONS.md` marks them "To build".
