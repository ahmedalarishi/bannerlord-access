using System;
using System.Collections.Generic;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// One thing that is to pulse, as a look around gives it: which one it is, what kind,
    /// how far, its pace, and whether that pace goes with the distance or is one that it
    /// keeps wherever it is.
    /// </summary>
    internal readonly struct PulseThing
    {
        public PulseThing(string id, SweepKind kind, float meters, double periodSeconds, bool keepsOnePace = false)
        {
            Id = id;
            Kind = kind;
            Meters = meters;
            PeriodSeconds = periodSeconds;
            KeepsOnePace = keepsOnePace;
        }

        /// <summary>The thing's identity: it is found again by this when its sound is due.</summary>
        public string Id { get; }

        public SweepKind Kind { get; }

        /// <summary>How far it was at the look, as it is. Nothing is played from this.</summary>
        public float Meters { get; }

        /// <summary>From one sound to the next: at that distance, or the one pace it keeps.</summary>
        public double PeriodSeconds { get; }

        /// <summary>
        /// Its pace is the same wherever it is (round 145): it shares one bar with the
        /// others of that pace, and they sound one after the other.
        /// </summary>
        public bool KeepsOnePace { get; }
    }

    /// <summary>
    /// The beat of pulses (round 144, the rest of step 3 of the sound engine): when each
    /// thing that sounds by itself has its next sound. Pure: no device, no game, no clock
    /// of its own. <see cref="Pulses"/> asks it every frame.
    ///
    /// The rules, from the mod studied in round 143, whose players had tuned them by ear:
    ///
    ///  - A new thing starts after a share of its first period that is worked out from
    ///    its identity (<see cref="Share"/>). Neighbours get shares far apart, so people
    ///    who came into a scene together do not begin together. It never sounds in the
    ///    frame that first saw it.
    ///  - Things that keep one pace share a bar of that length (round 145, the owner's
    ///    wish for a balanced rhythm). Their beats never drift against each other, so
    ///    a share would leave two of them close together for as long as both are there.
    ///    A new one takes the middle of the widest gap between the beats of the others
    ///    instead: two sound half a bar apart, four a quarter. The first one in a bar
    ///    starts at once, in the next frame. The place of one that has left is free.
    ///  - A thing whose pace is of the other sort now starts afresh, like a new one:
    ///    someone who turns into an enemy by its share of the pace of the distance,
    ///    and not on a calm beat that may be two seconds away; someone who is an enemy
    ///    no longer at a place in the bar, and not wherever its last beat left it.
    ///  - Two sounds of one kind are never closer than <see cref="Apart"/>: two like
    ///    sounds at once merge into one in the middle. The one that was due first goes
    ///    first and the other waits its turn, so one kind makes 25 sounds a second at
    ///    the most. Different kinds are left alone: they are told apart by their sound.
    ///    The rule is about what the ear gets, so it holds across <see cref="Forget"/>.
    ///  - A beat is kept from when it was due, not from the frame that played it. A late
    ///    one moves on by whole periods: after a frame that hung, a thing sounds once
    ///    and catches nothing up.
    ///  - A thing that drops out for less than <see cref="KeptWhileGone"/> keeps its
    ///    beat. One that was gone for longer starts afresh, and so does every thing
    ///    after <see cref="Forget"/>.
    ///
    /// Between two sounds it keeps a thing's identity, its kind as last said, its pace as
    /// last read and the time of its next beat. It keeps nothing of where a thing is: a
    /// sound is placed from a read made as it plays.
    /// </summary>
    internal sealed class PulseBeat
    {
        /// <summary>Two sounds of one kind are never closer together than this.</summary>
        public static readonly TimeSpan Apart = TimeSpan.FromMilliseconds(40);

        /// <summary>A thing that is out for less than this comes back on its old beat.</summary>
        public static readonly TimeSpan KeptWhileGone = TimeSpan.FromSeconds(1.5);

        private readonly Func<string, double> _share;
        private readonly Dictionary<string, Entry> _things = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private readonly Dictionary<SweepKind, DateTime> _lastSound = new Dictionary<SweepKind, DateTime>();

        // Scratch for one call, kept so that a frame takes no memory.
        private readonly Dictionary<SweepKind, Entry> _first = new Dictionary<SweepKind, Entry>();
        private readonly List<Entry> _taken = new List<Entry>();
        private readonly List<string> _forgotten = new List<string>();
        private readonly List<long> _beats = new List<long>();
        private readonly List<int> _new = new List<int>();
        private int _look;

        /// <param name="share">The share of its first period after which a thing starts. Left out: <see cref="Share"/>. The tests name their own.</param>
        public PulseBeat(Func<string, double>? share = null)
        {
            _share = share ?? Share;
        }

        /// <summary>How many things the last look chose to sound. None after <see cref="Forget"/>.</summary>
        public int Count { get; private set; }

        /// <summary>
        /// The share of its first period after which a new thing first sounds: more than
        /// nothing, at the most the whole of it. Worked out from the identity alone, by a
        /// rule of the mod's own, so it is the same on every machine and a test can name
        /// it. The runtime's own number for a text differs between machines.
        ///
        /// It is the FNV-1a hash of the identity's characters with the finishing steps of
        /// MurmurHash3. Without the finish, identities that differ in their last digit
        /// get nearly the same share, and a group begins together; a test holds that.
        /// </summary>
        public static double Share(string id)
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (char character in id ?? string.Empty)
                {
                    hash ^= character;
                    hash *= 16777619;
                }

                hash ^= hash >> 16;
                hash *= 0x85EBCA6B;
                hash ^= hash >> 13;
                hash *= 0xC2B2AE35;
                hash ^= hash >> 16;
                return (hash + 1.0) / 4294967296.0;
            }
        }

        /// <summary>Whether a thing sounds now: the last look chose it, and it has not left since.</summary>
        public bool Sounds(string id)
        {
            return id != null && _things.TryGetValue(id, out Entry? entry) && !entry.IsOut;
        }

        /// <summary>
        /// A look around: these things sound from now on, and no others. A new one gets
        /// its first beat. One that was out for a moment comes back on its old beat. One
        /// that is not among them is out from now, and forgotten when it has been out
        /// for <see cref="KeptWhileGone"/>.
        /// </summary>
        public void See(DateTime now, IReadOnlyList<PulseThing> things)
        {
            _look++;

            // First the things that are known: they keep their beats. A new one waits for
            // its turn below, when it is known who is still there.
            _new.Clear();
            for (int index = 0; things != null && index < things.Count; index++)
            {
                PulseThing thing = things[index];
                if (thing.Id == null)
                {
                    continue;
                }

                if (!_things.TryGetValue(thing.Id, out Entry? known)
                    || (known.IsOut && now - known.OutSince >= KeptWhileGone)
                    || known.KeepsOnePace != thing.KeepsOnePace)
                {
                    // Not known, gone for too long, or of the other sort of pace now: a
                    // fresh start. What is kept of it is out below, and replaced after that.
                    _new.Add(index);
                    continue;
                }

                if (known.IsOut)
                {
                    // Back on its old beat: the next one that lies ahead.
                    known.IsOut = false;
                    if (known.Due <= now)
                    {
                        known.Due = Next(known.Due, known.Period, now);
                    }
                }

                known.Kind = thing.Kind;
                known.Look = _look;
            }

            // Then whoever this look did not choose is out, and forgotten after a while.
            _forgotten.Clear();
            foreach (KeyValuePair<string, Entry> thing in _things)
            {
                Entry entry = thing.Value;
                if (entry.Look != _look && !entry.IsOut)
                {
                    entry.IsOut = true;
                    entry.OutSince = now;
                }

                if (entry.IsOut && now - entry.OutSince >= KeptWhileGone)
                {
                    _forgotten.Add(thing.Key);
                }
            }

            foreach (string id in _forgotten)
            {
                _things.Remove(id);
            }

            // Then the new ones, in the order the look gives them: a fresh start, never in
            // this frame. One that keeps one pace finds its place among those that are
            // there now, and among the new ones before it.
            foreach (int index in _new)
            {
                PulseThing thing = things![index];
                long period = Ticks(thing.PeriodSeconds);
                long wait = thing.KeepsOnePace
                    ? WaitForAPlaceInTheBar(now, period)
                    : Math.Max(1, (long)Math.Round(Math.Max(0, _share(thing.Id)) * period));
                _things[thing.Id] = new Entry(thing.Id)
                {
                    Kind = thing.Kind,
                    KeepsOnePace = thing.KeepsOnePace,
                    Period = period,
                    Due = now.AddTicks(wait),
                    Look = _look,
                };
            }

            int sounding = 0;
            foreach (KeyValuePair<string, Entry> thing in _things)
            {
                if (!thing.Value.IsOut)
                {
                    sounding++;
                }
            }

            Count = sounding;
        }

        /// <summary>
        /// The things whose beat has come, in the order they were due: of each kind the
        /// one that was due first, and none of a kind that sounded less than
        /// <see cref="Apart"/> ago. The others stay due and wait their turn.
        /// </summary>
        public void TakeDue(DateTime now, List<string> into)
        {
            if (into == null)
            {
                throw new ArgumentNullException(nameof(into));
            }

            _first.Clear();
            foreach (KeyValuePair<string, Entry> thing in _things)
            {
                Entry entry = thing.Value;
                if (entry.IsOut || entry.Due > now || HasJustSounded(entry.Kind, now))
                {
                    continue;
                }

                if (!_first.TryGetValue(entry.Kind, out Entry? first) || IsBefore(entry, first))
                {
                    _first[entry.Kind] = entry;
                }
            }

            // In the order they were due. Sorted by hand: there are as many as there are
            // kinds at the most, and a frame takes no memory this way.
            _taken.Clear();
            foreach (KeyValuePair<SweepKind, Entry> first in _first)
            {
                int place = _taken.Count;
                while (place > 0 && IsBefore(first.Value, _taken[place - 1]))
                {
                    place--;
                }

                _taken.Insert(place, first.Value);
            }

            foreach (Entry entry in _taken)
            {
                into.Add(entry.Id);
            }
        }

        /// <summary>
        /// Whether a thing that is due may sound now, being of the kind the game says it
        /// is at this moment. False when that kind sounded less than <see cref="Apart"/>
        /// ago: a thing that has changed sides since the last look waits like any other
        /// of its new kind. It counts as that kind from now on.
        /// </summary>
        public bool TakeTurn(string id, SweepKind kind, DateTime now)
        {
            if (id == null || !_things.TryGetValue(id, out Entry? entry))
            {
                return false;
            }

            entry.Kind = kind;
            return !HasJustSounded(kind, now);
        }

        /// <summary>Its sound was played now. The next beat is one period after the one that was due.</summary>
        /// <param name="periodSeconds">Its pace by where it is now, as read for this sound.</param>
        public void Sounded(string id, DateTime now, double periodSeconds)
        {
            if (id == null || !_things.TryGetValue(id, out Entry? entry))
            {
                return;
            }

            MoveOn(entry, now, periodSeconds);
            _lastSound[entry.Kind] = now;
        }

        /// <summary>
        /// Its beat came and nothing was played (no voice was free): the beat passes. It
        /// moves on as if it had sounded, and no other of its kind waits for it.
        /// </summary>
        public void Passed(string id, DateTime now, double periodSeconds)
        {
            if (id != null && _things.TryGetValue(id, out Entry? entry))
            {
                MoveOn(entry, now, periodSeconds);
            }
        }

        /// <summary>It was not there when its beat came: it is out from now, until a look has it again.</summary>
        public void Left(string id, DateTime now)
        {
            if (id != null && _things.TryGetValue(id, out Entry? entry) && !entry.IsOut)
            {
                entry.IsOut = true;
                entry.OutSince = now;
            }
        }

        /// <summary>
        /// Every thing is forgotten: after a rest or a stand-still each starts afresh,
        /// after its own share of its period, so nothing sounds all at once. When each
        /// kind last sounded is kept: the ear got that sound, however short the rest was.
        /// </summary>
        public void Forget()
        {
            _things.Clear();
            Count = 0;
        }

        /// <summary>
        /// How long a new thing that keeps one pace waits for its first beat: until the
        /// middle of the widest gap between the beats of the others of that pace that
        /// sound now, counted around the bar. Of gaps that are as wide, the one that
        /// comes first from now. With no other there, or where that middle is this very
        /// moment, one tick: the next frame.
        /// </summary>
        private long WaitForAPlaceInTheBar(DateTime now, long bar)
        {
            // Where in the bar each of the others has its beat, counted from now.
            _beats.Clear();
            foreach (KeyValuePair<string, Entry> thing in _things)
            {
                Entry entry = thing.Value;
                if (entry.KeepsOnePace && !entry.IsOut && entry.Period == bar)
                {
                    long ahead = (entry.Due - now).Ticks % bar;
                    _beats.Add(ahead < 0 ? ahead + bar : ahead);
                }
            }

            if (_beats.Count == 0)
            {
                return 1;
            }

            _beats.Sort();
            long from = 0, widest = -1;
            for (int index = 0; index < _beats.Count; index++)
            {
                // After the last beat the bar goes around to the first.
                long next = index + 1 < _beats.Count ? _beats[index + 1] : _beats[0] + bar;
                if (next - _beats[index] > widest)
                {
                    widest = next - _beats[index];
                    from = _beats[index];
                }
            }

            return Math.Max(1, (from + widest / 2) % bar);
        }

        private void MoveOn(Entry entry, DateTime now, double periodSeconds)
        {
            entry.Period = Ticks(periodSeconds);
            entry.Due = Next(entry.Due, entry.Period, now);
        }

        private bool HasJustSounded(SweepKind kind, DateTime now)
        {
            // A last sound that lies ahead of the clock: the computer's clock was set back.
            // It holds nothing back, or its kind would be silent for as long as the clock went back.
            return _lastSound.TryGetValue(kind, out DateTime last) && now >= last && now - last < Apart;
        }

        /// <summary>The first beat after now, counted in whole periods from the one that was due.</summary>
        private static DateTime Next(DateTime due, long period, DateTime now)
        {
            DateTime next = due.AddTicks(period);
            if (next > now)
            {
                return next;
            }

            long behind = (now - due).Ticks;
            return due.AddTicks((behind / period + 1) * period);
        }

        /// <summary>A period in the clock's ticks. Never shorter than the rule lets one kind sound.</summary>
        private static long Ticks(double periodSeconds)
        {
            double ticks = periodSeconds * TimeSpan.TicksPerSecond;
            return double.IsNaN(ticks) || ticks < Apart.Ticks ? Apart.Ticks : (long)Math.Round(Math.Min(ticks, TimeSpan.FromHours(1).Ticks));
        }

        private static bool IsBefore(Entry one, Entry other) => ByDue(one, other) < 0;

        private static int ByDue(Entry one, Entry other)
        {
            int byDue = one.Due.CompareTo(other.Due);
            return byDue != 0 ? byDue : string.CompareOrdinal(one.Id, other.Id);
        }

        private sealed class Entry
        {
            public Entry(string id)
            {
                Id = id;
            }

            public string Id { get; }

            /// <summary>Its kind as last said, by a look or by the read for a sound.</summary>
            public SweepKind Kind { get; set; } = SweepKind.Thing;

            /// <summary>Its pace as last read, in the clock's ticks.</summary>
            public long Period { get; set; }

            /// <summary>Whether its pace is one that it keeps wherever it is, as the last look said.</summary>
            public bool KeepsOnePace { get; set; }

            /// <summary>When its next sound is due.</summary>
            public DateTime Due { get; set; }

            /// <summary>The last look that chose it.</summary>
            public int Look { get; set; }

            /// <summary>Out: no look chooses it now, or it was not there when its beat came.</summary>
            public bool IsOut { get; set; }

            public DateTime OutSince { get; set; }
        }
    }
}
