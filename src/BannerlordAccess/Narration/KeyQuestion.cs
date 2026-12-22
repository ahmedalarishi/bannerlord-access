using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// A question of the mod's own that Enter or Escape answers, on a screen of the mod's own.
    /// While it is asked every other key of the mod rests. The answer counts once every key is
    /// up again (<see cref="KeyCapture"/>), so the key that gave it neither closes the screen nor
    /// comes up in the game. Any other key says the question again.
    ///
    /// The Controls tab asked the first ones (round 153); on its own since round 158.
    /// </summary>
    internal sealed class KeyQuestion
    {
        private readonly KeyCapture _capture;
        private readonly KeyModes _modes;
        private string _words = string.Empty;
        private Func<string>? _yes;
        private Func<string>? _no;

        /// <param name="keyboard">The keyboard, where the answer is waited for.</param>
        /// <param name="modes">The modes the key tables are read with: they all rest while a question is asked.</param>
        internal KeyQuestion(IInputSource keyboard, KeyModes modes)
        {
            _capture = new KeyCapture(keyboard ?? throw new ArgumentNullException(nameof(keyboard)));
            _modes = modes ?? throw new ArgumentNullException(nameof(modes));
        }

        /// <summary>What is asked about, for the log; null while nothing is asked.</summary>
        internal string? About { get; private set; }

        internal bool IsAsked => About != null;

        /// <summary>Asks, and gives back the words to say.</summary>
        /// <param name="yes">What Enter does; it gives back what to say.</param>
        /// <param name="no">What Escape does; it gives back what to say.</param>
        internal string Ask(string about, string words, Func<string> yes, Func<string> no)
        {
            About = about;
            _words = words;
            _yes = yes;
            _no = no;
            _capture.Start();
            _modes.IsChoosingAKey = true;
            return words;
        }

        /// <summary>One frame: what to say once a key was pressed, and null while the question waits.</summary>
        internal string? Tick()
        {
            if (!IsAsked || !(_capture.Tick() is KeyChord pressed))
            {
                return null;
            }

            Func<string>? answer = IsKeyOf(ScreenActions.Confirm, pressed) ? _yes : IsKeyOf(ScreenActions.Back, pressed) ? _no : null;
            if (answer == null)
            {
                _capture.Start();
                return _words;
            }

            Stop();
            return answer();
        }

        /// <summary>Asks no longer, and gives the mod its keys back.</summary>
        internal void Stop()
        {
            About = null;
            _yes = null;
            _no = null;
            _capture.Stop();
            _modes.IsChoosingAKey = false;
        }

        /// <summary>Whether the key pressed is one of the action's, whatever was held with it: Enter and Escape are the screens' own.</summary>
        internal static bool IsKeyOf(KeyAction action, KeyChord pressed) => action.Defaults.Any(chord => chord.Key == pressed.Key);
    }
}
