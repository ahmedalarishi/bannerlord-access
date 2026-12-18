namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The game's text field that has the keyboard (round 150): what it shows, where its cursor
    /// stands and what is selected, read afresh on every call. The game moves the cursor
    /// itself with the arrows, and the mod reads where it went. Home and End are the mod's
    /// (round 151): it puts the cursor at an end itself. The tests set the field.
    /// </summary>
    public interface ITextCaret
    {
        /// <summary>The field in front that has the keyboard, as it stands now; null where none has.</summary>
        CaretState? Read();

        /// <summary>
        /// Puts the cursor of the field that has the keyboard at its start or past its last
        /// letter, as the game's own Home and End do right after an arrow. Selecting, the
        /// selection reaches from where it began, or from the cursor where none was, to there;
        /// else none is left. False where no field has the keyboard, or where it could not be done.
        /// </summary>
        bool JumpToAnEnd(bool toTheEnd, bool selecting);
    }
}
