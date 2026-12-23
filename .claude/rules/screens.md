---
paths:
  - "src/BannerlordAccess/Narration/**"
  - "tests/BannerlordAccess.Tests/Narration/**"
---

# Rules for screens and what they say

`docs/CODE-MAP.md` says how a screen is added and leads from a symptom to a file. The skill `add-screen` has the steps.

## What is spoken

- Narration mirrors what a sighted player sees on that screen. A word the screen does not show, a number it does not show, or an addition nobody asked for is put to the owner with the question dialog before it ships.
- Read the screen's prefab as well as its view model. A view model says what could be shown; the prefab under the game's `GUI\Prefabs` folders says what is.
- Never cache what the game says. Read it again on every call: for a player who trusts speech, an old answer is worse than none.
- The distinguishing word comes first. No long dash in spoken text: a screen reader says "dash".
- Words that name a key name it by its place, `{Period} reads details.` A screen's hint then says it as the player's keyboard has it, and other words go through `KeyNames.In`. For a key that a player can change it is a `KeySentence`. `tests/BannerlordAccess.Tests/Repository/KeysInWordsTests.cs` holds it.
- A game label and its value are joined with `Services/LabelValue.cs`, never by hand.
- A row that does nothing on Space says why. A disabled row says the game's own reason.

## What the game's view models do

- Verify every member name against the decompiled game before using it. A name a registration declares is checked by the contract test. A name read inside a hand-built list is checked through the screen's tests: they run the builder over fakes that each name the game type they stand for, and `FakeContractTests` holds every fake to its type.
- The game's property setters fire the typed change events only, never the plain one. A change of a bool arrives on the bool event and nowhere else.
- A property named like a text is often a label that is always set, shown or hidden by a separate flag, with the value in another property. Find out what a property holds before speaking it.
- A method's name does not say what it does: one named "affirmative" did not close its notice. Read its body. Never guess a method to dismiss an unknown popup: a guess could accept something.
- A constructor's default can be wrong for the control at hand: the face generator's pickers said they were not discrete.
- A layer the game tears down without releasing its movie leaves a dead screen on the stack. Every screen on the stack carries a probe that says whether it is alive.

## Keys on a screen

Before a screen gets a key, read `docs/KEYS.md`: Enter, Escape, Tab, Space, Q and E are the game's on many screens, and a key the game also reads acts twice.

## Every failure is logged

A catch block logs through the log service with enough to find the place. A read that fails says so once and hands back a default; it never throws into the game.

Check word of this file: lantern.
