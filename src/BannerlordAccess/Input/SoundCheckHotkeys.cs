using System;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// The sound check's key, anywhere in the game (round 100, step 1a of the sound engine).
    /// The check itself is <c>Audio.SoundCheck</c>; this table only hears the key.
    /// </summary>
    internal sealed class SoundCheckHotkeys
    {
        private readonly KeyReader _keys;
        private readonly Action _runSoundCheck;

        internal SoundCheckHotkeys(KeyReader keys, Action runSoundCheck)
        {
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _runSoundCheck = runSoundCheck ?? throw new ArgumentNullException(nameof(runSoundCheck));
        }

        public void Tick()
        {
            if (_keys.WentDown(AnywhereActions.SoundCheck))
            {
                _runSoundCheck();
            }
        }
    }
}
