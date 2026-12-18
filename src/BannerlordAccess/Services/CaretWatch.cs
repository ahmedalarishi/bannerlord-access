using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Says what a key did to the cursor of the game's text field that has the keyboard (round
    /// 150). The game moves the cursor itself, but for Home and End, with which the mod puts it
    /// at an end (round 151); this compares the field with how it stood in the frame before,
    /// and says the change in CaretWords. A key of the field that moved nothing still says
    /// where the cursor stands, as NVDA does at either end of a field. A change of the text is
    /// the echo's to say, and this stays quiet.
    /// </summary>
    internal sealed class CaretWatch
    {
        /// <summary>
        /// How many frames a key of the field waits for the game to move the cursor. The game
        /// handles the key in the frame it went down, before the mod's turn or after it.
        /// </summary>
        internal const int FramesForTheGame = 2;

        private readonly ITextCaret _caret;
        private readonly IScreenReaderService _speech;

        /// <summary>The field as it stood in the frame before: only to see what changed, never said as it stands now.</summary>
        private CaretState? _before;

        /// <summary>The kind of the last key of the field, for the moves the game makes while it is held.</summary>
        private CaretMove _move = CaretMove.Letter;

        /// <summary>The frames a key of the field still waits for the game; 0 where none waits.</summary>
        private int _waiting;

        internal CaretWatch(ITextCaret caret, IScreenReaderService speech)
        {
            _caret = caret ?? throw new ArgumentNullException(nameof(caret));
            _speech = speech ?? throw new ArgumentNullException(nameof(speech));
        }

        /// <summary>Whether a text field of the game has the keyboard.</summary>
        internal bool IsInATextBox => _caret.Read() != null;

        /// <summary>A key of the field went down. What it moves is said as the game moves it; where it moves nothing, where the cursor stands.</summary>
        internal void Pressed(CaretMove move)
        {
            _move = move;
            _waiting = FramesForTheGame;
        }

        /// <summary>Home or End went down, with Shift or without: the cursor goes to that end, and what that changed is said, as for any key of the field.</summary>
        internal void JumpToAnEnd(bool toTheEnd, bool selecting)
        {
            Pressed(selecting ? CaretMove.Select : CaretMove.Letter);
            _caret.JumpToAnEnd(toTheEnd, selecting);
        }

        /// <summary>Every frame, after the keys.</summary>
        internal void Tick()
        {
            CaretState? now = _caret.Read();
            CaretState? before = _before;
            _before = now;
            if (now == null || before == null || now.Text != before.Text)
            {
                // No field, a field that just came up, or a text that changed: the screen and
                // the echo say those.
                _move = CaretMove.Letter;
                _waiting = 0;
                return;
            }

            string? words = CaretWords.Change(before, now, _move);
            if (words == null && _waiting > 0)
            {
                _waiting--;
                if (_waiting == 0)
                {
                    words = CaretWords.Unchanged(now, _move);
                }
            }

            if (words != null)
            {
                _waiting = 0;
                _speech.Announce(words, AnnouncementPriority.Interrupt);
            }
        }
    }
}
