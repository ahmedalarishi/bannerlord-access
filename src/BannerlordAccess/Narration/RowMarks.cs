using System;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// What kind of row this is, beyond its text (round 95, the user's design: rows say
    /// their "browsing type" the way a screen reader names a heading or a submenu). A
    /// source declares the marks per row (ListSource.MarksAt, PanelRow's marks); the
    /// navigator says the word after the row's text and steps between headings on the
    /// heading key. Flags, so a new kind is one member and one word.
    /// </summary>
    [Flags]
    public enum RowMarks
    {
        None = 0,

        /// <summary>A heading over the rows that follow: read "Finances, heading"; a stop for the heading key.</summary>
        Heading = 1,

        /// <summary>
        /// A row that opens a section while carrying data of its own, the section's name
        /// leading its text ("Your troops, 47 of 60: Polmarc, 1"): a stop for the heading key, with
        /// no added word.
        /// </summary>
        SectionStart = 2,

        /// <summary>Right on this row opens another list in place: read "Polmarc's Party, submenu".</summary>
        Submenu = 4,

        /// <summary>
        /// The row that stands for the screen's one big button (the smithy's Forge): Shift
        /// plus Enter presses it from any row of the list (round 122, the user's wish).
        /// </summary>
        MainAction = 8,

        /// <summary>
        /// Left and Right move along a scale here, such as an amount, a slider or one of many
        /// looks: they go on while they are held (round 149). Without the mark a press is one
        /// step, as on a switch, which would flicker, on a tab, and where a key opens something.
        /// No word is said for it.
        /// </summary>
        Scale = 16,

        /// <summary>
        /// The game answers a press here with a line of its own: its message log says it when a
        /// party is dismissed from an army (round 160). What was being read stops before the press,
        /// and what the row has to say waits behind the game's line, as on the main action. No word
        /// is said for it.
        /// </summary>
        AnsweredByTheGame = 32,
    }
}
