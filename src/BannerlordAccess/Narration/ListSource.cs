using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Live accessors over a navigable list. Every read goes through these delegates at call
    /// time — game state is never cached, because stale speech is worse than no speech.
    /// </summary>
    public sealed class ListSource
    {
        public ListSource(
            Func<int> count,
            Func<int, string> textAt,
            Func<int, bool> isDisabledAt,
            Func<int, bool> isHiddenAt,
            Action<int> activateAt,
            Func<int, object?>? itemAt = null,
            Func<int, int, string?>? adjustAt = null,
            Func<int, string?>? disabledReasonAt = null,
            Func<int, string?>? alternateAt = null,
            Func<int, string?>? activateForResultAt = null,
            Func<int, string?>? activationRefusalAt = null,
            Action<int>? focusAt = null,
            Func<int, int>? focusIndexAfterRebuild = null,
            Func<int, string?>? popupOutcomeAt = null,
            Func<int, string?>? detailsAt = null,
            Func<int, RowMarks>? marksAt = null,
            Action? leave = null,
            Func<IReadOnlyList<object?>?>? identities = null,
            Func<int, string?>? soundAt = null,
            Func<string?>? whatHappened = null,
            Func<IReadOnlyList<RowMarks>>? allMarks = null,
            Func<int, string?>? putBackAt = null,
            Func<int, Func<string?>?>? enterAt = null,
            Func<int, RowStock?>? stockAt = null,
            Func<object?>? whichList = null)
        {
            Count = count;
            TextAt = textAt;
            IsDisabledAt = isDisabledAt;
            IsHiddenAt = isHiddenAt;
            ActivateAt = activateAt;
            ItemAt = itemAt;
            AdjustAt = adjustAt;
            DisabledReasonAt = disabledReasonAt;
            AlternateAt = alternateAt;
            ActivateForResultAt = activateForResultAt;
            ActivationRefusalAt = activationRefusalAt;
            FocusAt = focusAt;
            FocusIndexAfterRebuild = focusIndexAfterRebuild;
            PopupOutcomeAt = popupOutcomeAt;
            DetailsAt = detailsAt;
            MarksAt = marksAt;
            Leave = leave;
            Identities = identities;
            SoundAt = soundAt;
            WhatHappened = whatHappened;
            AllMarks = allMarks;
            PutBackAt = putBackAt;
            EnterAt = enterAt;
            StockAt = stockAt;
            WhichList = whichList;
        }

        public Func<int> Count { get; }

        public Func<int, string> TextAt { get; }

        public Func<int, bool> IsDisabledAt { get; }

        public Func<int, bool> IsHiddenAt { get; }

        public Action<int> ActivateAt { get; }

        /// <summary>Live access to the underlying item object, for item-level announcements.</summary>
        public Func<int, object?>? ItemAt { get; }

        /// <summary>
        /// (index, direction) → announcement, or null when nothing happened. Custom sources
        /// use this for Left/Right semantics beyond value adjustment — drilling into and
        /// out of grouped lists (save groups → saves).
        /// </summary>
        public Func<int, int, string?>? AdjustAt { get; }

        /// <summary>
        /// WHY an item is disabled (the tooltip a sighted player would hover for), read
        /// only for disabled items; null or empty keeps the plain ", disabled" suffix.
        /// </summary>
        public Func<int, string?>? DisabledReasonAt { get; }

        /// <summary>
        /// The row's own U handling (round 66): index → announcement, or null to fall
        /// back to the descriptor's ItemAlternateAction. Rows built in a source closure
        /// can consult the HOST here (the trade screen's equipment-set mode), which a
        /// descriptor-level per-item delegate cannot.
        /// </summary>
        public Func<int, string?>? AlternateAt { get; }

        /// <summary>
        /// Space with a spoken outcome (round 68): index → what happened ("Bookmarked.",
        /// "Moved to C4."), or null to fall through to the plain ActivateAt path. The
        /// outcome is the feedback — the list may change shape underneath (a board's
        /// move list collapsing back to its pawns), which the live navigator absorbs.
        /// </summary>
        public Func<int, string?>? ActivateForResultAt { get; }

        /// <summary>
        /// Why Space does nothing on this ENABLED row right now (round 89): no button for
        /// it on the sighted screen ("No action here.", the clan screen's own party), or
        /// the game's reason for a button it disables. Null lets the activation run. A
        /// refusal is spoken at once, without the activation click, and nothing is run —
        /// unlike a disabled row, the row itself stays a normal row while browsing.
        /// </summary>
        public Func<int, string?>? ActivationRefusalAt { get; }

        /// <summary>
        /// What landing on a row means to the game (round 90): the clan screen's rows
        /// each select themselves through their own method (a member, a party, a fief),
        /// so the game's selection follows the cursor the way a sighted click does. Runs
        /// wherever the cursor lands on a row, beside the descriptor's ItemFocusMethod.
        /// </summary>
        public Action<int>? FocusAt { get; }

        /// <summary>
        /// Where the cursor stands after Left or Right rebuilds the list
        /// (AdjustRebuildsList), or Space (ActivateRebuildsList, round 118: the first
        /// action of a party's popup), given the index it stood on: the row a panel opened from
        /// (Left out of a clan panel), the same index when a value changed in place (the
        /// wage limit), or -1 for the header — the default when absent.
        /// </summary>
        public Func<int, int>? FocusIndexAfterRebuild { get; }

        /// <summary>
        /// Which list it shows now, where it shows one after another in the same place (round 163):
        /// the game's name for a menu, which it turns into the next one, or what a list in another
        /// list's place is open for. The cursor's row is one of the list it was set down in. Once
        /// another is there, the cursor is on no row and stands above the first: a garrison that
        /// sallied out put "Surrender." where the row under the cursor had been. And the row that a
        /// key brings the cursor to is another one then, also where it has the same place: the third
        /// party of an army stood sixth, and so did the first action of its popup, which was not
        /// said. Null, the delegate or its answer: it is the same list as ever.
        /// </summary>
        public Func<object?>? WhichList { get; }

        /// <summary>
        /// What happened, read live after an embedded popup this row opened closed on the
        /// game's Enter (round 91): the clan role row says "Gudra the Shieldmaiden assigned
        /// as Scout." from the role's state after the game assigned it. Null falls back to
        /// the popup descriptor's PopupConfirmedAnnouncement.
        /// </summary>
        public Func<int, string?>? PopupOutcomeAt { get; }

        /// <summary>
        /// The rest of a long row, read after its name (TextAt) and after its disabled
        /// reason (round 92, the user's ask: a role candidate's card buried "disabled"
        /// behind its skill, effects and perks). Space on a disabled row says the name
        /// and the reason only. Null or empty when the row has no details.
        /// </summary>
        public Func<int, string?>? DetailsAt { get; }

        /// <summary>
        /// What kind of row this is (round 95, the user's design): a heading, the first
        /// row of a section, a row that opens another list on Right. The navigator says
        /// the word after the row's text and steps between headings on the heading key.
        /// Null when the list has plain rows only.
        /// </summary>
        public Func<int, RowMarks>? MarksAt { get; }

        /// <summary>
        /// The marks of all rows in one read, for the heading key, which looks for a row in
        /// the whole list (round 122). Null: MarksAt is asked row by row.
        /// </summary>
        public Func<IReadOnlyList<RowMarks>>? AllMarks { get; }

        /// <summary>
        /// What the list lets go of once the player's focus has left it (round 118): the
        /// settlement panel closes the party popup it opened, since the game holds its time
        /// still while that popup is open. Null when the list holds nothing open.
        /// </summary>
        public Action? Leave { get; }

        /// <summary>
        /// Who stands at each place right now (round 122). With it the cursor follows the
        /// row it stands on and not the place: in the smithy the last copy of a weapon goes,
        /// the bag's last entry takes its place, and Space must not melt that one down. All
        /// of them in one read, because a row is looked for in the whole list. A row without
        /// an identity of its own (null) is told by its place, but never taken for one that
        /// has an identity. Null, the delegate or its answer: the cursor is a place. Each
        /// answer is a list of its own, which the game does not change afterwards: the cursor
        /// keeps the last one, to know who stood around its row (round 147).
        /// </summary>
        public Func<IReadOnlyList<object?>?>? Identities { get; }

        /// <summary>
        /// The sound the game has for this row's button, by its name (round 122: the smithy's
        /// hammer). It is played once the press was taken, in place of the click.
        /// </summary>
        public Func<int, string?>? SoundAt { get; }

        /// <summary>
        /// What came of a press that the game answered with a question of its own (round 122:
        /// a weapon locked in the inventory is smelted inside the dialog's Yes). Asked on
        /// every frame while the list's screen is in front, so it only looks at a note of its
        /// own, and it answers once; null while there is nothing to tell.
        /// </summary>
        public Func<string?>? WhatHappened { get; }

        /// <summary>
        /// Backspace on a row (round 153): puts its default back, and says what came of it,
        /// where the row has a default: the keys of the mod's Controls tab. Null for a row
        /// without one, which leaves the key alone.
        /// </summary>
        public Func<int, string?>? PutBackAt { get; }

        /// <summary>
        /// What Enter does on the row itself (round 158), as something to run, which says what
        /// came of it or null. A row that has one has the key to itself even where the screen
        /// leaves Enter to the game: a barter's gold asks for its amount, and on every other row
        /// the game's Enter proposes the deal. Asked without being run, to know whose the key
        /// is. Null, the delegate or its answer: Enter is the screen's, as ever.
        /// </summary>
        public Func<int, Func<string?>?>? EnterAt { get; }

        /// <summary>
        /// How many a row holds, where Left and Right take them away and the last one takes the
        /// row with it (round 155): a stack of goods in a trade. The step that takes the last one
        /// then says all that went since its key was pressed. Null, the delegate or its answer:
        /// each step has the words that AdjustAt gives it.
        /// </summary>
        public Func<int, RowStock?>? StockAt { get; }
    }
}
