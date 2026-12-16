using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// The sound check's key: F11, anywhere in the game (round 100, step 1a of the sound
    /// engine). F11 is bound in no single-player key category of v1.5.7; the game's only
    /// use of it is a multiplayer poll. The check itself is <c>Audio.SoundCheck</c>; this
    /// table only hears the key.
    /// </summary>
    internal sealed class SoundCheckHotkeys
    {
        private readonly IInputSource _input;
        private readonly Action _runSoundCheck;

        public SoundCheckHotkeys(IInputSource input, Action runSoundCheck)
        {
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _runSoundCheck = runSoundCheck ?? throw new ArgumentNullException(nameof(runSoundCheck));
        }

        public void Tick()
        {
            // With Control held, F11 is the options screen's key; with Control and Shift it
            // is the hearing quiz's (round 120). With Shift alone it is nobody's.
            if (!_input.IsKeyPressed(Key.F11))
            {
                return;
            }

            bool withAnother = _input.IsKeyDown(Key.LeftControl) || _input.IsKeyDown(Key.RightControl)
                || _input.IsKeyDown(Key.LeftShift) || _input.IsKeyDown(Key.RightShift);
            if (!withAnother)
            {
                _runSoundCheck();
            }
        }
    }
}
