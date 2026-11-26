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
        /// leading its text ("Your troops: Polmarc, 1"): a stop for the heading key, with
        /// no added word.
        /// </summary>
        SectionStart = 2,

        /// <summary>Right on this row opens another list in place: read "Polmarc's Party, submenu".</summary>
        Submenu = 4,
    }
}
