using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Declarative description of how one screen narrates. Registering a descriptor is all it
    /// takes to make a new screen speak — no per-screen hook code. Property names are resolved
    /// by reflection against the live ViewModel so this type stays free of game references.
    /// Two shapes are supported: list screens (menus) and popup screens (body text + one action).
    /// </summary>
    public sealed class ScreenDescriptor
    {
        public ScreenDescriptor(string screenName)
        {
            ScreenName = screenName;
        }

        /// <summary>Spoken name announced when the screen appears, e.g. "Main menu".</summary>
        public string ScreenName { get; }

        /// <summary>
        /// Other declarations for some of what this view model shows (round 149): the game has
        /// one dialog for every text it asks for, and the mod's console is one of its uses. Each
        /// is asked as the screen comes up. The first that holds takes the place of this one for
        /// as long as the screen is up.
        /// </summary>
        public (Func<object, LogService, bool> Holds, ScreenDescriptor Descriptor)[]? StandIns { get; set; }

        /// <summary>
        /// The screen has a key table of its own (round 149, the mod's console): no key of a
        /// screen works on it. A letter that is typed there is a letter, and the arrows and
        /// Enter mean what that table says. The keys that work anywhere go on.
        /// </summary>
        public bool HasItsOwnKeys { get; set; }

        /// <summary>
        /// While the screen is shown, the keys of every screen that the catalog marks for it
        /// are the mod's alone, kept from the game by the filter in front of its keys: Enter
        /// (round 150, the owner's choice for the deployment screen, where the game opened its
        /// event log on the release of the Enter that began the battle; round 158, for the panels
        /// beside a menu). On a side panel it holds while the panel has the keys. Where the filter
        /// is not in place, or the player switched the modes off, the game sees the keys as before.
        /// Together with <see cref="SuppressEnterActivation"/>, for a screen that the game closes
        /// with Enter: the row in focus has the key where it can be kept from the game, and
        /// everywhere else Enter is the game's as before (round 162, the owner's choice for the
        /// kingdom and the clan screen).
        /// </summary>
        public bool TakesScreenKeys { get; set; }

        /// <summary>
        /// While the screen is open, Escape is its own and not the scene's underneath (round
        /// 155, the owner's word for a barter). In a scene the game switches the talk under a
        /// barter off, and the talk hears Escape all the same: it opens the pause menu first,
        /// the menu takes the keyboard, and the barter's own cancel never hears the key
        /// (MissionGauntletConversationView, ScreenManager and ScreenLayer, read from the
        /// game's code, v1.5.7). A patch on the scene's Escape asks for this.
        /// </summary>
        public bool KeepsEscapeFromTheScene { get; set; }

        /// <summary>
        /// What Escape does on the screen in the mod's hands, where the game's own Escape there
        /// does something that cannot be taken back, or another thing than the way back (round
        /// 160). Null on every other screen: Escape is the game's, and the mod only listens.
        /// </summary>
        internal ScreenEscape? Escape { get; set; }

        /// <summary>Name of the ViewModel property holding the navigable item list, e.g. "MenuOptions".</summary>
        public string? ListPropertyName { get; set; }

        /// <summary>Property on a list item that yields its spoken text, e.g. "NameText".</summary>
        public string? ItemTextProperty { get; set; }

        /// <summary>Optional bool property marking an item disabled, e.g. "IsDisabled".</summary>
        public string? ItemDisabledProperty { get; set; }

        /// <summary>
        /// Optional bool property with POSITIVE sense (item is disabled when it is false),
        /// e.g. "IsEnabled" on conversation answers and game-menu options.
        /// </summary>
        public string? ItemEnabledProperty { get; set; }

        /// <summary>Optional bool property marking an item hidden (skipped in navigation), e.g. "IsHidden".</summary>
        public string? ItemHiddenProperty { get; set; }

        /// <summary>
        /// Optional property (dotted paths and public fields supported) holding WHY an
        /// item is disabled — the tooltip a sighted player would hover for. Spoken as
        /// ", disabled: reason" when the item is disabled and the value is non-empty
        /// (e.g. GameMenuItemVM's "ItemHint.HintText").
        /// </summary>
        public string? ItemDisabledDetailProperty { get; set; }

        /// <summary>Parameterless method on a list item that activates it, e.g. "ExecuteAction".</summary>
        public string? ItemActivateMethod { get; set; }

        /// <summary>
        /// Bool property on a list item that activation flips (items whose selection is a
        /// property setter rather than a method, e.g. dialog selection elements).
        /// </summary>
        public string? ItemActivateToggleProperty { get; set; }

        /// <summary>
        /// Properties on the ViewModel holding child ViewModels whose own change events
        /// should also route here (e.g. the tutorial host's nine hint slots, which are
        /// created once and mutated in place).
        /// </summary>
        public IReadOnlyList<string> ChildViewModelProperties { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Labeled value parts appended to every item line, read live: ("cost", "ItemCost",
        /// skipWhenZero). A part whose value reads empty is skipped; skipWhenZero also
        /// drops "0" values (pending-transaction counts and similar).
        /// </summary>
        public (string Label, string Property, bool SkipWhenZero)[]? ItemTextExtraParts { get; set; }

        /// <summary>
        /// Boolean flags spoken as a trailing word while true, read live per item:
        /// ("IsBookmarked", "bookmarked") → ", bookmarked". A flag that reads false
        /// adds nothing.
        /// </summary>
        public (string Property, string Word)[]? ItemFlagSuffixes { get; set; }

        /// <summary>
        /// What each item is, read live from its property and said in a word of the mod's: the
        /// encyclopedia's search names a result's kind by its type in the game's code, and
        /// "NPCCharacter" was heard (round 150). A value without a word says nothing, logged once.
        /// </summary>
        public (string Property, Func<string, string?> Word)? ItemKindWord { get; set; }

        /// <summary>
        /// The pictures that the screen draws beside an item's words, each in a word or a few that
        /// go on behind them, read live: the markers of the quests beside a menu's option (round
        /// 164). An item without a picture adds nothing.
        /// </summary>
        public Func<object, LogService, IEnumerable<string>>? ItemPictures { get; set; }

        /// <summary>
        /// A search session's: the companion's flag under which the game's own Escape only clears
        /// the search (round 150). The encyclopedia's Escape clears its shown results, and with
        /// none shown it closes the whole encyclopedia (EncyclopediaData.OnTick, decompile-verified
        /// v1.5.7). An Escape that ends the session leads back to the page while the flag is up;
        /// with it down the session ends without a word, and what the game shows next says its
        /// own name. A flag that cannot be read leads back to the page.
        /// </summary>
        public string? EscapeClearsWhileProperty { get; set; }

        /// <summary>
        /// A search session's: the method of the companion that the game's own click on its
        /// search box calls, called as the mod's search opens (round 150). The encyclopedia's
        /// tells the game that its search was used, and a tutorial of the story waits for that
        /// (EncyclopediaSearchTutorial, read from the game's code, v1.5.7).
        /// </summary>
        public string? OnOpenMethod { get; set; }

        /// <summary>
        /// A re-read by the arrows leaves the hint out (round 150). The hint is said as the screen
        /// opens. The search's list is empty while nothing matches, and the arrows then say what
        /// was typed, as Up from the first result does: four letters without a match re-read the
        /// whole hint at each arrow, in a session's log.
        /// </summary>
        public bool RereadWithoutHint { get; set; }

        /// <summary>
        /// The search this screen opens, over its back companion (BackCompanionName), round 150.
        /// Slash opens it, and so does a row named by the search's own name, among the controls at
        /// the top of the list: the game shows its search box in the bar at the top of the screen.
        /// </summary>
        public ScreenDescriptor? Search { get; set; }

        /// <summary>
        /// Builds the navigable list for shapes the reflection factory can't express
        /// (nested lists such as recruitment's notables-with-troops). When set, it replaces
        /// the ListPropertyName-driven factory entirely; the source must re-query the
        /// ViewModel live on every call, per the never-cache rule.
        /// </summary>
        public Func<object, LogService, ListSource?>? CustomListSource { get; set; }

        /// <summary>
        /// Where the row under the cursor leaves the list, the cursor goes on to the row that took
        /// its place, and that row is said (round 158): the map's notices, which a key puts away
        /// and which can end by themselves. Without it the cursor waits in the gap for the next
        /// arrow, so that no key acts on a row nobody chose. The rows need identities
        /// (ListSource.Identities).
        /// </summary>
        public bool GoesOnWhenItsRowGoes { get; set; }

        /// <summary>
        /// What the screen shows now, by the game's own name for it, where one view model shows one
        /// thing after another in place: a game's menu and the next (round 163). The list under
        /// another name is another list, above which the cursor then stands (ListSource.WhichList),
        /// and a turn to the map ends with what it began in (MapTurn).
        /// </summary>
        public Func<object, LogService, string?>? Shows { get; set; }

        /// <summary>
        /// Who an item of ListPropertyName is, whatever place it stands at (ListSource.Identities,
        /// round 163), where the game fills the list anew while the player is on it. The cursor then
        /// follows its item, and takes no other one in its place for it.
        /// </summary>
        public Func<object, LogService, object?>? ItemIdentity { get; set; }

        /// <summary>
        /// The list of an embedded popup, built with the popup's view model and that of the
        /// screen under it (round 122: a choice in one of the smithy's popups changes the
        /// weapon of that screen, and the choice says how). In place of CustomListSource.
        /// </summary>
        public Func<object, object, LogService, ListSource?>? PopupListSource { get; set; }

        /// <summary>
        /// Builds a two-dimensional surface for the screen (round 78, the tavern board
        /// games): arrows move a cell cursor instead of a list, Space and Enter act on
        /// the cell, Period inspects with the ViewModel as the item, and Slash switches
        /// to the screen's control list (CustomListSource) and back when it has one.
        /// The delegates re-read the live game per call.
        /// </summary>
        public Func<object, LogService, GridSource?>? CustomGridSource { get; set; }

        /// <summary>Optional bool property marking an item as the current selection, spoken as ", selected".</summary>
        public string? ItemSelectedProperty { get; set; }

        /// <summary>
        /// String properties on a list item announced (in order) after activating it — e.g.
        /// a review row's full description on Space. Empty values skipped.
        /// </summary>
        public IReadOnlyList<string> ItemActivateAnnounceProperties { get; set; } = Array.Empty<string>();

        /// <summary>
        /// String properties on the ViewModel ITSELF announced after a successful item
        /// activation — the card popup's live ActionResult (what the current selection
        /// will do). Host-level counterpart of ItemActivateAnnounceProperties.
        /// </summary>
        public IReadOnlyList<string> ActivateAnnounceScreenProperties { get; set; } = Array.Empty<string>();

        /// <summary>
        /// After a successful item activation, if this property on the ViewModel holds a
        /// popup whose IsVisible reads true, a synthetic context opens over it — embedded
        /// popups (the clan screen's card selection) never load a movie of their own, so
        /// the universal hook cannot see them. The context lives on a visibility probe
        /// and pops the moment the game hides the popup (native Done or Escape).
        /// </summary>
        public string? ActivationPopupProperty { get; set; }

        /// <summary>How the activation popup narrates once open.</summary>
        public ScreenDescriptor? ActivationPopupDescriptor { get; set; }

        /// <summary>
        /// The bool property that marks the activation popup as showing (the clan card
        /// selection uses IsVisible, the perk chooser IsActive). Doubles as the pushed
        /// context's liveness probe.
        /// </summary>
        public string ActivationPopupVisibleProperty { get; set; } = "IsVisible";

        /// <summary>
        /// Embedded popups that appear WITHOUT our own item activation — the kingdom
        /// screen's election popup arrives from the game's decision queue (it can even be
        /// showing when the screen opens from a map notification), and its gift-fief popup
        /// opens from a game-driven flow. Each entry names the property holding the popup
        /// ViewModel and the bool that marks it showing: the popup's own, or this screen's where
        /// the popup's descriptor says so (PopupFlagOnHost). Visibility is checked at attach
        /// and on every routed property change of this screen's ViewModel, so a popup with a flag
        /// of its own has to be among ChildViewModelProperties; when it turns
        /// true, the same synthetic context the activation-popup mechanic uses is pushed,
        /// its liveness riding the visibility probe.
        /// </summary>
        public (string PopupProperty, string VisibleProperty, ScreenDescriptor Descriptor)[]? AutoPopups { get; set; }

        /// <summary>
        /// String properties read whenever the focused item is announced while it IS the
        /// current selection (browse or right after selecting) — mirrors detail text that
        /// stays visible on screen for the selected option. Requires ItemSelectedProperty.
        /// </summary>
        public IReadOnlyList<string> ItemDetailProperties { get; set; } = Array.Empty<string>();

        /// <summary>
        /// A list on the item whose entries the screen shows with it while it is the current
        /// selection, and the text of an entry (round 164): what a culture is good at and bad at,
        /// under what it is. Said behind ItemDetailProperties, each entry a sentence. Requires
        /// ItemSelectedProperty.
        /// </summary>
        public (string List, string Text)? ItemDetailList { get; set; }

        /// <summary>
        /// Property names that, when changed on the live ViewModel, re-announce the screen —
        /// for screens that swap content in place on one ViewModel (the narrative stage hosts
        /// every story step via RefreshMenu). Where the game sets several of them in one go, the
        /// screen declares SpeaksOncePerFrame too.
        /// </summary>
        public IReadOnlyList<string> ReannounceOnPropertyChange { get; set; } = Array.Empty<string>();

        /// <summary>
        /// The game sets the declared properties one after another inside one update of its own,
        /// each with its change event: at the first event the others still hold what they held
        /// before. A step of character creation was said with the question of the one before. So
        /// a declared change is only noted, and the screen or the overlay speaks at the frame's
        /// upkeep, once, when all of them are set. A screen says nothing where they hold by then
        /// what they held as it was said last: it is drawn once a frame, so nobody saw a change
        /// (round 164, the character sheet after each perk chosen for a companion).
        /// </summary>
        public bool SpeaksOncePerFrame { get; set; }

        /// <summary>
        /// A declared change swaps the WHOLE screen in place (v1.5.7's campaign start
        /// screen turns from choosing a start into the advanced option list on one
        /// ViewModel): the re-announcement speaks as at attach, usage hint included, and
        /// browsing restarts at the top instead of landing mid-list on an unrelated row.
        /// Requires ReannounceOnPropertyChange.
        /// </summary>
        public bool ReannounceRestartsScreen { get; set; }

        /// <summary>
        /// A declared change brings another list in the place of the last one (the steps of the
        /// story in character creation): browsing starts again before its first row, instead of
        /// in the middle of rows the player has not heard. ReannounceRestartsScreen does this and
        /// more.
        /// </summary>
        public bool ReannounceRestartsList { get; set; }

        /// <summary>
        /// When the screen speaks its own name (rounds 90-91). The player never left the
        /// screen, so its title can be noise: the board game's "Board game. Opponent's
        /// Turn. You moved from C2 to B2." on every move (NotOnChanges), and conversations'
        /// "Conversation" before every line (OnOpenOnly, the user's ask: the speaker and
        /// the line, the screen's name once). NotOnChanges requires
        /// ReannounceOnPropertyChange; both contradict ReannounceRestartsScreen, which
        /// speaks the whole screen as at attach. Never (round 94, the user's decision on
        /// game menus): the name is for the logs only, and the screen's own text names it
        /// — the game's "Town Center", or an untitled menu's description; it needs
        /// declared content (AnnounceProperties or AnnounceBody).
        /// </summary>
        public ScreenNameSpeech ScreenNameSpeech { get; set; } = ScreenNameSpeech.Always;

        /// <summary>
        /// What a page is called once the thing it belongs to has said its own name (round
        /// 149, the owner's ask): the encyclopedia says it as it opens, "Encyclopedia, hero",
        /// and from page to page, and when a page is read again, only "Hero". The thing is the
        /// one whose bar the page names (BackCompanionName): it comes with the first page and
        /// stays until the last. Empty: the page's own first words name it, as a list does by
        /// its title. Null: the screen has the one name.
        /// </summary>
        public string? ScreenNameInside { get; set; }

        /// <summary>
        /// Game text ids (GameTexts.FindText) whose message-log lines this screen already
        /// says in its own words (round 94: the board game's "You move a pawn." and "Your
        /// opponent moves a pawn." beside the mod's "Moved to B2." and "Opponent moved
        /// from A2 to A1."). While the screen is up, the message-log narration skips a
        /// line that is exactly one of these texts; every other line still speaks.
        /// </summary>
        public IReadOnlyList<string> MutedMessageTextIds { get; set; } = Array.Empty<string>();

        /// <summary>
        /// The screen's movie loads before the game fills its text (round 91, from the
        /// field log: conversations opened with "Conversation. Press Enter to continue." —
        /// a hint composed for an answer list the game had not built yet — and the line
        /// followed separately; game menus spoke their hint, then "Menu" again with the
        /// text). When the attach finds no content yet (every announce property and the
        /// announce body empty), only the name is spoken, and the first declared change
        /// that brings content completes the introduction: the content, then the usage
        /// hint, without repeating the name. Requires ReannounceOnPropertyChange and
        /// declared content (AnnounceProperties or AnnounceBody); contradicts
        /// ReannounceRestartsScreen.
        /// </summary>
        public bool IntroductionWaitsForContent { get; set; }

        /// <summary>
        /// For an embedded popup whose Enter belongs to the game (SuppressEnterActivation,
        /// the clan card selection's Done): what to say when the popup closes after Enter
        /// (round 91, the user's ask — the close was silent, so the player could not tell
        /// whether the choice took). The row the popup was opened from may say it better
        /// from the game's state after the close (ListSource.PopupOutcomeAt: "Gudra the
        /// Shieldmaiden assigned as Scout."); this is the fallback. The game acts on the
        /// key's release, so the press arms it and the close speaks it; any other gesture
        /// on the popup disarms it.
        /// </summary>
        public string? PopupConfirmedAnnouncement { get; set; }

        /// <summary>What to say when the popup closes after Escape ("Canceled.").</summary>
        public string? PopupCanceledAnnouncement { get; set; }

        /// <summary>
        /// For an auto popup whose flag goes up before its content is there: the change that
        /// opens it (round 122, the smithy's finished weapon: at the flag there is no weapon
        /// yet, and the second time still the one before). Not checked when the screen opens.
        /// </summary>
        public string? PopupOpensOnChangeOf { get; set; }

        /// <summary>
        /// For an auto popup whose flag stands on the screen under it, and not on the popup's
        /// own view model (round 152: the town's governor list shows while the screen's
        /// IsSelectingGovernor is up, v1.5.7). The flag is read on the screen, and the popup
        /// lives as long as it is up.
        /// </summary>
        public bool PopupFlagOnHost { get; set; }

        /// <summary>
        /// For a popup that the game shuts unless the last click was on its own button: the Id
        /// of that button among the widgets of the screen under it (round 154, the owner's
        /// choice: the town's governor list closes itself in the frame it opens otherwise,
        /// AutoClosePopupWidget, read from the game's code, v1.5.7). As the popup opens, the
        /// screen under it leaves the game's record of a click on the button, as a real click
        /// does (Hooks/ClickRecord.cs).
        /// </summary>
        public string? PopupButton { get; set; }

        /// <summary>
        /// What is said once this popup has closed, whichever key or button closed it, read
        /// from the screen under it (round 122: after the smithy's result, what stands on
        /// the anvil now) when the game has done with the close (round 165). Queued behind what
        /// the game itself says about it.
        /// </summary>
        public Func<object, LogService, string?>? PopupClosedText { get; set; }

        /// <summary>
        /// The identity of the row that PopupClosedText speaks of. Where the press that led to
        /// this popup came from the screen's main row (RowMarks.MainAction), the cursor goes
        /// there as the popup closes: Enter means Done in the smithy's window, and one Enter
        /// too many would forge a second weapon.
        /// </summary>
        public object? PopupClosedRow { get; set; }

        /// <summary>
        /// Leave Enter entirely to the game on this screen (it already maps Confirm to
        /// something like stage-advance); item activation then lives on Space only. With
        /// <see cref="TakesScreenKeys"/> it is left only where it cannot be kept from the game.
        /// </summary>
        public bool SuppressEnterActivation { get; set; }

        /// <summary>
        /// The game's Done button, which the game's own Enter presses on this screen (round
        /// 147, the owner's choice). While it is grey, Enter does nothing, and the mod says why
        /// as the key goes down. Needs SuppressEnterActivation.
        /// </summary>
        public DoneButton? DoneButton { get; set; }

        /// <summary>
        /// The game's methods on this screen that move many things at once, for its own keys and
        /// buttons (round 147, the owner's choice): what each of them moved is said once the
        /// game is done.
        /// </summary>
        public IReadOnlyList<BulkMove> BulkMoves { get; set; } = Array.Empty<BulkMove>();

        /// <summary>
        /// Enter presses the window's main row (RowMarks.MainAction) wherever the cursor is,
        /// and the focused row is Space's (round 122: the smithy's window with the finished
        /// weapon, where Enter means Done in the game too).
        /// </summary>
        public bool EnterPressesMainRow { get; set; }

        /// <summary>
        /// The screen's list has a main row (RowMarks.MainAction), which the smithy's key
        /// presses from any row (round 122). A key a player chose for it is the mod's alone
        /// where it is asked, so it is asked only on such a screen (round 153). A window whose
        /// Enter presses its main row has one without saying so.
        /// </summary>
        public bool HasMainRow
        {
            get => _hasMainRow || EnterPressesMainRow;
            set => _hasMainRow = value;
        }

        private bool _hasMainRow;

        /// <summary>
        /// What F1 reads, with the cursor staying where it is (round 122, the user's choice
        /// for the smithy): the numbers a sighted player has in view all the time, in one
        /// line. Null, the function or its answer, and F1 is silent.
        /// </summary>
        public Func<object, LogService, string?>? ScreenSummary { get; set; }

        /// <summary>
        /// The identity of the row at which the cursor begins, and which is said behind the
        /// introduction (round 164). It is for a screen that the game makes anew when the player
        /// comes back from something that began on one of its rows, as the party screen after a
        /// talk. Null, the function or its answer, and the screen begins at its top. It is asked
        /// once at each opening.
        /// </summary>
        public Func<object, LogService, object?>? RowToBeginAt { get; set; }

        /// <summary>
        /// Leave bare Space to the game too (conversations bind it as a continue key —
        /// activating on it would skip the NPC's voiced reply).
        /// </summary>
        public bool SuppressBareSpaceActivation { get; set; }

        /// <summary>
        /// Leave bare U to the game on this screen: inside campaign missions the game's
        /// MissionSingleplayerViewHandler polls the campaign panel keys every tick and U
        /// is the fleet key, answered with "Can't access fleet menu right now!" (field
        /// round 70, the deployment screen). Ctrl+Space stays the alternate action
        /// there.
        /// </summary>
        public bool SuppressBareAlternateAction { get; set; }

        /// <summary>
        /// Space moves things here, and the game reads Ctrl as it reads Shift: with Ctrl held
        /// the whole stack goes (round 147, the owner's choice). So Ctrl plus Space is the same
        /// press as Space alone, and the row's second action is on U only.
        /// </summary>
        public bool CtrlSpaceMovesTheStack { get; set; }

        /// <summary>
        /// An overlay that becomes a screen of its own while one of its flags is up
        /// (round 96: the game's event log, a view model loaded once at start and never
        /// on the screen stack, which takes the keyboard while it is opened in full).
        /// While the named bool property of the overlay's view model reads true, the
        /// session descriptor stands on the stack over that same view model: it
        /// introduces itself, takes the arrows, and by being in charge keeps the mission
        /// and map keys quiet. Its life is the flag.
        /// </summary>
        public (string VisibleProperty, ScreenDescriptor Descriptor)? OverlaySession { get; set; }

        /// <summary>
        /// On an overlay session's descriptor: what is said when the session ends, however
        /// it ends ("Event log closed."). The game closes it on its own keys, and nothing
        /// else would tell a blind player the keyboard is theirs again.
        /// </summary>
        public string? SessionClosedAnnouncement { get; set; }

        /// <summary>Number keys 1-9 activate the Nth visible item (conversation answers).</summary>
        public bool DigitItemActivation { get; set; }

        /// <summary>
        /// Leave Tab entirely to the game on this screen (game menus bind Tab as the
        /// universal Leave key — Generic game key 4, decompile-verified — and pressing
        /// it departs the settlement). That holds on the screen's side panels too: the
        /// game asks nobody where the mod's focus is (round 158). Panel focus then rides
        /// its own key, which calls CyclePanelFocus directly.
        /// </summary>
        public bool SuppressTabFocusCycle { get; set; }

        /// <summary>
        /// Where this holds, the game reads its own time keys on this screen: a wait menu whose
        /// wait has started (GameMenu.IsWaitActive, MapScreen.BeforeTick, read from the game's
        /// code, v1.5.7). While the screen also has no row to choose, Space is the game's alone
        /// there, and the map's keys that only read reach under it (round 152, captivity).
        /// </summary>
        public Func<object, LogService, bool>? GameTimeKeys { get; set; }

        /// <summary>
        /// Reads the focused item's full inspection — the hover tooltip a sighted
        /// player gets (item stats on the trade screen). Bound to Period; return null
        /// for "No details." Screens without it ignore the key.
        /// </summary>
        public Func<object, LogService, string?>? ItemInspect { get; set; }

        /// <summary>
        /// The screen's ALTERNATE per-item action beyond Space (U): equip from your
        /// items, unequip from the equipped slots on the trade screen. Returns the
        /// announcement; null where the item has none.
        /// </summary>
        public Func<object, LogService, string?>? ItemAlternateAction { get; set; }

        /// <summary>
        /// Ctrl+Period: a parameterless method on the focused item that opens its
        /// encyclopedia page. When null, the unambiguous ExecuteOpenEncyclopedia is
        /// tried tolerantly (the people panel's item VM has it).
        /// </summary>
        public string? ItemEncyclopediaMethod { get; set; }

        /// <summary>
        /// Ctrl+Period fallback: a dotted path on the focused item to an encyclopedia
        /// link string, opened through the game's own GoToLink (the leaderboard's
        /// private hero, a party troop's character). Items where the path reads empty
        /// refuse with "No encyclopedia entry here."
        /// </summary>
        public string? ItemEncyclopediaLinkProperty { get; set; }

        /// <summary>
        /// Ctrl+Period, computed form: returns the encyclopedia link for the focused
        /// item when a static path cannot express it (the party screen opens the
        /// PREVIEWED upgrade path's troop page when one is previewed, the troop's own
        /// page otherwise). Takes precedence over ItemEncyclopediaLinkProperty.
        /// </summary>
        public Func<object, LogService, string?>? ItemEncyclopediaLink { get; set; }

        /// <summary>
        /// When true, Ctrl/Shift held with Left/Right multiply the adjust step
        /// (thousands/hundreds) — the signed step reaches AdjustAt whole. Off by
        /// default so value screens keep their exact one-step behavior.
        /// </summary>
        public bool AdjustMagnitudes { get; set; }

        /// <summary>
        /// Computed announcement body, read live and spoken after the announce
        /// properties on attach and on every declared re-announcement — for state that
        /// is not a property of the ViewModel (the board game describes the opponent's
        /// last move from the board itself). Null or empty adds nothing.
        /// </summary>
        public Func<object, LogService, string?>? AnnounceBody { get; set; }

        /// <summary>
        /// What just happened, read live and spoken BEFORE the announce properties
        /// (round 95, the user's ask): the board game says the opponent's move and then
        /// whose turn it is ("Opponent moved from A2 to A1. Your Turn."). Null or empty
        /// adds nothing. Not for a screen without a spoken name
        /// (<see cref="ScreenNameSpeech.Never"/>): there the first part of the content
        /// names the screen when the player comes back to it.
        /// </summary>
        public Func<object, LogService, string?>? AnnounceLead { get; set; }

        /// <summary>
        /// Where this screen sits when surfaces stack: a screen that yields
        /// (<see cref="YieldsToHigherPriority"/>) slots BENEATH any live, interactive
        /// context with a strictly higher priority. Map encounters load the conversation
        /// first and the encounter menu over it while the conversation remains the
        /// game's interactive surface — conversations carry a high priority so they
        /// keep the keys until they end; a map incident outranks the settlement menu
        /// that arrives with it.
        /// </summary>
        public int StackPriority { get; set; }

        /// <summary>
        /// This screen is one the game loads UNDER the surface that keeps the input (the
        /// campaign's game menu, under a map encounter's conversation or a map incident),
        /// so it slots beneath any live, interactive context of higher
        /// <see cref="StackPriority"/> instead of taking the top. Every other screen takes
        /// the top when it loads: round 92, from the field log, the pause menu opened
        /// over a tavern conversation was filed beneath it and never spoke.
        /// </summary>
        public bool YieldsToHigherPriority { get; set; }

        /// <summary>
        /// Text properties on the ViewModel itself, spoken (in order) right after the screen
        /// name when the screen attaches — the body of a popup/notice. Read live on every use.
        /// A string, or the game's own kind of text, as a hint holds it ("PregnantHint.HintText").
        /// An entry may be gated by a bool: "IsDead?DeceasedText" speaks DeceasedText only
        /// while IsDead reads true — for labels the game keeps permanently set and merely
        /// hides visually.
        /// </summary>
        public IReadOnlyList<string> AnnounceProperties { get; set; } = Array.Empty<string>();

        /// <summary>
        /// String property whose changes echo as typed input (the game's text fields
        /// rewrite it per keystroke): single characters speak by name, deletions say
        /// "deleted", at Interrupt priority so fast typing preempts itself. Seeded at
        /// attach so a pre-filled default is not replayed as if typed.
        /// </summary>
        public string? TextEchoProperty { get; set; }

        /// <summary>
        /// Bool property marking the field as masked input (read live per change);
        /// while true, nothing is ever echoed.
        /// </summary>
        public string? TextEchoObfuscatedProperty { get; set; }

        /// <summary>
        /// Property holding the input validator's failure reason (dotted paths and
        /// public fields supported); spoken once when it appears or changes, behind the
        /// echo, a frame later: the game runs its rule after it has told of the text.
        /// </summary>
        public string? TextEchoValidationProperty { get; set; }

        /// <summary>
        /// Fixed usage hint spoken last on attach, e.g. "Press Enter to confirm." This hint and
        /// the two below name a key by its place, "{Period} reads details.", and as they are read
        /// each key has its word on the player's keyboard (round 164).
        /// </summary>
        public string? AttachHint
        {
            get => _attachHint == null ? null : KeyNames.In(_attachHint);
            set => _attachHint = value;
        }

        private string? _attachHint;

        /// <summary>
        /// Live hint computed from the ViewModel at announce time (e.g. a dialog's actual
        /// button labels and visibility). Takes precedence over AttachHint; return null to
        /// omit the hint entirely.
        /// </summary>
        public Func<object, LogService, string?>? DynamicAttachHint
        {
            get => _dynamicAttachHint;
            set => _dynamicAttachHint = value == null ? null : (viewModel, log) => value(viewModel, log) is string hint ? KeyNames.In(hint) : null;
        }

        private Func<object, LogService, string?>? _dynamicAttachHint;

        /// <summary>
        /// The hint in parts, each key's words a sentence of their own, for a screen that the
        /// game changes in place (round 155, the owner's word for the game's menus). The opening
        /// says all of them, as any hint. A declared change ends with the parts that the player
        /// did not hear the last time, such as "Tab chooses Back to town center." in a keep, and
        /// says nothing of the keys where none changed. In the place of the other two hints.
        /// </summary>
        public Func<object, LogService, IReadOnlyList<string>>? AttachHintParts
        {
            get => _attachHintParts;
            set => _attachHintParts = value == null ? null : (viewModel, log) => value(viewModel, log).Select(KeyNames.In).ToArray();
        }

        private Func<object, LogService, IReadOnlyList<string>>? _attachHintParts;

        /// <summary>
        /// Parameterless method on the ViewModel itself, invoked by Enter when the screen has
        /// no item list — a popup's confirm/close action, e.g. "ExecuteCloseNotice".
        /// </summary>
        public string? ActivateMethod { get; set; }

        /// <summary>
        /// Drop this screen's narration context immediately after a successful ActivateMethod
        /// call. Needed when the screen's teardown never calls ReleaseMovie (e.g. GlobalLayer
        /// popups), so no release event would ever free the context.
        /// </summary>
        public bool PopContextOnActivate { get; set; }

        /// <summary>
        /// Re-announce the focused item (with its new value) after a successful item
        /// activation — for settings screens where Enter changes state in place instead of
        /// opening a new screen.
        /// </summary>
        public bool AnnounceCurrentAfterActivate { get; set; }

        /// <summary>Present when the screen is a tabbed options host (e.g. OptionsVM).</summary>
        public TabbedOptionsDescriptor? TabbedOptions { get; set; }

        /// <summary>
        /// For tabbed screens that are NOT an Options-style category host (the appearance
        /// screen): the parameterless methods Tab and Shift+Tab invoke on the ViewModel
        /// (the game's own SelectNextTab/SelectPreviousTab), with TabAnnounce composing
        /// the live "which tab am I on" line afterwards. The screen's list source is
        /// expected to re-read the active tab's rows on its own (live re-query), and to
        /// begin with the tab row: the cursor stands on it after a turn, so that Down
        /// reads the new tab from its top.
        /// </summary>
        public string? TabNextMethod { get; set; }

        /// <summary>See TabNextMethod.</summary>
        public string? TabPreviousMethod { get; set; }

        /// <summary>
        /// Tab and Shift+Tab through a function, for a screen with one method for each tab
        /// and none for "the next" (round 122, the smithy): gets the direction, and says
        /// whether the tab turned. In place of TabNextMethod and TabPreviousMethod.
        /// </summary>
        public Func<object, LogService, int, bool>? TabSwitch { get; set; }

        /// <summary>Live announcer for the active tab after a switch ("Hair, 6 of 7").</summary>
        public Func<object, LogService, string?>? TabAnnounce { get; set; }

        /// <summary>The game's own sound for the tab that is up now, which the Tab key plays in place of the click.</summary>
        public Func<object, LogService, string?>? TabSound { get; set; }

        /// <summary>
        /// Run once for each tab that has come up (TabChangeProperty), before it is said:
        /// what the screen has to put in order there (round 122, the smithy's Smelt list).
        /// TabAnnounce only reads.
        /// </summary>
        public Action<object, LogService>? TabShown { get; set; }

        /// <summary>
        /// The property whose change says that the tab turned, for a screen whose tabs the
        /// game's own keys turn too (round 122, the smithy's Q and E, which look at no
        /// popup). Whichever key it was, TabAnnounce speaks once, and the cursor stands on
        /// the list's first row, the tab row. It speaks after the game has finished the
        /// switch, since the change is reported in the middle of it, and once nothing lies
        /// over the screen any more.
        /// </summary>
        public string? TabChangeProperty { get; set; }

        /// <summary>The property that tells a turned tab on this screen: the options host's own, or the one declared. None where no change tells it.</summary>
        internal string? TurnedTabProperty => TabbedOptions?.TabChangeProperty ?? TabChangeProperty;

        /// <summary>
        /// Overlays (tutorial hints, objectives, toasts) float over gameplay: they never own
        /// the navigation stack and only speak when a declared property changes.
        /// </summary>
        public bool IsOverlay { get; set; }

        /// <summary>
        /// Builds the overlay's announcement from live ViewModel state, as it comes up and on
        /// each declared property change; return null or empty to stay silent.
        /// </summary>
        public Func<object, LogService, string?>? OverlayComposer { get; set; }

        /// <summary>
        /// What the key for the objectives (Ctrl plus O) reads of the overlay, where that is more
        /// than it says by itself: the battle orders are read without troops too, and are said
        /// only with them. OverlayComposer where this is null.
        /// </summary>
        public Func<object, LogService, string?>? OverlayReview { get; set; }

        /// <summary>
        /// A boolean property that marks this overlay as currently modal (a full-screen
        /// story notification demanding a click). While true, Enter with no navigable
        /// context invokes OverlayActivateMethod. Read live per press.
        /// </summary>
        public string? OverlayModalProperty { get; set; }

        /// <summary>The parameterless dismiss method Enter invokes while the overlay is modal.</summary>
        public string? OverlayActivateMethod { get; set; }

        /// <summary>
        /// The buttons that the modal overlay can have, and the words that belong to them (round
        /// 159): the game asks on a story notice before a lord is executed. While it waits for one,
        /// the arrows go to them, Enter and Space press the one under the cursor, and what the
        /// overlay says comes from here and not from its composer.
        /// </summary>
        internal StoryNoticeQuestion? OverlayQuestion { get; set; }

        /// <summary>
        /// The flag under which the game shows the overlay's panel, where the overlay speaks of
        /// something else too while the panel is hidden (the scoreboard, at a battle's end). Its
        /// fall is passed over: that the panel goes away is no news.
        /// </summary>
        public string? OverlayShownProperty { get; set; }

        /// <summary>
        /// What the overlay says belongs to the moment it is said, and it is not said again when a
        /// held key that cut it off comes up (round 150): a key held to leave a scene cut off the
        /// loading window's "Loading.", came up during the load, and the line came again after the
        /// next key on the menu, seconds later.
        /// </summary>
        public bool OverlayNotSaidAgain { get; set; }

        /// <summary>
        /// The flag under which the game shows this screen, where it loads the screen before it
        /// shows it and may take it away unseen: the battle's deployment screen is loaded for
        /// every battle and shown only where the player can deploy (round 150). The prefab binds
        /// its root's visibility to the flag. While the flag is down the screen says nothing and
        /// takes no key, and it introduces itself on the frame the flag rises. A flag that cannot
        /// be read counts as shown.
        /// </summary>
        public string? ShownProperty { get; set; }

        /// <summary>
        /// The overlay stays quiet when a change composes the same text it last spoke
        /// (round 89, the tutorial hints: the game hides a hint on every screen change and
        /// shows it again on return — "Overburdened" spoke seven times in four minutes). A
        /// different text speaks and becomes the new last one; Ctrl+O always reads.
        /// </summary>
        public bool OverlayQuietOnRepeat { get; set; }

        /// <summary>
        /// In place of the composers: the overlay is a panel of lines that the game changes one
        /// by one (the arena's counts, a raid's objective). Its lines as they stand now, in the
        /// panel's order, or null while the game hides it. The engine says the lines that
        /// changed, once a frame, and the review reads the whole panel (Services/PanelLinesWatch).
        /// </summary>
        public Func<object, LogService, IReadOnlyList<PanelLine>?>? OverlayLines { get; set; }

        /// <summary>The panel of lines is said whole as it comes up. Without it, what it shows then is where its counts start.</summary>
        public bool OverlayLinesSaidAtFirst { get; set; }

        /// <summary>
        /// What is said as the game takes the panel of lines away, where that is news: the player
        /// is back inside the scene's area. Null, or a null answer, for nothing.
        /// </summary>
        public Func<object, LogService, string?>? OverlayLinesGone { get; set; }

        /// <summary>
        /// There is a clock on the panel of lines: what is said as it comes up and as it goes cuts
        /// off what is being said. A line of it that changes waits its turn, as every overlay does.
        /// </summary>
        public bool OverlayLinesCutIn { get; set; }

        /// <summary>
        /// The name of the screen this one is a side panel of (the people panel beside a
        /// settlement's menu). A panel attaches BELOW the current top context without
        /// announcing, so the screen keeps the arrows. Slash moves between the two, and so
        /// does Tab where the game does not use it, while that screen is in charge.
        /// </summary>
        public string? SidePanelOf { get; set; }

        /// <summary>
        /// A list of the mod's own that Slash goes on to behind the screen's side panels, or at
        /// once where it has none (round 158): a menu of the map's goes on to the map's notices, and
        /// in an army to the short list of these and the army's panel (round 160).
        /// The screen's hint, and its panels', name it with FurtherList.NameNow.
        /// </summary>
        internal FurtherList? FurtherList { get; set; }

        /// <summary>
        /// A row of the mod's own behind the rows of the screen's list (round 163), in a siege's
        /// menu the way to its engines. It is there only while it has something to lead to.
        /// </summary>
        internal AddedRow? AddedRow { get; set; }

        /// <summary>
        /// The player can turn from the screen, and from its side panels, to the map's own keys and
        /// back (round 158): a menu over the map. Such a screen tells whether the game runs time in
        /// it (GameTimeKeys): what is said on the map, and what the game's time keys do there,
        /// depends on that (round 159).
        /// </summary>
        internal MapTurn? MapTurn { get; set; }

        /// <summary>A side panel (SidePanelOf), not a screen of its own.</summary>
        public bool IsAuxiliary => SidePanelOf != null;

        /// <summary>
        /// Registers this ViewModel as a silent named companion instead of a context:
        /// no speech, no navigation — it just becomes reachable by name from other
        /// descriptors (the encyclopedia's navigator bar, which owns page history).
        /// </summary>
        public string? CompanionName { get; set; }

        /// <summary>
        /// Left arrow invokes BackMethod on this named companion — for screens whose
        /// back/history control lives in a separate bar ViewModel. Success is silent
        /// (the restored page announces itself via the movie swap).
        /// </summary>
        public string? BackCompanionName { get; set; }

        /// <summary>The parameterless method Left invokes on the back companion, e.g. "ExecuteBack".</summary>
        public string? BackMethod { get; set; }

        /// <summary>
        /// Right arrow activates the focused item, like Enter — the drill-into metaphor
        /// on browse screens (encyclopedia pages). Opt-in: value-adjust screens keep
        /// Right for adjustment.
        /// </summary>
        public bool RightActivatesItem { get; set; }

        /// <summary>
        /// Control entries prepended to the navigable list, each invoking a method on a
        /// named companion when activated (the encyclopedia's Forward button on top of
        /// an article). An entry is disabled — and refuses with ", disabled" — while its
        /// companion is missing or its EnabledProperty reads false.
        /// </summary>
        public (string Label, string Companion, string Method, string? EnabledProperty)[]? CompanionListEntries { get; set; }

        /// <summary>
        /// Optional bool property on the companion gating back (e.g. "IsBackEnabled");
        /// when false, Left says "Nothing to go back to."
        /// </summary>
        public string? BackEnabledProperty { get; set; }

        /// <summary>
        /// Left/Right change what the list SHOWS (drilling between grouped levels) rather
        /// than adjusting a value: after a non-null adjust result the navigator is rebuilt
        /// so browsing restarts in the new level.
        /// </summary>
        public bool AdjustRebuildsList { get; set; }

        /// <summary>
        /// Space changes what the list SHOWS (round 118: a party's popup takes the
        /// settlement panel's place, and its actions and its Close row give the place
        /// back). After an activation that opened no new surface, the navigator is rebuilt
        /// and the cursor stands where the source's FocusIndexAfterRebuild names. What the
        /// row said comes first, then the row the cursor landed on, as after a drill.
        /// </summary>
        public bool ActivateRebuildsList { get; set; }

        /// <summary>
        /// A parameterless method invoked on the item each time focus lands on it (a
        /// save's ExecuteSelection, so the game's own Enter/Delete act on the focused
        /// row). Quietly skipped for items without the method (group headers).
        /// </summary>
        public string? ItemFocusMethod { get; set; }

        /// <summary>
        /// Names every dead or contradictory combination of options — a detail property
        /// without a selected-property, a popup descriptor without its property, a back
        /// method without a companion, item options on a screen with no list. Such
        /// descriptors used to be silently inert. The registry refuses one with problems,
        /// and the catalog test registers every screen on every build, so an invalid
        /// screen fails a test instead of staying quiet in the game.
        /// </summary>
        public IReadOnlyList<string> Validate()
        {
            var problems = new List<string>();
            Validate(problems, string.Empty);
            return problems;
        }

        /// <summary>
        /// The names of the options that stand otherwise here than on a declaration that sets
        /// none, in the order of their names. A list counts by what it holds. What a declaration
        /// only works out from its options, such as IsAuxiliary, cannot be set and is no option.
        /// The tests ask it too, where they count the options that one declaration alone sets.
        /// </summary>
        internal IEnumerable<string> OptionsThatAreSet()
        {
            var untouched = new ScreenDescriptor(ScreenName);
            return typeof(ScreenDescriptor)
                .GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(option => option.CanWrite && !Same(option.GetValue(this), option.GetValue(untouched)))
                .Select(option => option.Name)
                .OrderBy(name => name, StringComparer.Ordinal);

            bool Same(object? here, object? there) =>
                here is IEnumerable held && there is IEnumerable none && !(here is string)
                    ? held.Cast<object?>().SequenceEqual(none.Cast<object?>())
                    : Equals(here, there);
        }

        private void Validate(List<string> problems, string prefix)
        {
            void Problem(string text) => problems.Add(prefix + text);

            bool hasList = ListPropertyName != null || CustomListSource != null || PopupListSource != null || CustomGridSource != null
                || CompanionListEntries != null || TabbedOptions != null;
            bool hasItemOptions = ItemTextProperty != null || ItemDisabledProperty != null
                || ItemEnabledProperty != null || ItemHiddenProperty != null
                || ItemDisabledDetailProperty != null || ItemActivateMethod != null
                || ItemActivateToggleProperty != null
                || ItemTextExtraParts != null || ItemFlagSuffixes != null || ItemKindWord != null || ItemPictures != null
                || ItemSelectedProperty != null || ItemDetailProperties.Count > 0 || ItemDetailList != null || ItemIdentity != null
                || ItemActivateAnnounceProperties.Count > 0 || ItemFocusMethod != null
                || ItemInspect != null || ItemAlternateAction != null
                || ItemEncyclopediaMethod != null || ItemEncyclopediaLinkProperty != null
                || ItemEncyclopediaLink != null || DigitItemActivation || RightActivatesItem
                || AnnounceCurrentAfterActivate || AdjustRebuildsList || ActivateRebuildsList || AdjustMagnitudes
                || EnterPressesMainRow || CtrlSpaceMovesTheStack || ActivateAnnounceScreenProperties.Count > 0
                || ActivationPopupProperty != null || ActivationPopupDescriptor != null;

            if (CompanionName != null)
            {
                // A companion never speaks or navigates, so its name is all it may set. What
                // else is set is asked of the class itself, and no list is kept by hand: an
                // option that is added later is refused here too.
                string[] dead = OptionsThatAreSet().Where(option => option != nameof(CompanionName)).ToArray();
                if (dead.Length > 0)
                {
                    Problem("CompanionName makes this a silent companion; every other option is dead: " + string.Join(", ", dead) + ".");
                }

                return;
            }

            if (IsOverlay && MutedMessageTextIds.Count > 0)
            {
                Problem("MutedMessageTextIds is read from the screens on the stack; an overlay never mutes a message.");
            }

            if (StandIns != null && prefix.Length > 0)
            {
                Problem("StandIns are asked of the registered declaration alone; on this one they are dead.");
            }

            if (StandIns != null && IsOverlay)
            {
                Problem("StandIns are asked as a screen comes up; an overlay is there before it shows anything.");
            }

            if (KeepsEscapeFromTheScene && IsOverlay)
            {
                Problem("KeepsEscapeFromTheScene is asked of the screens that are open; on an overlay it is dead.");
            }

            if (Escape != null && IsOverlay)
            {
                Problem("Escape is asked of the screen in front; on an overlay it is dead.");
            }

            if (Escape != null && prefix.Length > 0)
            {
                Problem("Escape is held for the registered declaration alone; on this one it is dead.");
            }

            if (Escape != null && HasItsOwnKeys)
            {
                Problem("Escape goes through the mod's key table, which HasItsOwnKeys switches off: the key would be dead.");
            }

            if (Escape != null && Escape.HeardIn.Count == 0)
            {
                Problem("Escape runs from the game's methods that hear the key; without HeardIn it is dead.");
            }

            if (HasItsOwnKeys && (hasList || ActivateMethod != null || IsOverlay))
            {
                Problem("HasItsOwnKeys leaves a list and an ActivateMethod without a key, and an overlay has no keys.");
            }

            if (hasItemOptions && !hasList)
            {
                Problem("Item options are set but the screen has no list "
                    + "(ListPropertyName, CustomListSource, CompanionListEntries, or TabbedOptions).");
            }

            if (ListPropertyName != null && CustomListSource != null)
            {
                Problem("ListPropertyName and CustomListSource are both set; CustomListSource wins and ListPropertyName is dead.");
            }

            if (PopupListSource != null && (ListPropertyName != null || CustomListSource != null))
            {
                Problem("PopupListSource stands in place of ListPropertyName and CustomListSource; both are dead beside it.");
            }

            if (ItemActivateMethod != null && ItemActivateToggleProperty != null)
            {
                Problem("ItemActivateMethod and ItemActivateToggleProperty are both set; the toggle wins and the method is dead.");
            }

            if (ItemDisabledProperty != null && ItemEnabledProperty != null)
            {
                Problem("ItemDisabledProperty and ItemEnabledProperty contradict each other.");
            }

            if (CtrlSpaceMovesTheStack && SuppressBareAlternateAction)
            {
                Problem("CtrlSpaceMovesTheStack and SuppressBareAlternateAction together leave the row's second action without a key.");
            }

            if ((ItemDetailProperties.Count > 0 || ItemDetailList != null) && ItemSelectedProperty == null)
            {
                Problem("ItemDetailProperties and ItemDetailList need ItemSelectedProperty; details speak only for the selected item.");
            }

            if ((ActivationPopupProperty == null) != (ActivationPopupDescriptor == null))
            {
                Problem("ActivationPopupProperty and ActivationPopupDescriptor must be set together.");
            }

            if (BackMethod != null && BackCompanionName == null)
            {
                Problem("BackMethod needs BackCompanionName.");
            }

            if (BackCompanionName != null && BackMethod == null)
            {
                Problem("BackCompanionName needs BackMethod.");
            }

            if (BackEnabledProperty != null && BackCompanionName == null)
            {
                Problem("BackEnabledProperty needs BackCompanionName.");
            }

            if (!IsOverlay
                && (OverlayComposer != null || OverlayReview != null || OverlayLines != null
                    || OverlayModalProperty != null || OverlayActivateMethod != null))
            {
                Problem("Overlay options need IsOverlay.");
            }

            if (OverlayQuestion != null)
            {
                if (OverlayModalProperty == null || OverlayActivateMethod == null)
                {
                    Problem("OverlayQuestion needs an overlay that Enter closes: OverlayModalProperty and OverlayActivateMethod.");
                }
                else if (!ReannounceOnPropertyChange.Contains(OverlayModalProperty))
                {
                    Problem("OverlayQuestion begins anew as the overlay comes up: OverlayModalProperty stands in ReannounceOnPropertyChange too.");
                }

                if (OverlayQuestion.Buttons.Count == 0)
                {
                    Problem("OverlayQuestion needs a button.");
                }

                if (OverlayQuestion.Buttons.Count(button => button.IsEscapes) > 1)
                {
                    Problem("Escape can press only one button of OverlayQuestion.");
                }

                foreach (string id in OverlayQuestion.Buttons.GroupBy(button => button.Id).Where(same => same.Count() > 1).Select(same => same.Key))
                {
                    Problem($"OverlayQuestion has the button '{id}' twice.");
                }
            }

            if (!IsOverlay && OverlaySession != null)
            {
                Problem("OverlaySession needs IsOverlay: it is the screen an overlay becomes while its flag is up.");
            }

            if (!IsOverlay && OverlayQuietOnRepeat)
            {
                Problem("OverlayQuietOnRepeat needs IsOverlay; only an overlay speaks on its own.");
            }

            if (!IsOverlay && OverlayNotSaidAgain)
            {
                Problem("OverlayNotSaidAgain needs IsOverlay; only an overlay speaks on its own.");
            }

            if (IsOverlay && ShownProperty != null)
            {
                Problem("ShownProperty is a screen's: an overlay never takes the keys, and its panel's flag is OverlayShownProperty.");
            }

            if (OverlayShownProperty != null)
            {
                if (!IsOverlay)
                {
                    Problem("OverlayShownProperty needs IsOverlay; only an overlay speaks on its own.");
                }

                if (!ReannounceOnPropertyChange.Contains(OverlayShownProperty))
                {
                    Problem("OverlayShownProperty is one of the changes the overlay speaks on: it stands in ReannounceOnPropertyChange too.");
                }
            }

            if (SpeaksOncePerFrame && ReannounceOnPropertyChange.Count == 0)
            {
                Problem("SpeaksOncePerFrame waits for a declared change: it needs ReannounceOnPropertyChange.");
            }

            if (SpeaksOncePerFrame && !IsOverlay && ChildViewModelProperties.Count > 0)
            {
                Problem("SpeaksOncePerFrame holds the declared properties of a screen against what they held as it was said last, and reads them "
                    + "on its own view model: those of ChildViewModelProperties would never be news.");
            }

            if (SpeaksOncePerFrame && IsOverlay && OverlayComposer == null)
            {
                Problem("SpeaksOncePerFrame on an overlay asks the composer: it needs OverlayComposer.");
            }

            if (OverlayLines == null)
            {
                if (OverlayLinesSaidAtFirst)
                {
                    Problem("OverlayLinesSaidAtFirst needs OverlayLines.");
                }

                if (OverlayLinesGone != null)
                {
                    Problem("OverlayLinesGone needs OverlayLines.");
                }

                if (OverlayLinesCutIn)
                {
                    Problem("OverlayLinesCutIn needs OverlayLines.");
                }
            }
            else
            {
                if (OverlayComposer != null || OverlayReview != null)
                {
                    Problem("OverlayLines take the place of OverlayComposer and OverlayReview.");
                }

                if (ReannounceOnPropertyChange.Count == 0)
                {
                    Problem("OverlayLines wait for a declared change: they need ReannounceOnPropertyChange.");
                }
            }

            if (IsOverlay)
            {
                if (OverlayReview != null && OverlayComposer == null)
                {
                    Problem("OverlayReview stands beside what the overlay says by itself: it needs OverlayComposer.");
                }
                else if (OverlayComposer == null && OverlayLines == null && OverlaySession == null)
                {
                    Problem("An overlay with no composer can never speak (OverlayComposer, OverlayLines, or an OverlaySession).");
                }

                if (SessionClosedAnnouncement != null)
                {
                    Problem("SessionClosedAnnouncement belongs on the OverlaySession's own descriptor, not on the overlay.");
                }

                if ((OverlayModalProperty == null) != (OverlayActivateMethod == null))
                {
                    Problem("OverlayModalProperty and OverlayActivateMethod must be set together.");
                }

                if (hasList || hasItemOptions)
                {
                    Problem("An overlay never navigates; ListPropertyName and item options are dead on it.");
                }

                if (IsAuxiliary)
                {
                    Problem("IsOverlay and SidePanelOf contradict each other.");
                }

                if (ActivateMethod != null)
                {
                    Problem("ActivateMethod is dead on an overlay; use OverlayActivateMethod.");
                }

                if (ScreenSummary != null)
                {
                    Problem("ScreenSummary is dead on an overlay; F1 asks the screen that owns the keys.");
                }

                if (BulkMoves.Count > 0)
                {
                    Problem("BulkMoves are dead on an overlay; what the game moved is said for the screens on the stack.");
                }
            }

            foreach (string twice in BulkMoves.GroupBy(move => move.Method).Where(same => same.Count() > 1).Select(same => same.Key))
            {
                Problem($"BulkMoves names '{twice}' more than once; only the first is asked.");
            }

            if ((TabNextMethod == null) != (TabPreviousMethod == null))
            {
                Problem("TabNextMethod and TabPreviousMethod must be set together.");
            }

            if (TabNextMethod == null && TabSwitch == null && (TabAnnounce != null || TabSound != null))
            {
                Problem("TabAnnounce and TabSound need a way to turn the tabs (TabNextMethod and TabPreviousMethod, or TabSwitch).");
            }

            if ((TabbedOptions != null && (TabNextMethod != null || TabSwitch != null))
                || (TabNextMethod != null && TabSwitch != null))
            {
                Problem("TabbedOptions, TabNextMethod and TabSwitch are exclusive tab mechanisms.");
            }

            if (TabbedOptions != null && TabChangeProperty != null)
            {
                Problem("TabChangeProperty is dead beside TabbedOptions, which names that change itself.");
            }

            if (TabShown != null && TabChangeProperty == null)
            {
                Problem("TabShown needs TabChangeProperty, which tells that a tab has come up.");
            }

            if ((TabNextMethod != null || TabSwitch != null || TabChangeProperty != null) && TabAnnounce == null)
            {
                Problem("TabNextMethod, TabSwitch and TabChangeProperty need TabAnnounce; a tab that turned would have no words.");
            }

            if (TextEchoProperty == null && (TextEchoObfuscatedProperty != null || TextEchoValidationProperty != null))
            {
                Problem("TextEchoObfuscatedProperty and TextEchoValidationProperty need TextEchoProperty.");
            }

            if (AttachHint != null && DynamicAttachHint != null)
            {
                Problem("AttachHint and DynamicAttachHint are both set; DynamicAttachHint wins and AttachHint is dead.");
            }

            if (GoesOnWhenItsRowGoes && !hasList)
            {
                Problem("GoesOnWhenItsRowGoes needs a list whose rows can go.");
            }

            if (AddedRow != null
                && (prefix.Length > 0 || TabbedOptions != null || AdjustRebuildsList || ActivateRebuildsList
                    || (ListPropertyName == null && CustomListSource == null)))
            {
                Problem("AddedRow stands behind the list of a registered screen, and that list stays what it is: "
                    + "in a popup, in an overlay, in a tab and where a key turns the list into another the row is dead.");
            }

            if (FurtherList != null && (IsOverlay || IsAuxiliary))
            {
                Problem("FurtherList is the screen's; it is dead on an overlay and on a side panel.");
            }

            if (Shows != null && ListPropertyName == null && MapTurn == null)
            {
                Problem("Shows tells one list of the screen from the next, and what a MapTurn began in: it needs ListPropertyName or MapTurn.");
            }

            if (MapTurn != null)
            {
                if (IsOverlay || IsAuxiliary)
                {
                    Problem("MapTurn is the screen's; it is dead on an overlay and on a side panel.");
                }

                if (Shows == null)
                {
                    Problem("MapTurn ends once the screen shows something else: it needs Shows.");
                }

                if (GameTimeKeys == null)
                {
                    Problem("MapTurn says on the map whether time runs there or stands still: it needs GameTimeKeys, which tells the two apart.");
                }
            }

            if (AttachHintParts != null)
            {
                if (AttachHint != null || DynamicAttachHint != null)
                {
                    Problem("AttachHintParts is the screen's one hint; the AttachHint or DynamicAttachHint beside it is dead.");
                }

                if (ReannounceOnPropertyChange.Count == 0 || ReannounceRestartsScreen)
                {
                    Problem("AttachHintParts says the parts that changed with a change in place: it needs ReannounceOnPropertyChange, "
                        + "and ReannounceRestartsScreen says the whole hint each time.");
                }
            }

            if (PopContextOnActivate && ActivateMethod == null)
            {
                Problem("PopContextOnActivate needs ActivateMethod.");
            }

            if (ActivateMethod != null && hasList)
            {
                Problem("ActivateMethod is dead on a screen with a list; Enter activates the focused item instead.");
            }

            if (ReannounceRestartsScreen && ReannounceOnPropertyChange.Count == 0)
            {
                Problem("ReannounceRestartsScreen needs ReannounceOnPropertyChange; no change would ever restart the screen.");
            }

            if (ReannounceRestartsList)
            {
                if (ReannounceOnPropertyChange.Count == 0)
                {
                    Problem("ReannounceRestartsList needs ReannounceOnPropertyChange; no change would ever bring another list.");
                }

                if (!hasList)
                {
                    Problem("ReannounceRestartsList needs a list to go back to the start of.");
                }

                if (ReannounceRestartsScreen)
                {
                    Problem("ReannounceRestartsList is part of ReannounceRestartsScreen; one of the two is enough.");
                }
            }

            if (ScreenNameSpeech == ScreenNameSpeech.NotOnChanges && ReannounceOnPropertyChange.Count == 0)
            {
                Problem("ScreenNameSpeech.NotOnChanges needs ReannounceOnPropertyChange; no change is ever re-announced.");
            }

            if (ScreenNameSpeech != ScreenNameSpeech.Always && ReannounceRestartsScreen)
            {
                Problem("ScreenNameSpeech other than Always contradicts ReannounceRestartsScreen, which speaks the whole screen as at attach.");
            }

            if (ScreenNameSpeech == ScreenNameSpeech.Never && AnnounceProperties.Count == 0 && AnnounceBody == null)
            {
                Problem("ScreenNameSpeech.Never needs AnnounceProperties or an AnnounceBody; a screen with no spoken name and no text of its own would open and return in silence.");
            }

            if (ScreenNameSpeech == ScreenNameSpeech.Never && AnnounceLead != null)
            {
                Problem("AnnounceLead contradicts ScreenNameSpeech.Never: the first part of such a screen's text names it when the player returns.");
            }

            if (ScreenNameInside != null && BackCompanionName == null)
            {
                Problem("ScreenNameInside needs BackCompanionName: the bar that stays while the pages change tells whether the player is inside.");
            }

            if (ScreenNameInside != null && ScreenNameSpeech != ScreenNameSpeech.Always)
            {
                Problem("ScreenNameInside contradicts a ScreenNameSpeech other than Always: the one shortens the name of a re-read, the other leaves it out.");
            }

            if (ScreenNameInside?.Length == 0 && AnnounceProperties.Count == 0 && AnnounceBody == null)
            {
                Problem("An empty ScreenNameInside needs AnnounceProperties or an AnnounceBody: the page's own first words name it then.");
            }

            if (IntroductionWaitsForContent)
            {
                if (ReannounceOnPropertyChange.Count == 0)
                {
                    Problem("IntroductionWaitsForContent needs ReannounceOnPropertyChange; no change would ever complete the introduction.");
                }

                if (AnnounceProperties.Count == 0 && AnnounceBody == null)
                {
                    Problem("IntroductionWaitsForContent needs declared content (AnnounceProperties or AnnounceBody) to wait for.");
                }

                if (ReannounceRestartsScreen)
                {
                    Problem("IntroductionWaitsForContent contradicts ReannounceRestartsScreen, which speaks the whole screen as at attach.");
                }
            }

            if (EnterPressesMainRow && ((CustomListSource == null && PopupListSource == null) || SuppressEnterActivation))
            {
                Problem("EnterPressesMainRow needs a CustomListSource or PopupListSource, whose rows can be marked, and contradicts SuppressEnterActivation.");
            }

            if (_hasMainRow && CustomListSource == null && PopupListSource == null)
            {
                Problem("HasMainRow needs a CustomListSource or PopupListSource, whose rows can be marked.");
            }

            if (DoneButton != null && (!SuppressEnterActivation || IsOverlay))
            {
                Problem("DoneButton is what the game's own Enter presses: it needs SuppressEnterActivation, and is dead on an overlay.");
            }

            if (DoneButton != null && (DoneButton.EnabledProperty == null) == (DoneButton.DisabledProperty == null))
            {
                Problem("DoneButton needs one flag: EnabledProperty or DisabledProperty, and not both.");
            }

            if (PopupConfirmedAnnouncement != null && !SuppressEnterActivation)
            {
                Problem("PopupConfirmedAnnouncement needs SuppressEnterActivation: it speaks when the game's own Enter closes the popup.");
            }

            if (PopupClosedText != null && (PopupConfirmedAnnouncement != null || PopupCanceledAnnouncement != null))
            {
                Problem("PopupClosedText speaks at every close; PopupConfirmedAnnouncement and PopupCanceledAnnouncement are dead beside it.");
            }

            if (PopupClosedRow != null && PopupClosedText == null)
            {
                Problem("PopupClosedRow needs PopupClosedText: the cursor must not move without a word.");
            }

            if (RowToBeginAt != null && CustomListSource == null)
            {
                Problem("RowToBeginAt needs a CustomListSource, whose rows have identities.");
            }

            if (ChildViewModelProperties.Count > 0 && ReannounceOnPropertyChange.Count == 0
                && TextEchoProperty == null && AutoPopups == null && OverlaySession == null && TabChangeProperty == null)
            {
                Problem("ChildViewModelProperties route change events, but nothing consumes them "
                    + "(ReannounceOnPropertyChange, TextEchoProperty, AutoPopups, TabChangeProperty, or an OverlaySession whose flag is a child's).");
            }

            foreach ((_, ScreenDescriptor standIn) in StandIns ?? Array.Empty<(Func<object, LogService, bool>, ScreenDescriptor)>())
            {
                standIn.Validate(problems, prefix + "StandIns: ");
            }

            OverlaySession?.Descriptor.Validate(problems, prefix + "OverlaySession: ");
            ActivationPopupDescriptor?.Validate(problems, prefix + "ActivationPopupDescriptor: ");
            if (AutoPopups != null)
            {
                foreach ((string property, _, ScreenDescriptor popup) in AutoPopups)
                {
                    popup.Validate(problems, prefix + "AutoPopups: ");
                    if (!popup.PopupFlagOnHost && !ChildViewModelProperties.Contains(property))
                    {
                        Problem($"AutoPopups: '{property}' shows by a flag of its own, and nothing tells the screen of it: "
                            + "ChildViewModelProperties has to name it too.");
                    }
                }
            }
        }
    }

    /// <summary>When a screen speaks its own name (ScreenDescriptor.ScreenNameSpeech).</summary>
    public enum ScreenNameSpeech
    {
        /// <summary>When it opens, on every declared change, and on every re-read of the screen text.</summary>
        Always,

        /// <summary>
        /// When it opens and on re-reads (Home, Up past the first row), never on a
        /// declared change — the board game's turn switches (round 90).
        /// </summary>
        NotOnChanges,

        /// <summary>
        /// Only when it opens, or returns after something closed over it — never on a
        /// change or a re-read: conversations (round 91), where the speaker's name
        /// leads every line.
        /// </summary>
        OnOpenOnly,

        /// <summary>
        /// Never: the name is for the logs, and the screen's own text names it. Game
        /// menus (round 94, the user's decision): the sighted panel shows the game's
        /// title ("Town Center") or, untitled, just the description; "Menu" was the mod's
        /// word. Opening, changes and re-reads speak the content alone; coming back
        /// speaks its first part (the title, or the description of an untitled menu).
        /// </summary>
        Never,
    }

    /// <summary>
    /// How to drive a tabbed options host. Defaults match the game's OptionsVM API
    /// (SelectNextCategory, SelectPreviousCategory, GetActiveCategory, CategoryIndex; v1.5.7).
    /// The active category is narrated via OptionCategorySourceFactory when it has the
    /// grouped shape; otherwise it announces as not yet narrated.
    /// </summary>
    public sealed class TabbedOptionsDescriptor
    {
        public string ActiveCategoryMethod { get; set; } = "GetActiveCategory";

        public string NextTabMethod { get; set; } = "SelectNextCategory";

        public string PreviousTabMethod { get; set; } = "SelectPreviousCategory";

        /// <summary>The property whose change says that the tab turned, on whichever key: the game's Q and E turn it too.</summary>
        public string TabChangeProperty { get; set; } = "CategoryIndex";

        /// <summary>Property on the category ViewModel holding its display name.</summary>
        public string CategoryNameProperty { get; set; } = "Name";
    }
}
