using System;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// One sound system's wait for the sound output (round 125). The path beacon, the
    /// sweep and the hearing quiz each need the output before they sound, and each asks
    /// for it where it is first needed, so that a player who has every cue switched off never
    /// has the sound library in the game's process. Until this round each of the three
    /// had the asking, and what it keeps of the answer, in code of its own. The options
    /// screen's sound preview asks too and keeps nothing of the answer: it has no wait.
    ///
    /// It asks once at a time: while an answer is owed, another asking is not passed on,
    /// and whoever asked first is the one told. It knows how its last asking ended, and
    /// it tells the asker after it knows, so that what the asker does next may ask how
    /// things stand.
    ///
    /// Whether the output is open is the output's to say: every asking goes to it, also
    /// one that comes after a yes. A system that sounds on every frame reads
    /// <see cref="IsReady"/> and does not ask again; one that needs the output now and
    /// then asks each time.
    ///
    /// An asking has one end. One that throws has ended without an output: the asker is
    /// told so, as when the output did not open, and the exception goes on to the
    /// caller. A second answer to the same asking is dropped. So no system is left
    /// waiting for an answer that will never come, and none is told twice.
    ///
    /// For the game's thread only, like the systems that use it.
    /// </summary>
    internal sealed class OutputWait
    {
        private readonly Action<Action<bool>> _ensureSoundOutput;

        /// <param name="ensureSoundOutput">Opens the sound output if it is not open, and calls back with whether it is.</param>
        public OutputWait(Action<Action<bool>> ensureSoundOutput)
        {
            _ensureSoundOutput = ensureSoundOutput ?? throw new ArgumentNullException(nameof(ensureSoundOutput));
        }

        /// <summary>The output was there when this wait's last asking ended.</summary>
        public bool IsReady { get; private set; }

        /// <summary>It has been asked for, and the answer has not come.</summary>
        public bool IsAsked { get; private set; }

        /// <summary>The last asking ended without an output. The next asking forgets it.</summary>
        public bool HasFailed { get; private set; }

        /// <summary>Asks for the output, unless an answer is still owed.</summary>
        /// <param name="whenEnded">Told whether the output is there: during this call when it is open already, later when it had to be opened first.</param>
        public void Ask(Action<bool>? whenEnded = null)
        {
            if (IsAsked)
            {
                return;
            }

            IsAsked = true;
            HasFailed = false;
            bool ended = false;
            void End(bool opened)
            {
                if (ended)
                {
                    return;
                }

                ended = true;
                IsAsked = false;
                IsReady = opened;
                HasFailed = !opened;
                whenEnded?.Invoke(opened);
            }

            try
            {
                _ensureSoundOutput(End);
            }
            catch
            {
                // Nothing will answer an asking that could not be made, so it ends here.
                // Nothing is swallowed: the exception goes on to whoever asked.
                End(false);
                throw;
            }
        }
    }
}
