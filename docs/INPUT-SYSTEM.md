# The input system: the plan as it stands

The mod's keys had become many, and each key table named its keys in its code. The owner asked for an input system: keys that can be changed, a key of the game's in place of one of the mod's and the other way round, keys kept from the game in a mode such as a fight, and keyboards that are not QWERTY. The plan was approved in round 146 and is built in stages. This is its present form; the reasons are in the rounds named in brackets.

What the game does with each key is `docs/KEYS.md`. The rules for a key table are `.claude/rules/input.md`.

## The decision

1. **One catalog of actions.** Each thing a player can do is one entry: an id, the place it works in, its name and explanation, its default chords, how it is read, and whose it is. A key table names no key; it asks whether an action was pressed. The pattern is the options' catalog, `Narration/ModOptions.cs`. [146]
2. **Keys are bound by position**, as the game binds its own. What follows the keyboard's layout is a key's spoken name. [146]
3. **The mod changes a key of the game's only at the player's choice**, on the Controls tab, and as the game's own Keybindings tab does it: in place, and kept in the game's own key file. A binding changed for a while, as for a mode, would land in the player's file, so the mod never does that. [146, 156]
4. **A key is kept from the game by one filter**, put in front of the one object the game asks for every key, and driven by what the catalog declares. A patch for each case stays for the smithy only. [146]
5. **A mode is declared**: a chord of the catalog names the mode in which its key is the mod's alone. No other list says which keys a mode has. The combat mode is the first. [146, 148]
6. **Each key that is taken from the game is put to the owner first.** [122, 146]

## The stages, and where each stands

After stage one the stages do not depend on each other, with one exception: the combat mode needs the stage that keeps a key from the game. The owner chooses which comes next. Stages four and five are built, in round 148. Keys that can be changed, stage two, were chosen before them and then set behind them. With stage six, other keyboards, all six are built. [147, 148, 164]

### Stage one: every key gets a name

State: done. Built in round 146 on a branch of its own, checked by the owner in the game, and merged into `main` in round 147. It is a refactor and changes no key. The keys that the check did not reach are A17 of `docs/FIELD-TESTS.md`.

- **The catalog**, `Services/KeyActions.cs`, has a class for each of the manual's eight places, such as `Services/SceneActions.cs`. The seventh, the mod's console, came in round 149. Its key is the engine's own and no entry of the catalog: `Services/EngineConsoleWatch.cs` notices it. The eighth, a text field of the game's, came in round 150: its keys are the game's, and the mod reads them to say what they did.
- **A chord**, `Services/KeyChord.cs`, is a key with the modifiers that must be held. It is written "Ctrl+Shift+F11" and said "Ctrl plus Shift plus F11", in the words of `Services/KeyNames.cs`.
- **The bindings**, `Services/KeyBindings.cs`, say which chords an action has now. So far they are the ones it starts with. Of the actions that can be live at once on one key, a press is for the one with the most held modifiers, and Ctrl goes before Shift. That is worked out there once. A chord marked exact wants no other modifier: F11 alone is one.
- **The reader**, `Services/KeyReader.cs`, answers "went down", "came up" and "held" for an action, and refuses a question that the action's entry does not name. A key that comes up is told whatever is held, since a hand lets go of two keys in either order. A key that is held gives way to no other action: a scene's arrows turn the view, and Ctrl with them is an action of its own.
- The key enumeration and the input seam stand in `Abstractions`, the seam's adapter in `Abstractions/Adapters`. The catalog, the bindings and the reader stand in `Services`, because the options screen and the hint builders come before `Input` in the folders' order.
- The key tables stay in `Input` and name no key. Most declare what their actions do in one list, `Input/FirstPressed.cs`, with a second step for a key that goes on while it is held (`Input/HeldAction.cs`). The letters typed into the encyclopedia's search are no actions: `Input/SearchTyping.cs`.
- The proof that nothing moved: the gesture tests of `tests/BannerlordAccess.Tests/Input` were written before the tables changed, and pass as they were. They press every key the mod can read at every table, alone and with Shift, Ctrl and both. Only the file that makes the tables for them changed, `tests/BannerlordAccess.Tests/Input/KeyTables.cs`: a table is handed a reader now. The test of two keys in one frame became stricter after that, with Shift, Ctrl and both held as well, and it passes on the tables of before too.
- The manual's key reference is held to the catalog, key and modifier.
- **Alt was left out**, though the plan named it. No key of the mod's uses it. F11 alone would have to refuse it, and today the sound check runs with Alt held too. It comes with stage two.

### Stage two: keys you can change

State: built in round 153. A key moved on the tab and put back is confirmed in the game; what is not heard yet is A28, A30 and A31 of `docs/FIELD-TESTS.md`. The owner's answers of round 153 are in `docs/DECISIONS-KEYS.md`.

Built, the groundwork:

- **A slot** is what a row of the tab holds: an action's keys, and a second slot where it has keys of its own in a mode (`Services/KeySlot.cs`). A slot has one key or none. Only what differs from the default is kept (`Services/KeyChoices.cs`).
- **One check judges a choice** (`Services/KeyChoiceRules.cs`). It refuses a key that is never taken from the game, Escape, Shift, Ctrl, Alt and F11, and a key that a fixed action answers there. It names the actions that would lose their key, and the game's keys that the choice takes where its action works.
- **The bindings and the filter's claims are made anew** when a choice changes (`Services/KeyBindings.cs`, `Services/KeyClaims.cs`). A press that goes on keeps its owner until it is up.
- **A place says whether its keys can change** (`Services/KeyPlace.cs`). Those of anywhere, the smithy, the campaign map and a scene can; those of menus and screens, the hearing quiz, the console and a text box stay.
- **A chosen key is asked only where its action works.** The smithy's key for the main row is asked only on a screen that has one. While a player types, a chosen key without Ctrl rests and is typed (`Services/KeyModes.cs`).
- **The new keys**: F10, and the numpad's plus, minus, star, slash and period, each with its name.

Built, the Controls tab:

- **The tab** is the fifth of the mod's options screen, after Speech (`Narration/ControlsTab.cs`). Its rows come from the catalog, under a heading for each place and mode, so a new key of a place whose keys can change has its row without a line there. A row reads the action and its key, or "no key".
- **Enter or Space waits for the new key** (`Services/KeyCapture.cs`), which counts when every key is up again. Every key table of the mod rests meanwhile. Escape cancels, and the screen stays open.
- **A clash is said before it holds**, and Enter or Escape decides: with another action of the mod's, which then has no key; with a key the game reads there, by the game's own name for its action, which the game then loses there (`Services/GameKeyNames.cs`). Where the game's texts have no name for it, the name in the game's code stands, and the log says so once.
- **Backspace puts a row's key back**, with the same question where another action has it now. "Put all keys back" asks first.
- **The keys are kept in keys.txt** beside the settings file, only what differs (`Services/KeyFile.cs`). At the start its lines are judged together; a line the mod cannot use is passed over, logged, and said once.
- **Every hint that names a key a player can change names the player's** (`Services/KeySentence.cs`). A sentence stays as written while none of its keys has a choice.
- **The combat mode's on and off row left the options screen.** Ctrl plus Tilde still switches it. The filter's own off switch is the line CombatMode=false of the settings file.
- **Alt stays out.** Left Alt is the game's Show Indicators in a scene, and on many keyboards Right Alt comes with Ctrl. The backlog keeps it. What goes before what is told by the modifiers' values, which a third one breaks: a comment in `Services/KeyChord.cs` marks the place.

### Stage three: the game's own keys

State: built in round 156, and not heard in the game yet: field tests A32 to A37 and F28.

- Done: the catalog's entries for keys of the game's read the game's binding at each question, through `Abstractions/IGameKeyBindings.cs`. A key the player moved in the game's options is answered where it now is. The order panel's key is read at each frame.
- Done: as the main menu comes up, the log says which key the game binds to Drop Weapon, and where the mod's keys meet the game's beyond the catalog's own (`Services/GameKeyClashes.cs`). The check start prints both.
- Done: the Controls tab names a key of the game's by the game's own name for it, read from the game's texts at each question, as the game's options screen reads it. The check start's line gives that name too.
- Built in round 156: a spoken line that names a key of the game's names the one the game binds now, in the words of its options (`Services/TheGamesKeys.cs`): the order panel's keys, its cards' and its sets', and Space in a wait. Such words stand as written while each key has its default (`Services/KeySentence.cs`), and are left out where the action has no key.
- Built in round 156: the game's own keys on the Controls tab, after the mod's, as the game's own key binding tab lists them for the keyboard, in its groups and words (`Abstractions/IGameKeyOptions.cs`, read by `Abstractions/Adapters/GameKeyBindings.cs`). A key the game's text has no name for is said by the mod's name, and a sign alone by its word.
- A new key is judged by `Services/GameKeyChoiceRules.cs`. Shift or Ctrl held refuses it, as the game's keys take no notice of them. A key of the same group is swapped, as the game's tab swaps it, and the swapped key's new key is judged too. Where the game would read the key, a key of the mod's that would take the press or answer with the game is named, and has no key on Enter; one that is fixed refuses the choice. Only what the catalog does not already know counts: the defaults meet as before.
- The game changes and keeps the key, as its tab does on Done: the key's keyboard key in place, and its key file written in its next frame. Where it takes the key and not the swap, the first is put back. While the game's own options screen is open, no key of the game's changes: its Done writes back every key it shows.
- Backspace and "Put all keys back" put back the keyboard's defaults. A controller's keys are never touched.
- The check start counts the game's rows, and reads the first with its group's name and its explanation. Where the row's name, the group's name or the explanation is empty, the start fails. It reads the first row alone: a later key of the game's without an explanation is not seen, and Period on such a row says only the key it starts with.

### Stage four: keeping a key from the game

State: built in round 148, and confirmed in round 149: by the log of the owner's session it stood in its place from the start to the end, through loads, towns, battles and a raid on a hideout. A critical review weighed eight ways against the game's code in round 146, and this one came out of it.

- **The filter**, `Abstractions/Adapters/FilteredInputManager.cs`, stands in front of the object the game asks for every key. For a press that the mod owns it tells the game "not pressed". Everything else passes through. `Abstractions/Adapters/GameKeyboardFilter.cs` puts it there and takes it out.
- **The claims**, `Services/KeyClaims.cs`, say whose a press is.
- **What the mod owns comes from the catalog.** A chord that names a mode is the mod's alone in it: `TakenIn` for a key that acts outside the mode too, beside the game, and `OnlyIn` for one that is the game's alone there. `Services/KeyModes.cs` knows which modes are on.
- **The question is the claim.** A key table asks for an action in every frame in which it acts on it. `Services/KeyReader.cs` renews the claim with that question, so a table that stops asking gives the key back without a word.
- **A press that must not act twice** (rounds 158 and 162). An action that may never act together with the game is asked for with `KeyReader.WentDownAlone`, whatever key a player gives it. It takes a press that is kept from the game, until the key is up (`KeyClaims.Keep`), and one with which the game does nothing where the action works. Any other press is left to the game.
- **What the game does with a key there** is told by the table in `Services/GameKeyReads.cs`, on the keys the game has at that moment. `KeyReader.ActsAlone` judges the same before a press, so that such an action is offered and named only where it would act. The turn from a menu to the map is the first. [162]
- **The keeper**, `Services/KeyFilterKeeper.cs`, puts the filter in with the first frame, watches that the game asks it, and tells the modes whether a key can be kept at all.
- Where moving a key is simpler than taking it, the key is moved.
- The filter asks for no key for the game's sake. It is asked only where the game already asks, and looks into one fixed list for each question. Beside that it looks once a frame whether a claimed key that is down is up again, and at Shift and Ctrl where a claim names one.
- Outside its reach: letters typed into a text field, whatever the engine reads beneath the game's managed code, and another mod that asks Windows directly.

What it costs, measured on the development machine at the main menu, in two starts: a question takes 0.026 and 0.025 microseconds with it, and 0.019 and 0.027 without. So the difference is no larger than the scatter of the measure itself. The game asked 33 and 32 questions in a frame there, 75 at most, over about 4000 frames each time. The log writes both for every session, and the questions of each scene apart. [148]

In the owner's first session with it the game asked 404 to 586 questions a frame in scenes, 682 at most, and 77 to 334 outside them, 430 at most, at 0.025 microseconds a question. So in the busiest frame all of them took 17 microseconds, of about 20,000 that a frame there lasts. [149]

Its safeguards are conditions, not extras:

- **Off equals today.** Switched off, failed, or not in place after a game update: every key acts as it does without the filter, and the mod says so once.
- **A press has one owner** from when the key goes down until it is up. A mode that changes while a key is held, or a Ctrl let go before its letter, leaves no half key with the game. The game's cheer keeps an edge of its own on a held key, so this is needed. A key that goes down again in the very next frame is a press of its own. The frame in which it comes up is still the first press's, also where the key goes down again within it. [158]
- **A claim on a key lapses by itself.** The part of the mod that acts on the key renews the claim in every frame. If that part stops, the game has the key back after three frames. This is the guard against a dead key.
- **Some keys are never taken**: Escape, Shift, Ctrl and Alt, the mouse, and the way to the mod's options.
- **A fault inside the filter** makes it pass everything through from then on, logged once and said once.
- **The mod's own keys are read beneath the filter.** No file but the seam's adapters reads the game's keyboard, and a test holds that.
- **The check start** looks for the filter's line in the log, and a test holds the game's names the filter relies on.

The plan had a step before the first use: the filter alone, as a probe that takes nothing. By the owner's word both came in one build, and the filter measures itself there. [148]

For whoever changes it:

- The filter is written into the private field of the game's static input class that holds the input manager. It never goes through that class's own start method, which resets more than the manager. The game's interface for the manager has 37 members.
- The place is not fought for. Where another mod stands there, or a new version of the game asks elsewhere, the keeper finds that the game does not ask the filter. Then the modes are not available, and the log names what stands there.
- The order in which a frame's steps read the keys is set beneath the game's managed code and cannot be read. Nothing may rest on it: that is why a claim reaches into the next frames.
- What a log shows of it: a press of Space that takes a menu of the map away does not also start or stop time. In the logs of rounds 156 and 157 four such presses can be checked by a later line about time, and none of the four had. [160]

### Stage five: modes, the combat mode first

State: built in round 148, and confirmed by the owner in the game in round 149, but for its switch by hand, which was mended then and awaits them (F17 of `docs/FIELD-TESTS-SCENES.md`), and its off switch in settings.txt (F20).

- **Its keys** are declared in `Services/SceneActions.cs`. J, K, L, I and H are the fight's alone while it is on, and the game's alone while it is off. P and B are the mod's alone while it is on, and act for both while it is off. The numpad fights in both. Ctrl plus Tilde switches it, and is the mod's alone wherever a scene has the keys; the tilde alone stays the game's. The switch is read as a key that is held, and its table finds the press in that: the engine hides the moment the tilde goes down with the left Ctrl. [148, 149]
- **When it is on** is `Services/CombatMode.cs`. It goes by the game's mark of the scene: on in a battle, a tournament and a duel, and in stealth, where the game fights without another mark. In the fights that have no mark, the training field and a quest's duel in an arena, it is on from end to end; `Services/SceneKind.cs` tells those scenes. A talk, a barter and a scene that is only watched leave it as it was. The deployment before a battle is no fight yet. It takes each change of the mark as the game makes it, since two can fall into one frame.
- **By hand** it holds until a fight begins or ends, or the scene does. A discovered ambush is a fight that begins. Between a tournament's rounds the game keeps its mark, so there a switch by hand goes on holding.
- **What is said**: "Combat mode on." and "Combat mode off.", once at each change, and only when the scene has the keys. Where no key can be kept from the game, it says so once a session.
- **After a fall** the fight's keys say that you are down, where the mod has them for itself: the game would say nothing to them.
- **Switched off in settings.txt** there is neither mode nor filter.
- In the game's photo mode it rests, since that mode has keys of its own, H and B among them.
- **A screen can take keys too.** While a screen is shown whose declaration says so, the keys of every screen that the catalog marks for the screen mode are the mod's alone. The deployment screen takes Enter, by the owner's word (round 150): the game opened its event log on the release of the Enter that began the battle. So do the settlement panel and the encounter panel since round 158, the owner's answer to Q56. The same line in settings.txt and the same filter hold it.
- **The kingdom screen and the clan screen take Enter for the row** since round 162, and the quests screen and the town management screen with its list of governors since round 163, by the owner's word: the game closes them with it. Where the filter is not in place or is switched off, these four leave the key to the game, as one press would press the row and close the screen. Over the popups of the first two Enter stays the game's Done.
- **A text field takes Home and End** (round 151, the owner's answer to Q79). Their chords name no mode that comes and goes, as the combat mode's own switch does: the text field's keys are asked for only while a field has the keyboard, and the question is the claim, so only then does the game not see them. The mod puts the cursor at an end itself.
- **An option of a menu that waits takes Space** (round 158, the owner's word). The game reads Space there as its time key, so one press chose the option and paused time or ran it. While a row of such a menu, or of the panel beside it, has the focus, the mode `KeyMode.WaitRow` keeps Space from the game. On the menu's own text the mode is off and Space is the game's. `NarrationCoordinator.TimeKeysReach` decides it, in one place. The same off switch in settings.txt holds it: with it Space does both, and the mod says what time does after the option's words.
- **The turn from a menu to the map's keys** (round 158, the owner's word; in every menu since round 159, on Ctrl plus M since round 162). The game reads M nowhere there, so the turn needs no filter. Where there is one, its key is the mod's alone, as a key a player chose is: a player can move a key of the game's onto it. It is asked for in every menu of the map, also in captivity's, which offers no turn, and the question is the claim. So a chosen key that the game reads does nothing of the game's in the menu that follows either.
- **While the player is turned** the coordinator's `MapKeysReach` answers `TurnedTo`. From that one answer follow the map's tables, whose Space it is, and the notices' key. Its `TimeKeysReach` answers `Alone` where the menu waits, and `TimeStands` where it does not (round 159): the game takes none of its time keys there, and `Input/MapTimeHotkeys.cs` says so.
- **A story notice takes every key of the screens and of the map** (round 158). The game reads none for it, so none has to be kept from the game. The coordinator says who has the keyboard: its `MapKeysReach`, `TimeKeysReach` and `HasFocusedNavigation` count the notice in. `Input/NavigationHotkeys.cs` answers for all of these keys in one place, before every other key but Enter and Ctrl plus O, with `ScreenRefusals.AStoryNoticeIsUp`. It takes them from the catalog, so a new one is covered by itself. F1 to F4 go on reading.
- **Where the notice has buttons, the same table goes to them** (round 159, the owner's word). Its first lines are the arrows, Home, End, Period, Space and Escape, and a key's first line answers it. On a notice that waits for no button the coordinator lets them rest like the others. Enter, Space and Escape act as they come up, on the notice they went down on: the screens behind read the same releases (`Narration/NarrationCoordinator.StoryNotices.cs`).
- **Escape on a screen of the game's that declares one of the mod's** (round 160, the owner's word, asked for each screen). The filter never takes Escape. So a patch passes over the game's own methods that hear it, in the one frame in which it comes up: the screen names them in `ScreenDescriptor.Escape`, and `Hooks/HarmonyPatches/OwnKeysPatch.cs` puts each on by itself. The mod acts from that call and from nowhere else. So where a method is missing the key stays the game's, and never does both.
- **Its press is noted first in the frame**, apart from the key tables, whose first line that answers spends the frame. The key acts as it comes up, and only where it went down on the same screen, with no story notice over it. A press that nobody noted would do nothing at all, since the release is kept from the game.
- **Where it opens the game's menu**, as on an offer of marriage, the mod makes the map's own call: the map is deaf to Escape while a view over it has the keyboard. The menu takes the keyboard, and hands it back to the view as it closes. No question of the mod's can stand over a screen of the game's: `Narration/KeyQuestion.cs` rests every table, the claims lapse, and the game's own Enter acts on the screen.

### Stage six: other keyboards

State: built in round 164, and not heard in the game yet.

- A key is said as the player's keyboard has it: a letter by its capital, a sign by its word. The key above Tab is the same key on every layout, "Tilde" on a US keyboard and "circumflex" on a German one. [146, 164]
- **The rule** is `Services/LayoutKeyNames.cs`, and it knows nothing of Windows. A digit stays a digit where the key has it at all, with Shift on a French keyboard. A keyboard of another script, such as a Russian one, has the Latin letters printed beside its own, and keeps the words of a US keyboard. So does a key that writes nothing the mod has a word for. Tests hold the rule to seventeen layouts, and on a US one every key keeps its word to the letter.
- **The seam** is `Abstractions/IKeyboardLayout.cs`. `Abstractions/Adapters/WindowsKeyboardLayout.cs` asks Windows at every name, since a player can change the layout while the game runs, for the layout of the window in front where that is the game's. What the answers mean is `Services/KeyboardTableReader.cs`, held by tests to the tables of keyboards that no developer here has. A waiting accent must not be taken from what the player types, so the layout's tables are asked first.
- **Every name of a key** comes from `Services/KeyNames.cs`. The words of a US keyboard are `Services/UsKeyNames.cs`. Words about a key that no player can change name it by its place, `{Slash} searches`. A screen's hint and an option's explanation put the word in by themselves, other words go through `KeyNames.In`, and a test refuses a string that names such a key by hand. Words about a key that a player can change are a `Services/KeySentence.cs`: as written while the keyboard has the manual's keys there, else each key is said.
- **What is written down keeps the places**: keys.txt, and the log, which says at the main menu which keys have another word, or that no layout is set.
- The game's own keys on the Controls tab keep the game's words, which on another layout are often not the sign on the key: Q116.

## What awaits the owner's word, by stage

Asked when the stage comes, with the question dialog:

- Stage three: answered in round 156. A new key is kept in the game's own file, a key of the same group is swapped after a question, and putting back touches keyboard keys only: `docs/DECISIONS-KEYS.md`. Of two choices made while building, Q97 and Q98 are answered in round 157: the decisions.
- Stage four, each further key that the mod would take. Ctrl plus O is taken since round 155, so the game's taunt wheel opens with a plain O only. Enter is taken on the screens named above. Still to ask: Enter elsewhere on the map, where the event log opens with it, which the game's own option "Enable Event Log" can also switch off; and whether the smithy's patch and the barter's, which share their question (`Hooks/HarmonyPatches/ModsEnter.cs`), move into the filter. For both the filter alone would not do: the player can switch it off.
- Stage five: another key than Ctrl plus Tilde, and only if F17 fails again. The engine has a hotkey of its own on it, for which no effect was found. The rest was asked and answered in round 148: `docs/DECISIONS-KEYS.md`.
- Stage six: whose word a row of the game's own keys has on a keyboard that is not a US one, the keyboard's or the game's: Q116 of `docs/OPEN-QUESTIONS.md`.

## What only a run can settle

- Stage five: the game's marks through a tournament and a prison break. The log has a line for it since round 146: "Scene mode:", at a scene's start with the scene's name, and at each change with the mode before. A battle, an arena's round, a raid on a hideout and the training field went as the code says, by the log of round 149.
- Stage six: whether the layout asked is the one of the game's window, whether a change with Windows plus Space is followed while the game runs, and whether a waiting accent survives a key's name. The game does read a key by its place: `docs/KEYS.md`.
