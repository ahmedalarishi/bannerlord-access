namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The buttons of one of the game's movies, each found by the Id its prefab gives it (round
    /// 159). What a button does is as a rule a method of the screen's view model, and the mod calls
    /// that. This is for the buttons whose widget has a part in it: a popup that shuts itself
    /// unless the last click was on its button (round 154), and a story notice, whose picture
    /// keeps to itself which of its buttons can still be pressed.
    /// </summary>
    public interface IMovieButtons
    {
        /// <summary>Leaves the game's record of a click on the button, as a real click does, and only the record. False where it was not left.</summary>
        bool LeaveClickOn(string buttonId);

        /// <summary>Whether a click of the mouse would reach the button now; null where the movie has no button of that name.</summary>
        bool? CanBeClicked(string buttonId);

        /// <summary>
        /// Presses the button as a click of the mouse does: what its movie does at the click, and
        /// then what the view model does. False where it was not pressed.
        /// </summary>
        bool Press(string buttonId);
    }
}
