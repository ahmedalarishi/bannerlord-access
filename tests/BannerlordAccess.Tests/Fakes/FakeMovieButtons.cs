using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The buttons of a screen's movie, for a screen of which the mod only leaves the record of a
    /// click (ScreenDescriptor.PopupButton): it takes every record, and no button can be pressed.
    /// A story notice's buttons have a fake of their own (FakeSceneWidget).
    /// </summary>
    public sealed class FakeMovieButtons : IMovieButtons
    {
        /// <summary>The buttons on which the game's record of a click was left, in order.</summary>
        public List<string> ClicksLeftOn { get; } = new List<string>();

        public bool LeaveClickOn(string buttonId)
        {
            ClicksLeftOn.Add(buttonId);
            return true;
        }

        public bool? CanBeClicked(string buttonId) => null;

        public bool Press(string buttonId) => false;
    }
}
