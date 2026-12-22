using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The picture of a story notice with its buttons (SceneWidget and SceneNotification.xml, read
    /// from the game's code, v1.5.7). It alone knows whether a button was pressed: the click on
    /// either one puts the picture into its last state at once, in which a click anywhere closes
    /// and no button can be clicked, and only then the view model is told. The flags of the
    /// buttons, which go and come with every notice, start it anew before the next one is up.
    /// </summary>
    internal sealed class FakeSceneWidget : IMovieButtons
    {
        private readonly FakeSceneNotification _notice;
        private object? _pressedOn;

        public FakeSceneWidget(FakeSceneNotification notice)
        {
            _notice = notice;
        }

        /// <summary>The buttons that were pressed as with the mouse, in order.</summary>
        public List<string> Pressed { get; } = new List<string>();

        /// <summary>A later version of the game has given its buttons other names.</summary>
        public bool KnowsNoSuchButton { get; set; }

        public bool LeaveClickOn(string buttonId) => false;

        public bool? CanBeClicked(string buttonId)
        {
            if (KnowsNoSuchButton)
            {
                return null;
            }

            bool isThere = buttonId == "AffirmativeButton" ? _notice.IsButtonOkShown : buttonId == "CancelButton" && _notice.IsButtonCancelShown;
            return _notice.IsShown && isThere && !IsInItsLastState;
        }

        public bool Press(string buttonId)
        {
            if (CanBeClicked(buttonId) != true)
            {
                return false;
            }

            Pressed.Add(buttonId);
            _pressedOn = _notice.AffirmativeHint;
            try
            {
                if (buttonId == "AffirmativeButton")
                {
                    _notice.ExecuteAffirmativeProcess();
                }
                else
                {
                    _notice.ExecuteNegativeProcess();
                }

                return true;
            }
            catch (System.InvalidOperationException)
            {
                return false;
            }
        }

        /// <summary>Each notice has a tooltip of its own, so it tells one notice from the next.</summary>
        private bool IsInItsLastState => _pressedOn != null && ReferenceEquals(_pressedOn, _notice.AffirmativeHint);
    }
}
