using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Audio
{
    /// <summary>The ranks of the mod's sound systems, lowest first.</summary>
    internal enum SoundRank
    {
        /// <summary>Standing guidance: it sounds for as long as it is switched on (the path beacon).</summary>
        Guidance = 0,

        /// <summary>What the player has just asked for with a key (a sweep of what is around them).</summary>
        Asked = 1,

        /// <summary>A warning of something about to happen to the player (attacks, step 5 of the plan; none yet).</summary>
        Warning = 2,
    }

    /// <summary>
    /// The director (round 111, step 3 of the sound engine): who is heard when more than
    /// one of the mod's sound systems has something to say. The plan asked for it to
    /// arrive when two systems compete, with its rules written down. They are:
    ///
    ///  1. One stage. A system sounds only while nothing of a higher rank holds it.
    ///  2. The ranks: a warning, before what the player has just asked for, before
    ///     standing guidance (<see cref="SoundRank"/>).
    ///  3. A system takes the stage for a stated time, and the hold ends by itself when
    ///     that time is over. A system that fails, or is never ticked again (a paused
    ///     game), cannot silence the others for good.
    ///  4. A lower rank never takes the stage from a higher one: it is refused, and says
    ///     what it has to say in words or not at all.
    ///  5. Whoever is silenced comes back by itself the moment the stage is free.
    ///  6. Where the player has chosen to hear two systems together (the path beacon
    ///     during a sweep, round 121), the higher one takes no hold. It only asks whether
    ///     it may sound, so a warning still goes before both.
    ///
    /// It knows no system by name and plays nothing: each system asks it before it
    /// sounds. Two systems of one rank are not told apart yet (there is one of each);
    /// the later hold replaces the earlier. A budget of voices sounding at once is the
    /// next rule to come, with the first system that plays more than one sound at a time.
    /// </summary>
    internal sealed class SoundDirector
    {
        private readonly IClock _clock;
        private readonly DateTime[] _until = new DateTime[Enum.GetValues(typeof(SoundRank)).Length];

        public SoundDirector(IClock clock)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        /// <summary>The highest rank with a live hold, or none: for the log and the tests.</summary>
        public SoundRank? Holder
        {
            get
            {
                DateTime now = _clock.UtcNow;
                for (int rank = _until.Length - 1; rank >= 0; rank--)
                {
                    if (_until[rank] > now)
                    {
                        return (SoundRank)rank;
                    }
                }

                return null;
            }
        }

        /// <summary>
        /// Asks for the stage, for at most this long from now. False while a higher rank
        /// holds it: then nothing is taken. Taking again sets the hold to the new time.
        /// </summary>
        public bool Take(SoundRank rank, TimeSpan forAtMost)
        {
            if (!MaySound(rank))
            {
                return false;
            }

            _until[(int)rank] = forAtMost > TimeSpan.Zero ? _clock.UtcNow + forAtMost : DateTime.MinValue;
            return true;
        }

        /// <summary>Gives the stage back before the hold's time is over.</summary>
        public void Release(SoundRank rank)
        {
            _until[(int)rank] = DateTime.MinValue;
        }

        /// <summary>Whether a system of this rank may sound now: nothing of a higher rank holds the stage.</summary>
        public bool MaySound(SoundRank rank)
        {
            DateTime now = _clock.UtcNow;
            for (int higher = (int)rank + 1; higher < _until.Length; higher++)
            {
                if (_until[higher] > now)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
