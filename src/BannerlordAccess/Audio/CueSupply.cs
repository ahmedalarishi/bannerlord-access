using System;
using BannerlordAccess.Services;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// A sound system's own supply of cue sounds (round 125): which of the mod's cues it
    /// plays, their making, and whether they are there. The path beacon and the sweep
    /// each have one; until this round each had the same in code of its own.
    ///
    /// Making a cue's versions is 0.05 to 0.3 seconds of work, too long for a frame of
    /// the game. So the making is handed away from the game's thread, once for the cues
    /// the system has, and the system stays silent until <see cref="IsReady"/>. The
    /// cues are made into the mod's one <see cref="CueBank"/>: one that another system
    /// had made is there for this one too.
    ///
    /// A player may choose other cues (<see cref="Use"/>); they are made at the next
    /// <see cref="Prepare"/>. A name from a settings file is taken in any case and
    /// comes back as the mod spells it (<see cref="Known"/>).
    ///
    /// A making that fails is written to the log in the system's own words, on the
    /// thread it ran on, and thrown at nobody. The cues are then never ready, and the
    /// system does what it does without its sounds.
    /// </summary>
    internal sealed class CueSupply
    {
        private readonly CueBank _bank;
        private readonly LogService _log;
        private readonly string _owner;
        private readonly string _unmadeLine;
        private readonly Action<Action> _runElsewhere;

        // Replaced whole, never changed in place: a making that is under way keeps the
        // list it was handed.
        private string[] _cues;
        private bool _asked;

        /// <param name="bank">Where the cues are made into: the mod's one bank.</param>
        /// <param name="owner">The system as a warning names it: "the path beacon".</param>
        /// <param name="unmadeLine">The whole line for the log when the cues cannot be made.</param>
        /// <param name="cues">The cues the system plays until others are chosen.</param>
        /// <param name="runElsewhere">Where the cues are made. Left out, on a thread of the pool; the tests pass their own.</param>
        public CueSupply(
            CueBank bank,
            LogService log,
            string owner,
            string unmadeLine,
            string[] cues,
            Action<Action>? runElsewhere = null)
        {
            _bank = bank ?? throw new ArgumentNullException(nameof(bank));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));
            _unmadeLine = unmadeLine ?? throw new ArgumentNullException(nameof(unmadeLine));
            _cues = Own(cues);
            _runElsewhere = runElsewhere ?? (work => System.Threading.ThreadPool.QueueUserWorkItem(_ => work()));
        }

        /// <summary>Whether every cue the system has now has been made. Never waits.</summary>
        public bool IsReady
        {
            get
            {
                // Asked on every frame by a system that sounds: no memory is taken here.
                foreach (string cue in _cues)
                {
                    if (!_bank.IsPrepared(cue))
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>
        /// These are the system's cues from now on. Nothing is made here: they are made at
        /// the next <see cref="Prepare"/>.
        /// </summary>
        public void Use(params string[] cues)
        {
            _cues = Own(cues);
            _asked = false;
        }

        /// <summary>
        /// Has the system's cues made, away from the calling thread, unless that has been
        /// asked for since they were last chosen.
        /// </summary>
        public void Prepare()
        {
            if (_asked)
            {
                return;
            }

            _asked = true;
            CueBank bank = _bank;
            LogService log = _log;
            string line = _unmadeLine;
            string[] cues = _cues;
            _runElsewhere(() =>
            {
                try
                {
                    bank.Prepare(cues);
                }
                catch (Exception exception)
                {
                    log.Error(line, exception);
                }
            });
        }

        /// <summary>
        /// A cue sound's name as the mod has it, whatever case it was given in. A name
        /// that is no cue sound is not taken up: what was there before comes back, and the
        /// log says so.
        /// </summary>
        /// <param name="before">The cue the system has for this now.</param>
        /// <param name="forWhat">What the cue is for, as the warning names it: "on course".</param>
        public string Known(string? name, string before, string forWhat)
        {
            string? known = CueSounds.NameOf(name);
            if (known != null)
            {
                return known;
            }

            _log.Warn($"'{name}' is no cue sound of the mod's; {_owner} keeps {before} for {forWhat}.");
            return before;
        }

        /// <summary>A copy of a list of cues: the one the caller holds may change, and this one goes to another thread.</summary>
        private static string[] Own(string[] cues)
        {
            return (string[])(cues ?? throw new ArgumentNullException(nameof(cues))).Clone();
        }
    }
}
