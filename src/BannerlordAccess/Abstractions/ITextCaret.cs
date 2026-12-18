namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The game's text field that has the keyboard (round 150): what it shows, where its cursor
    /// stands and what is selected, read afresh on every call. The game moves the cursor
    /// itself, with the arrows, Home and End; the mod only reads where it went. The tests set
    /// the field.
    /// </summary>
    public interface ITextCaret
    {
        /// <summary>The field in front that has the keyboard, as it stands now; null where none has.</summary>
        CaretState? Read();
    }
}
