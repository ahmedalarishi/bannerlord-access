# The input system: the plan as it stands

The mod's keys have become many, and each key table names its keys in its code. The owner asked for an input system: keys that can be changed, a key of the game's in place of one of the mod's and the other way round, keys kept from the game in a mode such as a fight, and keyboards that are not QWERTY. The plan was approved in round 146 and is built in stages. This is its present form; the reasons are in the rounds named in brackets.

What the game does with each key is `docs/KEYS.md`. The rules for a key table are `.claude/rules/input.md`.

## The decision

1. **One catalog of actions.** Each thing a player can do is one entry: an id, the place it works in, its name and explanation, its default chords, how it is read, and whose it is. A key table names no key; it asks whether an action was pressed. The pattern is the options' catalog, `Narration/ModOptions.cs`. [146]
2. **Keys are bound by position**, as the game binds its own. What follows the keyboard's layout is a key's spoken name. [146]
3. **The mod never changes the game's own bindings.** A player moves a key of the game's on the game's own screen, which the mod makes speak. The game's options screen saves every binding, so a binding changed for a while would land in the player's file. [146]
4. **A key is kept from the game by one filter**, put in front of the one object the game asks for every key, and driven by what the catalog declares. A patch for each case stays for the smithy only. [146]
5. **A mode is declared**: a named set of actions that is live, with the keys it takes from the game while it is on. The fight mode is the first. [146]
6. **Each key that is taken from the game is put to the owner first.** [122, 146]

## The stages, and where each stands

After stage one the stages do not depend on each other, with one exception: the fight mode needs the stage that keeps a key from the game. The owner chooses which comes next.

### Stage one: every key gets a name

State: being built in round 146, on a branch of its own. It is a refactor and changes no key.

- A chord is a key with the modifiers that must be held. It has one written form and one spoken form.
- The reader answers "went down", "came up" and "held" for an action. The rule for modifiers stands there alone: of the actions of one place on one key, the chord with the most held modifiers wins, and a chord marked exact wants no other modifier.
- The key enumeration and the input seam move to `Abstractions`, the seam's adapter to `Abstractions/Adapters`. The catalog, the bindings and the reader stand in `Services`, because the options screen and the hint builders come before `Input` in the folders' order.
- The key tables stay in `Input`. The gesture tests of `tests/BannerlordAccess.Tests/Input` pass unchanged: that is the proof that nothing moved.
- The manual's key reference is held to the catalog, key and modifier.

### Stage two: keys you can change

State: not started.

- A Controls tab on the mod's options screen, a row for each action by place. Enter, then the new key; Escape cancels.
- A clash is said before it holds: with another key of the mod's in the same place, and with a key of the game's there.
- A row puts one key back, and one puts all back.
- The changes are kept in a file of their own beside the settings, and only what differs from the default.
- Every spoken hint takes a key's name from the bindings. In round 146, 157 lines in 42 files held a spoken text that names a key, by a count with a pattern.
- Fixed at first, so nobody locks themselves out: the arrows, Enter, Space, Escape and Tab on a list, and the options screen's own keys.

### Stage three: the game's own keys

State: not started.

- The mod's lines about keys of the game's follow the game's own bindings.
- The game's key binding tab is made to speak. Today it says "Not narrated yet".
- So "a game key in place of a mod key" is two moves: the game's key on the game's tab, the mod's action on the Controls tab.
- At the start and after each change, every chord of the mod's that the game binds in the same place is written to the log and said on the Controls tab.

### Stage four: keeping a key from the game

State: not started. A critical review weighed eight ways against the game's code in round 146, and this one came out of it.

- The filter stands in front of the object the game asks for every key. For a press that the mod owns it tells the game "not pressed". Everything else passes through.
- What the mod owns comes from the catalog: an action is declared as the mod's alone or as shared with the game, for its place and its mode.
- Where moving a key is simpler than taking it, the key is moved.
- The filter asks for no key itself. It is asked only where the game already asks, and looks into one fixed list for each question.
- Outside its reach: letters typed into a text field, whatever the engine reads beneath the game's managed code, and another mod that asks Windows directly.

Its safeguards are conditions, not extras:

- **Off equals today.** Switched off, failed, or not in place after a game update: every key acts as it does without the filter, and the mod says so once.
- **A press has one owner** from when the key goes down until it is up. A mode that changes while a key is held, or a Ctrl let go before its letter, leaves no half key with the game. The game's cheer keeps an edge of its own on a held key, so this is needed.
- **A claim on a key lapses by itself.** The part of the mod that acts on the key renews the claim in every frame. If that part stops, the game has the key back within a few frames. This is the guard against a dead key.
- **Some keys are never taken**: Escape, Shift, Ctrl and Alt, the mouse, and the way to the mod's options.
- **A fault inside the filter** makes it pass everything through from then on, logged once and said once.
- **The mod's own keys are read beneath the filter.**
- **The check start** looks for the filter's line in the log, and a test holds the game's names the filter relies on.

Its own steps: first the filter as a probe that takes nothing, behind a switch under Diagnostics; then its first real use.

For whoever builds it:

- The filter is written into the private field of the game's static input class that holds the input manager. It never goes through that class's own start method, which resets more than the manager. It is installed in one small method that alone names the filter's type, under its own catch. The game's interface for the manager has 37 members.
- Who owns a press, the claims and their lapse, and the keys that are never taken are one pure class with offline tests. The filter's read path holds fixed arrays only.
- `Hooks/KeyPressTiming.cs` and `Hooks/OrderPanelNarrator.cs` read the game's static input themselves. Behind a filter they would see what the game sees, so they move to the seam.

### Stage five: modes, the fight mode first

State: not started. It needs stage four.

- The mod's fight keys have no mode today: they act in every scene. The fight mode gives them one.
- It switches on by itself when the game marks the scene as a fight, and off when the mark goes. A key switches it by hand as well: Ctrl plus tilde, or a key near it. The tilde alone stays the game's. A short word says each change.
- While it is on, J, K, L, I and H are the fight's alone. While it is off, those letters are the game's alone. The numpad fights in both.

### Stage six: other keyboards

State: not started.

- A key is said as the player's keyboard has it, with words for signs. The key above Tab is the same key on every layout.

## What awaits the owner's word, by stage

Asked when the stage comes, with the question dialog:

- Stage two: which keys stay fixed, and whether an action may have two keys.
- Stage four: the name of its switch and whether it starts on. Then each key: Ctrl plus O and the game's cheer; Enter and the event log, which the game's own option "Enable Event Log" can also switch off; whether the smithy's patch moves into the filter.
- Stage five: the words at each change, which marks of the game switch the mode on, how long a switch by hand holds, and whether the mode takes the five letters or all panel keys. Another key than Ctrl plus tilde is proposed only if a run shows that something else answers to it.

## What only a run can settle

- Stage four, by its probe: in which order the game's steps of a frame read the keys; whether the filter stays in place from the start through a load and a scene; how many key reads a frame has and what the filter costs.
- Stage five: the game's marks through a battle, an arena round, a brawl, a hideout and a tournament. The log has a line for it since round 146: "Scene mode:", at a scene's start with the scene's name, and at each change with the mode before. And whether anything beneath the game's managed code answers to the tilde with Ctrl or Alt held, such as a console.
- Stage six: a key's code and its name on another layout. Not settled by reading: whether the game's engine reads a key by its position there.
