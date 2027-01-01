# The engine under our screens

For whoever builds the plan of round 179, `docs/PLAN-ROUND-179.md`: how Darkvision's way is made here, where it is read, what each screen's parts are, and the traps that the trials showed. State: nothing of it is built.

One rule stands over all of it. Where Darkvision has a screen or a key like ours, its behavior is taken as it is, also where ours seems better. A better idea is put to the owner after they have heard Darkvision's. What this page says of Darkvision was read in its source at commit 8a4385c of 2026-12-14; where page and source disagree, the source is right. What it says of the game was read in the game's code, v1.5.7.

The builds go on the branch `refactor/screens`. It begins at `refactor/key-table`, whose build lies in the game's folder, with `main` merged in. So that branch's open check of every key (A44) comes with build 1.

## Where Darkvision answers a question

Its text at that commit is kept on the development machine, outside of git. A session that does not find it asks the owner before anything is downloaded.

- Whose a key is: FocusMode, and InputManager with InputCategory in its folder Input. Which keys there are: RegisterInput in ModuleMain.
- What a screen is, and how screens lie over each other: Screen and ScreenManager.
- What each key does, the search, and what is watched between two keys: GraphNavigator. The core beside it is the folder Graph.
- Rows ready made, with what they say after a press: GraphNodes, ItemNodes. Tables: GraphSheet. Kinds of rows and the order of what is said: ControlTypes.
- The page of details: TooltipScreen. The list of offers: ChoiceSubmenuScreen. A question: MessageModalScreen. An amount: CounterWindowScreen. A text field: ModTextEntryScreen.
- Twins of our screens: VendorScreen, InventoryScreen, LootScreen, GroupChangerScreen for the party, CraftRecipeScreen for the smithy, CharacterInfoScreen, JournalScreen, EncyclopediaScreen, DialogueScreen, BookEventScreen for an event on the road, CharGenScreen on WizardScreen, SaveLoadScreen, SettingsScreen, ModSettingsScreen, and InGameScreen for the panels of the map.

## What is taken, and under which license

The engine goes into a folder `Graph` under `src/BannerlordAccess/Narration`, as pure code. The lines are those of the source.

- ControlId, 65 lines: who a row is. As it is.
- GraphTypes, 293: what a row says and can do, and what the engine keeps.
- GraphBuilder, 471: parts, groups and rows are declared here. Two rows of one identity throw there; ours get a further mark.
- KeyGraph, 688: every move, and finding the row again after a change. Two catches without a log line have to go.
- GraphAnnouncer, 218: says what was newly entered, from the outside in. Three static hooks become things that are handed in. It compares two texts by the computer's language, and has to compare them plainly.
- TypeAheadSearch, 313, and TextUtil, 57: the search, and letters without their accents. The search's first lines name a folder of another person's computer, which must not come along.
- Their tests, 54 in four files, come along.
- From Grimdark, which has the same core in another language, two mends. Where the first row of a list vanishes, the next row of that list has the focus, without the screen having to ask for it. Home and End on a group in a tree stay in their part. Also its print of a screen as it is read, row by row, for the tests, and 18 tests that Darkvision does not have.
- GraphNavigator is bound to its game at every turn. Ours is written new after it, method by method, and says so in its first lines.
- All of it: nullable on, comments by our rules, each file on a list of `NarrationInOrderTests`, and each file's first lines say where it comes from and that it was changed.

The licenses, read on the projects' own pages on 2027-01-01:

- Darkvision, zlib: "Copyright (c) 2026 Bradley Renshaw".
- Grimdark, zlib: "Copyright (c) 2026 Austin Hicks". Read at commit e624780d.
- Factorio Access, MIT: "Copyright (c) 2024 Crimso". Read at commit ae32e2ac.
- The Oxygen Not Included mod, where the search comes from, MIT: "Copyright (c) 2026 Rashad Naqeeb".
- ControlId, GraphBuilder and KeyGraph name one more mod as their origin, by permission: Tanglebeep. It names no license: not in its repository's field, in none of its 182 own text files, in none of its 174 commits.
- Tanglebeep is by Grimdark's maker, but for one commit to its build scripts and documents. Its files say that they were ported from key-graph.lua and menu.lua of Factorio Access, where every change of those two is by the same person.
- So Grimdark settles it: there that maker publishes the same logic under zlib, in their own name. The three files were held against Grimdark's method by method. Of 67 methods and constructors 62 are the same inside, in the same order.
- Three are done another way there: an Equals of a single line, StopLanding with three arguments, and SelectedNodeInStop, which has no step for a screen's own landing hint, LandHere. Two are not there: Delete and Drag in KeyGraph. What is not there we write ourselves.
- `THIRD-PARTY-NOTICES.md` gets an entry for each of the four, and a release's license folder the texts.

## Whose the keyboard is

One place answers it once in a frame, and everything else asks that place. There are five answers:

1. **The mod's**: a screen, a menu over the map, a question, a notice or one of the mod's own screens is in front.
2. **The field's**: a text field has the keyboard, or a key is being chosen.
3. **The map's**, with nothing over it: the game's and the mod's side by side, by today's tables.
4. **The scene's**, a fight too: the same.
5. **Given back** by Ctrl plus Shift plus A: the game's. Of the mod's keys only those that hold anywhere go on. It is not remembered: each start begins with the mod's. In a scene the filter keeps the A of this chord from the game.

What counts as in front:

- What `NarrationCoordinator` has at the front of its navigation stack, where its `TimeKeysReach` is decided.
- An overlay, a companion and the name markers of a scene never count. They are there while the player walks. Two exceptions: the story notice while it is shown, which is a question, and the event log while it is open in full.
- The tournament's lobby is in front. A board, the deployment before a battle, and the orders' list that moves troops in a fight belong to the scene. There only the mod's own keys are kept from the game, as today, since the game's move the camera or the player. On the deployment `TakesScreenKeys` does that, or Enter on Ready would open the event log again. Its rows are walked with the new keys, like every list.
- A screen without a declaration is the game's, with every key, until build 5.

In the first case the filter tells the game of no key of the keyboard, but for what is handed on:

- The keyboard is every code of the game's `InputKey` below 222. The mouse and the gamepad lie from there on and are not touched. The claim goes by these codes and not by the mod's own names: 18 keys have no name in `src/BannerlordAccess/Abstractions/Key.cs`, and the game deletes the chosen save on one of them, Delete. Delete, Backslash and Insert get names there.
- **Shift and Ctrl are told as they are held.** Alone they do nothing on a screen, and five screens ask for them in every frame, for five and for the whole stack, with the mouse too: the inventory, the party, a barter on the map and in a scene, and choosing troops.
- **One claim for the whole keyboard** takes the place of the claims for single chords. The part of the mod that answers the keys renews it in each frame, and it lapses after three frames like every claim (`src/BannerlordAccess/Services/KeyClaims.cs`). So a mod that stops gives the keyboard back by itself.
- **The claim says ahead which presses pass**, from what stands then: whether a search is on, a page is open, a menu waits. The game's own turn in a frame comes before the mod's (`Module.OnApplicationTick`), and it reads 1, 2 and 3 there. Its layers note a key's going down at the start of a frame (`ScreenManager.EarlyUpdate`).
- So three things change in `KeyClaims`, each with a test. What a turn of the mod's sets counts from the next `NextFrame` on; today it counts at once. A press that was decided since the last `NextFrame` is not given back by it. And Ctrl can be hidden, as said below.
- **A press keeps its owner** from when the key goes down until it is up, also where the screen changes meanwhile. So an Enter that ended a trade does nothing on the map behind it. The mod has to call `Keep` for every press it acts on, as today.
- The exceptions of today have nothing left to do here: the list of keys that are never taken, `KeyMode.WaitRow`, and the screens whose Enter is the game's own. They go. `TakesScreenKeys` stays for the deployment alone.
- The condition "Off equals today" of `docs/INPUT-SYSTEM.md` goes on for the map and for scenes. For screens this section takes its place.

**What the mod hands on to the game**, as a whole press: down, held and up.

- Escape, where the mod has no use for it. The mod has one while a search is on, on a page of details, on a list of offers, on its own screens and in a question. Otherwise the game closes its screen by itself.
- Three declarations stay as they are for Escape: the two with `ScreenDescriptor.Escape`, an offer of marriage and a child's education, where the game's own Escape does something that cannot be taken back or the map is deaf to it, and the barter in a scene with `KeepsEscapeFromTheScene`, where the talk under it would open the game's menu.
- Ctrl with a letter: the letter, as if Ctrl was up, since on the map no screen opens while Ctrl is down, and the party screen does not close. A chord of the mod's own comes first: Ctrl plus O, Ctrl plus F11.
- For that the filter says that Ctrl is up for as long as that letter's press lasts, the frame of its release included: the party screen asks for both there. It works that out as the game asks. The map asks for Ctrl before the letter, so a letter that is down and not decided yet is decided before Ctrl is answered.
- In the smithy and on the appearance screen the game asks for Ctrl itself, to copy and to paste. There it is told, by a mark of the screen.
- 1, 2 and 3 in a menu where time runs (`GameTimeKeys`). Space is never handed on: it explains.
- Alt, the tilde, and the function keys that the mod does not have, such as F5.

**A text field.** While one has the keyboard the mod claims nothing, decided ahead like the rest. Whether one has it is asked as the game asks: a text box with the focus on any layer, as `src/BannerlordAccess/Abstractions/Adapters/TextCaretAdapter.cs` reads it. The game's letters come past the filter, but its Backspace and its arrows do not, so under a claim a field could be typed into and not mended. Which key leaves a field without closing its screen is read for each field first.

The mod's console is a field of the mod's own, with the keys of its own table (`HasItsOwnKeys`): nothing of it goes to the game.

**Where the filter is not in its place**, `src/BannerlordAccess/Services/KeyFilterKeeper.cs` finds it out. Then an empty layer of the mod's goes in front, in the manner of `src/BannerlordAccess/Hooks/GameModalHost.cs`: the game gives the keys to one focused layer alone. It is another layer than the one under the mod's options. That one pauses the game, takes the mouse, refuses while something loads, and stands under the game's questions. This one does none of that and stands over them.

- It can read, act through the mod's own presses, and hand on Escape. An Escape that went down under our layer still counts for the screen as it comes up, because every layer that can have the keyboard notes which keys went down. But only where the keyboard is given back by `TryLoseFocus`: `TrySetFocus` makes the screen forget them.
- It cannot hand on what the game reads as a key goes down: 1, 2 and 3, a screen's letter on the map, copy and paste. For the time and for the screens the mod presses the game's own button, also for Ctrl with a letter, since nothing hides the Ctrl then. Copy and paste are not there.
- It is taken away before a screen of the mod's own opens, and put back after that one has closed. The host of those screens takes every layer above its own for a question of the game, and refuses.
- It does not stop a read that asks no layer. One is known: Backspace in the encyclopedia goes back a page there (`EncyclopediaData.OnTick`). So the offers have no key on that screen then.
- It silences the gamepad with the keyboard. A screen that loses the keyboard forgets its text box.
- Where this fails too, the mod says so at the start, the arrows read, and nothing acts.

The line of settings.txt that switches the filter off means the second way then.

## A declaration becomes parts, regions and rows

A screen stays a declaration: `ScreenDescriptor.cs`, with its rows from `ListSource.cs` and `PanelRow.cs`. 86 are declared. They are not written anew as code that builds a graph. One class turns a declaration into what the engine takes.

- **A row's text is cut into pieces**: its name, its values, and what stands behind them. Today `PanelRow.Text` is one text, made at 152 places in 40 files. The name is what the search sees, and the kind is said behind it. This is the largest single work of build 1. It goes file by file: where a row has only its one text, all of it is the name.
- **A heading becomes a region.** Ctrl with Down goes to its first row, its name is said on the way in, and it is no row any more. `RowMarks.Heading` and `RowMarks.SectionStart` mark it today.
- **A part** is a new mark: the start of a part, with its name. That is no row either.
- **The screen's own text** is the first row of the first part: what `AnnounceProperties` and `AnnounceBody` read, but for the title, which is the screen's name. So it is in a menu, a question and an event.
- **The screen's numbers**, which `ScreenSummary` reads today, are a part before the buttons, named "Summary".
- **The tabs** are a part of their own where the game has tabs. Today five declarations have tabs, and know only how to go to the next one. Each has to say the names of all its tabs, which one is chosen, and how one is chosen.
- **The buttons of the screen** are the last part, also where Done only closes: what the screen shows is a row. `DoneButton` declares Done at 16 places. The others, such as Reset, are declared like it, with the game's word and its reason where it is greyed out.
- **A submenu goes.** What Right opened in the place of the list is the next part, named after the row that was chosen, or a group that opens under its row.
- **Enter on a text does nothing, but in a talk.** There Enter on the line goes on where there is no answer to choose, from build 1 on. Without that no talk would get past its first line, since the game no longer hears Enter or Space.

**The game's Enter had a job on 36 declarations** (`SuppressEnterActivation`). 16 of them have a Done. The other 20 need a row or a button for it in build 1, and what the game's Enter does there is read first: the talk (two), the appearance, the campaign's options (two), the start of a campaign, the character page and its choice of a perk, the clan, the kingdom, the quests, the saved games, a menu, a dialog, the event log, the choice of an heir, the party's popups, the management of a town with its list of governors, and the leaderboard.

### What becomes of each member of a declaration

- **Where the rows come from stays**: ListPropertyName, CustomListSource, PopupListSource, CustomGridSource for the board, AddedRow, ItemHiddenProperty, ItemActivateMethod, ItemActivateToggleProperty, ItemFocusMethod, ChildViewModelProperties. ItemIdentity and `PanelRow.Identity` say who a row is.
- **Pieces of the row**: ItemTextProperty is the name. ItemTextExtraParts and ItemKindWord are values. ItemSelectedProperty is "selected". ItemDisabledProperty, ItemEnabledProperty and ItemDisabledDetailProperty are "disabled" with its reason. ItemFlagSuffixes, ItemPictures and `PanelRow.Details` are the further pieces behind them: Darkvision has a place for a short hint there.
- **The part "Details of ..."**: ItemDetailProperties and ItemDetailList.
- **The page of details**: ItemInspect, one line a row, with the row's further pieces first. ItemEncyclopediaMethod, ItemEncyclopediaLink and ItemEncyclopediaLinkProperty are its last link, and an offer.
- **Offers of Backspace**: ItemAlternateAction, and a row's Alternate and PutBack. A row's Stock says how many there are to move.
- **Buttons of the last part**: DoneButton, BulkMoves, ActivateMethod, and a row that is marked as the window's main one. CompanionListEntries are rows of the list they stand in front of.
- **What happened**: AnnounceLead, WhatHappened of a `ListSource`, ActivateForResult, PopupOutcome, ItemActivateAnnounceProperties, ActivateAnnounceScreenProperties, PopupConfirmedAnnouncement, PopupCanceledAnnouncement, PopupClosedText with PopupClosedRow, SessionClosedAnnouncement. One sentence, said only where neither the row nor the landing tells it. Darkvision does so too, as when somebody left its party. AnnounceCurrentAfterActivate goes: the row's new state is always said.
- **Popups stay screens over the screen**, with a text, a list and buttons: the three members whose names begin with ActivationPopup, AutoPopups, PopupOpensOnChangeOf, PopupFlagOnHost, PopupButton.
- **Tabs**: TabbedOptions, TabNextMethod, TabPreviousMethod, TabSwitch and TabAnnounce become the list of names with a way to choose. TabChangeProperty, TabShown and TabSound stay.
- **Beside a menu**: SidePanelOf is a part of its menu, and so is FurtherList. MapTurn is the last part, "Map": today's map keys work there, and Tab or Escape leaves it. All of this from build 1 on, or nobody could read the map from a siege's menu until build 4.
- **The name and its moment**: ScreenName, ScreenNameInside, Shows, IntroductionWaitsForContent, SpeaksOncePerFrame, RowToBeginAt, MutedMessageTextIds, ShownProperty, StandIns, StackPriority, YieldsToHigherPriority, PopContextOnActivate and CompanionName stay. ReannounceOnPropertyChange says which rows are live. ReannounceRestartsScreen and ReannounceRestartsList mean that the screen begins afresh.
- **Overlays stay as they are**: IsOverlay, and everything whose name begins with Overlay. They are no screens. The one that asks something is a question, with its text and its buttons as parts. OverlaySession is the list that one of them opens: the event log in full is a screen then, and the orders' list in a fight belongs to the scene.
- **Fields stay**: the three members whose names begin with TextEcho.
- **Keys that stay**: Escape, KeepsEscapeFromTheScene, GameTimeKeys, HasItsOwnKeys, TakesScreenKeys for the deployment, DigitItemActivation for a talk. AdjustMagnitudes means that Ctrl makes the step larger. For the encyclopedia until build 3: Search, OnOpenMethod, EscapeClearsWhileProperty, BackCompanionName, BackMethod and BackEnabledProperty. There Escape goes back one page first, and closes where there is none.
- **Hints**: AttachHint, AttachHintParts and DynamicAttachHint go. Where one of them states a fact and no key, that becomes a row of the screen's own text.
- **They go**: SuppressEnterActivation, SuppressBareSpaceActivation, SuppressBareAlternateAction, SuppressTabFocusCycle, CtrlSpaceMovesTheStack, EnterPressesMainRow, RightActivatesItem, GoesOnWhenItsRowGoes, RereadWithoutHint, ScreenNameSpeech, AdjustRebuildsList, ActivateRebuildsList. The engine does by itself what the last ones asked for.
- **Of a row**: Activate, Adjust, Disabled, DisabledReason, Refusal, Focus, Item and Sound stay. Enter, which a few rows have for that key alone, is what Enter does there, before Activate. Text and Marks are spoken of above.

A test lists the members, so that none is forgotten: each is named by the class that turns a declaration into parts, or stands on the list of those that go.

## Landing and moving

- Up and Down go from row to row inside the part. At an end nothing is said, and you stay. Nothing goes round but Tab and the hits of a search.
- Left and Right: first the value of the row, then its neighbor in the same line, then opening and closing a group. In a table they go along the columns.
- Tab: the row that the part kept, else the chosen one, else the first. Filters stand before their list in the same part, so the first landing there is the chosen filter.
- As a screen opens: the first part, on the chosen row, else the first. The creation of a character begins on its page and not on its steps.
- After a change the row is found again in this order: a wish of the code itself, the same object, the same key, the next row of the same list, the one before it, the nearest that is left, the start. A number is no identity.
- In the list of a party the place counts and not the person: after a move you stand on the next one.
- A screen under another one keeps its place. A closed one begins afresh, but for a talk, an event and the log.
- Choosing does not move you: on a tab, a filter or a quest you hear "selected" and stay. Tab goes to what it shows. Two exceptions: a page of the encyclopedia, and a step of the creation.
- A part with details begins at its top when it is about another thing. Its name says what it is about: "Details of Bow".
- A part with nothing in it is not there. A list that a player looks for is there, and says in one row that it is empty.

## What is said

- On a move: the way from the outside in, without what you were in already, then the row. A container with the same name as its only row is said once.
- In the row, always: name, kind, value, "selected", "disabled" with the reason, further pieces, place. The pieces are joined by commas.
- The kinds: button, toggle, slider, combo box, radio button, tab, item, key binding. A plain text and a group have none; a group says "expanded" or "collapsed". A container says "list" or "table".
- One of several values is a combo box. Enter opens its values as a list, and Left and Right do not change it. A scale is a slider, and they do.
- The place, "3 of 12", is counted among the rows of the same container, where there is more than one and something is to be chosen. Texts have none: a talk, the log, a quest, a page of the encyclopedia. Nor has a table.
- A screen says its name whenever it comes to the front, also as a page over it closes. A page of details and a talk have no name.
- After a press: the row's new state alone, "Grain, 39", or else the row where you landed. Never both. What happened comes before it only where neither tells it.
- A changed value is said once. After Enter the screen is read anew before the row is watched again.
- A move cuts off what is being said. A landing, a screen's name and a piece that changed by itself wait for its end.
- The row in focus is watched in every frame. A piece that is declared live is said as it changes.
- No keys are told. The opening hints of 62 lines go, and with them the words "heading", "submenu" and "selector". A line that states a fact and no key stays.
- New words are said in English until their family is translated, as everywhere.
- Ours stays: what a row says of the game, and our way with a screen reader that cuts off speech while a key is held. Darkvision has nothing for that.

## What the keys answer

- Every key acts as it goes down, Enter too. Today our Enter acts as it comes up, because the event log of the game used to open by itself. With the whole keyboard claimed it cannot, and what `NarrationCoordinator` remembers between the two goes.
- Up, Down, Left, Right, Tab and Shift plus Tab, and Ctrl with Up and Down go on while they are held. No other key does.
- How long they wait and how fast they go on is what the player set in Windows for every key. Darkvision asks Windows for both, once, with SystemParametersInfo. Where Windows does not answer it waits 0.4 seconds and goes on every 0.06.
- At most one step in a frame, and only for a key that was pressed as it stands. Letting go of Shift while Tab is held is no Tab.
- So on a screen `src/BannerlordAccess/Input/HeldAction.cs` gets its two times from Windows. On the map and in scenes it keeps its own.
- Enter on a greyed-out row says its reason again. On a plain text it does nothing and says nothing.
- Shift plus Enter and Ctrl plus Enter act on rows that are a stack. Elsewhere they do nothing.
- The amount is not left to the keys that are held. The game's view models take it from two fields, IsFiveStackModifierActive and IsEntireStackModifierActive, which the five screens fill in every frame. The mod sets both in the same call, right before the game's method, for one, five and all, and for the offers of Backspace too. For a barter they are static, on `BarterItemVM`.
- Backspace: a single offer is done at once. Several open as a list, named after the row. None: nothing.
- Space and F1: "No details" where there are none. Delete: "Nothing to remove here". Backslash: "Nothing to pick up here".
- An offer that is refused says the game's reason.

## The search

- It takes letters, and a space once something is typed. What is typed is one text, without a limit of time. The same letter several times goes through all hits.
- Best first: a whole word at the start of the name, the start of the name, a whole word further on, the start of a word further on, a piece inside a word, the beginnings of several words. Within a rank the order of the list counts. Accents do not.
- Up and Down go through the hits and round. Home and End go to the first and the last.
- Escape: "Search cleared". Every other key of the mod's ends the search without a word and does its own work. So does a row that moved away by itself. The letter's own key is no key of the mod's: it must not end the search that its character feeds.
- Nothing fits: the letters with "no match". The search stays on.
- It looks in the part where you are, at the names alone.
- It rests in the first frame of a screen, while Ctrl or Alt is held, and on the map and in a scene, where letters are keys. Ours besides: while Insert or Caps Lock is held, since that is a command to a screen reader.

The letters are those of the player's keyboard layout. Darkvision gets them from its engine as text, and our game has them too: in each frame the engine hands the characters that were typed to `ScreenManager.Update`, and that hands them to every active layer, for the text boxes.

- A layer of the mod's own gets them there, without a patch: `ScreenLayer.Update` can be overridden. It takes neither the focus nor the mouse. That was concluded from the code and not tried.
- The list is the engine's own array, so it is copied in the call. Of it the mod takes what the game's text box takes, and of that only letters and the space.
- They come past the filter. So whose a press is says nothing of its character: a key that opened a screen and is still held would type into the search. A character counts only while no key is down that went down before the search could take letters.
- To be measured: whether a character comes in the frame in which its key goes down, whether a held key repeats, and what comes with Ctrl, with Alt and with the right Alt, which writes signs on many keyboards.
- `src/BannerlordAccess/Input/SearchTyping.cs` knows A to Z alone. It goes with build 3, where the encyclopedia's own search is laid out.

## Details, offers, amounts and questions

- **A page of details** lies over the screen, one row for each line of the game's card or hint. Headings in it are regions. Links come last, each a button. A page opened from a page lies over it, and Escape takes the top one away.
- The page has to come as lines. Today `ItemInspect`, which 25 declarations set, gives one text. `PanelLine`, made for notices, has the shape.
- An item's page is the card that the mouse shows, by the owner's word of round 168. What is worn in that place is a further part of the page.
- **An amount**: "Grain: 12 of 40". Left and Right by one, with Ctrl by ten. Enter does it, Escape leaves it.
- **A question**: its text is a part, and each of its buttons is a part, in the order of the screen. Escape is the button that says no, or the only one. The mod presses the button through the game's own method, and the game hears no key.

## The parts of each screen

The names in quotation marks are ours where the screen has no word of its own. The order is that of the rule: who it is about, what there is in short, the long lists, the sum and the buttons.

### Build 1

- **A trade**: "Goods of Poros", the filters and then the goods. "Your items", the same. "Worn by Bryn": who is dressed, the set, the 12 places. "The deal": what it comes to, the gold of both sides, the load with its limit, then Done, Reset, "Take all", "Give all". Enter moves one. Backspace: five, all, some, put on, lock, slaughter, the page of the encyclopedia.
- **The inventory from the map**: the persons. The numbers of the chosen one. What is worn. The load and the gold. Your items with their filters. What is thrown away, last. Enter puts on or uses, and where neither is possible it opens the offers.
- The four answers of round 168 go in here: the slaughter that is marked first, the worn thing beside the item's card with signed numbers, a weapon's further uses, and the card of the mouse. `docs/DECISIONS-SCREENS.md` and `docs/DECISIONS-KEYS.md` have them. U is no key any more, so the mark is an offer of Backspace.
- **The clan**: "Clan", with leader, tier and renown. The four tabs. The list of the chosen tab, with a region for each of its groups. The details of the chosen row, with its buttons. Done.
- **Every other screen** gets what its declaration gives by itself, in this order: its own text, the tabs, the list with its headings as regions, the details, the panels beside it, "Summary", the buttons, and "Map" where a menu can turn to it.
- **A talk** is its line and the answers below it. Enter on the line goes on where there is nothing to choose, and 1 to 9 choose an answer.

### Build 2

- **A barter**: "The offer", how it looks to them, "Auto Offer", and what lies on the table from both sides. Then the things of the other one and yours, each with a region for each group. Then the buttons.
- **The party**: from the map your troops and prisoners first, then the numbers with "Upgrade Troops" and "Recruit Prisoners", then who was let go, then the buttons. After a battle the other side comes first. Enter moves one to the other side. Backspace: the upgrades, each by its name and cost, five, all, some, Talk, lock.
- **Its two popups**: a row for each troop that is ready. Enter does it for one. Where two ways are open, it opens them as a list.
- **Recruiting**: the volunteers with a region for each notable, the chosen ones, what it costs, the buttons. Enter takes, and on a chosen one gives back.
- **Choosing troops, an army, a vote, a fief to give**: the text where there is one, the list, the chosen ones, the cost, the buttons.

### Build 3

- **The kingdom**: who it is about, the five tabs, the list downward, the details of the chosen row with its buttons, Done.
- **Your character**: the heroes, the level and the points, the attributes, the skills, the details of the skill you were on with a region for its perks, role and traits, the buttons.
- **The quests**: the list with the active and the old ones as regions, and the quest that is chosen: its title, its log.
- **The encyclopedia**: the search and the list with its filters, and the page. Escape on a page that a link opened goes back one page first.
- **The smithy**: the tabs, orders and free work, the pieces, the numbers of the weapon, the smith and the materials with "need 2, have 5", and Forge as a row.
- **The saved games**: one table with a region for each campaign. Enter chooses, and the buttons load and delete. Delete does it from the row.
- **The options**: the tabs, the page with its headings as groups, the buttons. The mod's own options are built the same way.
- **A new character**: the steps, the page with its text and its choices, the details of the chosen one, Back and Next. **The looks**: the tabs, the rows, the buttons.

### Build 4

- **The map**: no row has the focus at first. Tab enters the first panel: the notices, the army, your numbers, a button for each screen. Behind the last one, or with Escape, you hear "Map".
- **The menu of a town**: its text with the options, the people, the parties, the numbers, and the map.
- **A notice**: Enter opens it, Delete puts it away.
- **An event on the road**: the story, what the last choice brought, the choices, the confirm.
- **A talk**: one list. What was said, with your own answers and what they brought. The line that is being said, which has the focus without a word. Your answers below it. Nothing acts while the game hides the window, so that a held Enter does not run through lines that nobody heard.

### Build 5

It lays out no screen of its own. What it brings stands in the plan.

## In which order build 1 goes in

1. Round 169's step 6, its step 7 and the first half of its step 10, as `docs/PLAN-ROUND-169.md` describes them. That plan asked for the owner's check in the game after each. By the approved plan they are heard with the whole build.
2. The engine's files and their tests, as pure code that nothing uses yet, with the notices.
3. A test that counts how often one press of a key makes the list, pinned at what it is today. And `tools/dev/compare-speech.py` twice over the same code: whether it says the same both times is still open there.
4. `ListNavigator` on top of the engine, with today's gap, today's place above the first row and today's headings as rows. Every spoken line is the same.
5. The keyboard. First a table is pinned: for every declaration and every code of the game's keyboard, whether the game is told of it. It comes from a frame of the mod's own reading of the keys, since a chord is claimed only as the mod asks for it (`KeyReader`), under the modes that `ModRoot` sets. Then the one claim goes in and hands on whatever today's screens leave to the game. The table is the same afterwards, and so nothing acts or sounds differently.
6. The rows are cut into pieces, file by file, and every line still has to be the same to the letter.
7. The comparison learns its loose way: every name, number and reason, and every word of state such as "selected", "worn" or "locked", whatever their order, and what was added.
8. The parts with the tabs and the buttons, what each key answers, the order of what is said, the pages and lists, the search. The gap and the place above the first row go here. So do the keys H, U, Period, Slash, Ctrl plus Space and Ctrl plus M on a screen, each in the step that gives its work another place. In the same way a key of the game's leaves what is handed on in the commit that gives its work a place. That commit changes the pinned table by those lines alone, written by hand first.
9. The trade, the inventory and the clan in full.
10. The pages and checks that hold today's way: `.claude/rules/screens.md`, `.claude/rules/input.md`, the skill `add-screen`, `docs/INPUT-SYSTEM.md`, the decisions, the guide, the catalog of keys, the field tests, and the check start's own two, `src/BannerlordAccess/Narration/OptionsCheck.cs` and `src/BannerlordAccess/Narration/ConsoleCheck.cs`, with the lines that `tools/smoke-start.ps1` looks for.

Each of these is one commit or several that stand by themselves. In between, the branch may sound half done. The owner gets only the whole. A check start of its own after step 5 and after step 8 shows that the filter holds and that the claim lapses as it should; afterwards the build that the owner plays is put back.

A test that holds a line of today gets its new line written by hand, from this page, before the code says it. What came out is never pasted in.

## What proves it

- A test over every declaration and every key: the mod acted or the press was handed on, never both, and never neither without a word where the plan names one. Each screen has a name, a row and a way out. What the game's own keys do there, by `src/BannerlordAccess/Services/GameKeyReads.cs`, can be reached by a row, by Escape or with Ctrl.
- Every declaration that left Enter to the game has a row or a button for it.
- The comparison of what is said, over the whole suite.
- A frame without a key stays within its limit (`ModRootIdleFrameTests`).
- Each new rule is broken once on purpose, in a scratch clone.

## Traps that the trials and the reading showed

- What is asked in a frame without a key must not take a picture of the list. In the trial a frame in a siege's menu took 23,855 bytes, where 18,760 are allowed. Darkvision builds its whole screen in every sixth frame only, and watches the one row in between.
- Which rows start a part is told in one reading for the whole list. Asked row by row, the list was made anew for each.
- One press of Down makes a long list 18 times over today. The aim is twice: once to move, and once more to read the row after the game was told where the cursor is. It was not measured yet.
- A move tells the game where the cursor is, and then the row is read a second time. A part's name that was said on entering has to be kept over that second reading.
- A picture of the list lives for one move. It is thrown away once the game was told, so that nothing old is ever read.
- The game cancels a trade as Escape comes up, not as it goes down. An Escape that only ended a search must be the mod's until it is up, or the trade is lost with it.
- Where the engine notes the keys within a frame (`PreTick`) cannot be read. So the claim has to stand before a screen's first frame is over, and has to outlive the frame in which a screen closes.
- In the trial the engine's builder, three of its moves and its memory of places carried our cursor. Its announcer and its search were only built and tested by its own tests.
- The trial did not run the comparison of speech. Tests that pass do not prove that every line is the same.
- The board keeps `GridNavigator`. It is no screen with rows.

## Ideas that wait until the owner has heard Darkvision's way

Each is another mod's, or ours from before, and each departs from Darkvision. They are put to the owner after build 1, and not built before.

- At the end of a list the row is said again, so that a player hears that the key was taken. Darkvision is silent there. Grimdark and Factorio Access say it again.
- Home and End go to the ends of a row of numbers as well. In Darkvision they do nothing there.
- A tab opens as you come onto it, without Enter, as in Grimdark.
- Digits count in the search, as in Grimdark, for names that hold a number.
- The details in two lengths: the short one at once, and the whole page on the same key again.
