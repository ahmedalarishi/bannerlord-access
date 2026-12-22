using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using static BannerlordAccess.Services.KeyChord;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a player can do with a key on any menu or screen. The game's own menus are made
    /// for the mouse, so most of these keys are free there; docs/KEYS.md says which are not.
    /// </summary>
    internal static class ScreenActions
    {
        private static readonly KeyActionList Here = new KeyActionList(KeyPlace.Screen);

        /// <summary>The arrows act as they go down, and go on while they are held (round 149, the owner's wish).</summary>
        private const KeyReads AndGoesOn = KeyReads.WentDown | KeyReads.Held;

        internal static readonly KeyAction NextRow = Here.Mod(
            "NextRow", "Next row", "Goes to the row below, and on while the key is held.", AndGoesOn, Key.Down);

        internal static readonly KeyAction PreviousRow = Here.Mod(
            "PreviousRow", "Previous row",
            "Goes to the row above, and on while the key is held. From the first row it reads the screen's own text.", AndGoesOn, Key.Up);

        internal static readonly KeyAction StepBack = Here.Mod(
            "StepBack", "Step back",
            "Takes the choice before, or lowers a value, an amount or a slider on while the key is held. It also closes a group or a row's panel.",
            AndGoesOn, Key.Left);

        internal static readonly KeyAction StepForward = Here.Mod(
            "StepForward", "Step forward",
            "Takes the next choice, or raises a value, an amount or a slider on while the key is held. It also opens a group or a row's panel.",
            AndGoesOn, Key.Right);

        // With Shift and with Ctrl the step is bigger on the screens that count an amount
        // (round 66, the user's design for the gold of a barter). On every other screen it
        // stays the step of the arrow alone.
        internal static readonly KeyAction BigStepBack = Here.Mod(
            "BigStepBack", "Big step back",
            "Where a row holds an amount, a bigger step down: a hundred in a barter, ten in a transfer of troops, all the way in the smithy.",
            AndGoesOn, Shift(Key.Left));

        internal static readonly KeyAction BigStepForward = Here.Mod(
            "BigStepForward", "Big step forward",
            "Where a row holds an amount, a bigger step up: a hundred in a barter, ten in a transfer of troops, all the way in the smithy.",
            AndGoesOn, Shift(Key.Right));

        internal static readonly KeyAction BiggestStepBack = Here.Mod(
            "BiggestStepBack", "Biggest step back",
            "Where a row holds an amount, the biggest step down: a thousand in a barter, all the way in a transfer of troops and in the smithy.",
            AndGoesOn, Ctrl(Key.Left));

        internal static readonly KeyAction BiggestStepForward = Here.Mod(
            "BiggestStepForward", "Biggest step forward",
            "Where a row holds an amount, the biggest step up: a thousand in a barter, all the way in a transfer of troops and in the smithy.",
            AndGoesOn, Ctrl(Key.Right));

        internal static readonly KeyAction ScreenText = Here.Mod(
            "ScreenText", "The screen's own text", "Goes above the first row and reads what stands there: a title, a question, an article.", Key.Home);

        internal static readonly KeyAction LastRow = Here.Mod(
            "LastRow", "Last row", "Goes to the last row.", Key.End);

        /// <summary>
        /// The smithy's key since round 122, the owner's choice there; a key of every screen
        /// since round 150, when character creation's panel came to be read by it too, and since
        /// round 160 a child's education and an offer of marriage. A screen without such numbers
        /// leaves it silent.
        /// </summary>
        internal static readonly KeyAction Summary = Here.Mod(
            "Summary", "The screen's numbers",
            "Reads in one line the numbers the screen shows all the time: the smithy's weapon, in character creation the panel of your choices, in a child's education what the child has, and on an offer of marriage the two people.",
            Key.F1);

        /// <summary>
        /// The game reads Enter too, and as it comes up: so the mod acts then, on what it went
        /// down on (round 96). A screen that takes the keys of every screen has it alone (round
        /// 150): on a battle's deployment screen the game opened its event log on the release
        /// of the Enter that began the battle.
        /// </summary>
        internal static readonly KeyAction Confirm = Here.Mod(
            "Confirm", "Confirm", "Activates the row, as the key comes up. On some screens it is the game's own confirm.",
            KeyReads.WentDown | KeyReads.CameUp | KeyReads.Held, TakenIn(KeyMode.Screen, Key.Enter), TakenIn(KeyMode.Screen, Key.NumpadEnter));

        /// <summary>
        /// In a menu that waits, such as a siege's, the game has Space for its time key. On a row
        /// there it is the mod's alone (round 158, the owner's choice): the press that chose, or
        /// was refused, had stopped time or run it as well, and nothing said so. On a story
        /// notice's button it acts as it comes up (round 159): the conversation behind reads that.
        /// </summary>
        internal static readonly KeyAction Activate = Here.Mod(
            "Activate", "Activate the row", "Activates the row, or switches it.",
            KeyReads.WentDown | KeyReads.CameUp | KeyReads.Held, TakenIn(KeyMode.WaitRow, Key.Space));

        /// <summary>
        /// The user's choice in round 70: the one that works also where U is the game's. And in
        /// round 147: where Space moves things, the game's own Ctrl counts for it.
        /// </summary>
        internal static readonly KeyAction SecondAction = Here.Mod(
            "SecondAction", "Second action",
            "Does the row's second action, where it has one, such as locking a weapon in the smithy. On the party screen and in a trade it moves the whole stack.",
            Ctrl(Key.Space));

        /// <summary>U is bound on no panel of the game's, but in a campaign's scene it is the fleet key (round 70).</summary>
        internal static readonly KeyAction SecondActionByLetter = Here.Mod(
            "SecondActionByLetter", "Second action, by a letter",
            "Does the row's second action, such as putting on a thing you carry. On a screen that comes up in a scene the letter stays the game's.", Key.U);

        /// <summary>What the mouse shows over a row.</summary>
        internal static readonly KeyAction Details = Here.Mod(
            "Details", "Details of the row", "Reads what the mouse would show over the row.", Key.Period);

        /// <summary>
        /// Round 63. The game leaves Period alone on its panels. Its keys take no notice of Ctrl,
        /// so Ctrl with a letter that it does bind there would have done both.
        /// </summary>
        internal static readonly KeyAction EncyclopediaPage = Here.Mod(
            "EncyclopediaPage", "Encyclopedia page", "Opens the encyclopedia page of the person or troop on the row.", Ctrl(Key.Period));

        internal static readonly KeyAction NextTab = Here.Mod(
            "NextTab", "Next tab", "Goes to the next tab or category.", Key.Tab);

        internal static readonly KeyAction PreviousTab = Here.Mod(
            "PreviousTab", "Previous tab", "Goes to the tab or category before.", Shift(Key.Tab));

        /// <summary>
        /// The user's design in round 95. No panel of the game's binds H in v1.5.7, only the
        /// multiplayer scoreboard and the photo mode.
        /// </summary>
        internal static readonly KeyAction NextHeading = Here.Mod(
            "NextHeading", "Next heading", "Goes to the next heading.", Key.H);

        internal static readonly KeyAction PreviousHeading = Here.Mod(
            "PreviousHeading", "Previous heading", "Goes to the heading before.", Shift(Key.H));

        /// <summary>Not Tab, which is the game's own "leave" on a menu. The game binds Slash nowhere.</summary>
        internal static readonly KeyAction NextPanel = Here.Mod(
            "NextPanel", "Next panel, or search",
            "Moves between a screen's panels, and from a menu on to the map's notices. In the encyclopedia it opens the search. At a board game it switches between the board and its controls.",
            KeyReads.WentDown | KeyReads.CameUp, Key.Slash);

        /// <summary>The keys count: the first is the first answer.</summary>
        internal static readonly KeyAction Answer = Here.Mod(
            "Answer", "Choose an answer", "Chooses that answer in a conversation.",
            Key.D1, Key.D2, Key.D3, Key.D4, Key.D5, Key.D6, Key.D7, Key.D8, Key.D9);

        /// <summary>
        /// Round 153, the owner's word on the plan of the keys a player can change. The game
        /// reads Backspace in the encyclopedia, to go back, and in its text fields: no row there
        /// has a default to put back, and in a text field the field keeps it.
        /// </summary>
        internal static readonly KeyAction PutBack = Here.Mod(
            "PutBack", "Put the default back", "On the Controls tab of the mod's options, gives the key on the row its default again.", Key.BackSpace);

        internal static readonly KeyAction Back = Here.Game(
            "Back", "Back", "The game's own back or cancel. It also closes the mod's own screens.",
            KeyReads.WentDown | KeyReads.CameUp, Key.Escape);

        internal static IReadOnlyList<KeyAction> All => Here.All;
    }
}
