using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Audio
{
    /// <summary>The ranks of the mod's sound systems, lowest first.</summary>
    internal enum SoundRank
    {
        /// <summary>What is around the player, sounding by itself for as long as it is switched on (pulses).</summary>
        Surroundings = 0,

        /// <summary>Standing guidance: it sounds for as long as it is switched on (the path beacon).</summary>
        Guidance = 1,

        /// <summary>What the player has just asked for with a key (a sweep of what is around them).</summary>
        Asked = 2,

        /// <summary>A warning of something about to happen to the player (attacks, step 5 of the plan; none yet).</summary>
        Warning = 3,
    }

    /// <summary>
    /// The director (round 111, step 3 of the sound engine): who is heard when more than
    /// one of the mod's sound systems has something to say. The plan asked for it to
    /// arrive when two systems compete, with its rules written down. They are:
    ///
    ///  1. One stage. A system sounds only while nothing of a higher rank holds it.
    ///  2. The ranks: a warning, before what the player has just asked for, before
    ///     standing guidance, before what sounds around the player by itself
    ///     (<see cref="SoundRank"/>).
    ///  3. A system takes the stage for a stated time, and the hold ends by itself when
    ///     that time is over. A system that fails, or is never ticked again (a paused
    ///     game), cannot silence the others for good.
    ///  4. A lower rank never takes the stage from a higher one: it is refused, and says
    ///     what it has to say in words or not at all.
    ///  5. Whoever is silenced comes back by itself the moment the stage is free.
    ///  6. Where the player has chosen to hear guidance together with what they asked
    ///     for (the path beacon during a sweep, round 121), the higher one says so as
    ///     it takes the stage: its hold leaves that one rank on. Whatever else is below
    ///     it rests, and a warning still goes before both. Until round 144 such a
    ///     system took no hold at all; pulses have to know that it plays.
    ///  7. A budget of voices (round 144, with pulses, the first system that plays more
    ///     than one sound at a time). Such a system asks for a voice for each sound, for
    ///     as long as the sound lasts. It is refused while <see cref="MostVoices"/>
    ///     sound, counting its own rank and the higher ones, and lets that sound pass.
    ///     A voice ends by itself, as a hold does. The voices of a lower rank never
    ///     refuse a higher one. A system that plays one sound at a time asks for none.
    ///  8. A hold silences what is to come, never a sound that has begun: that one is
    ///     heard out. So a system that takes the stage may ask when the last voice of
    ///     what its hold silences ends, or ended (round 145). What it does with the
    ///     answer is its own: a sweep waits a quiet longer, since pulses play its sounds.
    ///
    /// It knows no system by name and plays nothing: each system asks it before it
    /// sounds. Two systems of one rank are not told apart yet (there is one of each);
    /// the later hold replaces the earlier.
    /// </summary>
    internal sealed class SoundDirector
    {
        private readonly IClock _clock;
        /// <summary>
        /// How many voices sound at once, at the most. Above five to ten sounds a second
        /// the ear takes their sum and no longer each one (the note of the mod studied in
        /// round 143); the mod's cues last a tenth to a sixth of a second, so eight at
        /// once is already a crowd. The device has many more voices than this.
        /// </summary>
        public const int MostVoices = 8;

        private readonly DateTime[] _until = new DateTime[Enum.GetValues(typeof(SoundRank)).Length];

        // The one lower rank that each rank's hold leaves on, where it leaves one on.
        private readonly SoundRank?[] _leavesOn = new SoundRank?[Enum.GetValues(typeof(SoundRank)).Length];

        // The voices that sound: when each one's sound is over, and the rank that took it.
        private readonly List<KeyValuePair<DateTime, SoundRank>> _voices = new List<KeyValuePair<DateTime, SoundRank>>();

        // When the last voice of each rank is over: kept after the voice is gone (rule 8).
        private readonly DateTime?[] _lastVoiceEnd = new DateTime?[Enum.GetValues(typeof(SoundRank)).Length];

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
        /// holds it: then nothing is taken. Taking again sets the hold to the new time,
        /// and to what it leaves on now.
        /// </summary>
        /// <param name="leavesOn">The one lower rank that goes on sounding under this hold. Left out: none does.</param>
        public bool Take(SoundRank rank, TimeSpan forAtMost, SoundRank? leavesOn = null)
        {
            if (!MaySound(rank))
            {
                return false;
            }

            _until[(int)rank] = forAtMost > TimeSpan.Zero ? _clock.UtcNow + forAtMost : DateTime.MinValue;
            _leavesOn[(int)rank] = leavesOn;
            return true;
        }

        /// <summary>Gives the stage back before the hold's time is over.</summary>
        public void Release(SoundRank rank)
        {
            _until[(int)rank] = DateTime.MinValue;
            _leavesOn[(int)rank] = null;
        }

        /// <summary>How many voices sound now, of every rank: for the log and the tests.</summary>
        public int VoicesSounding
        {
            get
            {
                DropEndedVoices(_clock.UtcNow);
                return _voices.Count;
            }
        }

        /// <summary>
        /// Asks for one voice, for as long as the sound lasts. False while a higher rank
        /// holds the stage, and while the budget is full of voices of this rank and of
        /// higher ones: then nothing is taken, and the sound is not to be played.
        /// </summary>
        public bool TakeVoice(SoundRank rank, TimeSpan soundsFor)
        {
            if (!MaySound(rank))
            {
                return false;
            }

            DateTime now = _clock.UtcNow;
            DropEndedVoices(now);
            int counted = 0;
            foreach (KeyValuePair<DateTime, SoundRank> voice in _voices)
            {
                if (voice.Value >= rank)
                {
                    counted++;
                }
            }

            if (counted >= MostVoices)
            {
                return false;
            }

            if (soundsFor > TimeSpan.Zero)
            {
                DateTime over = now + soundsFor;
                _voices.Add(new KeyValuePair<DateTime, SoundRank>(over, rank));

                // The latest end counts: a short sound that begins later ends nothing later.
                DateTime? known = _lastVoiceEnd[(int)rank];
                if (known == null || over > known.Value)
                {
                    _lastVoiceEnd[(int)rank] = over;
                }
            }

            return true;
        }

        /// <summary>
        /// When the last voice of what a hold of this rank silences is over, or was
        /// (rule 8): the latest of the ranks below it, without the one the hold leaves
        /// on. Null when none of them has sounded yet. It is a time on the mod's clock,
        /// and is kept after the voice is gone: the asker may want a quiet of its own
        /// length after it.
        /// </summary>
        /// <param name="leftOn">The one lower rank that goes on sounding under the hold. Left out: none does.</param>
        public DateTime? LastVoiceEndBelow(SoundRank rank, SoundRank? leftOn = null)
        {
            DateTime? last = null;
            for (int lower = 0; lower < (int)rank; lower++)
            {
                if (leftOn.HasValue && lower == (int)leftOn.Value)
                {
                    continue; // it is not silenced, so it has no end to wait for
                }

                DateTime? over = _lastVoiceEnd[lower];
                if (over != null && (last == null || over.Value > last.Value))
                {
                    last = over;
                }
            }

            return last;
        }

        private void DropEndedVoices(DateTime now)
        {
            for (int index = _voices.Count - 1; index >= 0; index--)
            {
                if (_voices[index].Key <= now)
                {
                    _voices.RemoveAt(index);
                }
            }
        }

        /// <summary>
        /// Whether a system of this rank may sound now: nothing of a higher rank holds the
        /// stage, or every hold above it leaves this rank on.
        /// </summary>
        public bool MaySound(SoundRank rank)
        {
            DateTime now = _clock.UtcNow;
            for (int higher = (int)rank + 1; higher < _until.Length; higher++)
            {
                if (_until[higher] > now && _leavesOn[higher] != rank)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
