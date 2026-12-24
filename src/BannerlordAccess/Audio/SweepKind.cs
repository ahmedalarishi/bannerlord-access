using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// A kind of thing that a sweep tells apart by its sound (round 121, the owner's wish:
    /// enemies, allies and neutral people, each with a sound of their own). This list is
    /// the whole declaration of a kind: the bracket list's category it stands for, the
    /// words the sweep's line counts it by, and its sound until a player chooses another.
    /// The options screen has one row for each.
    /// </summary>
    internal sealed class SweepKind
    {
        public static readonly SweepKind Hostile = new SweepKind(NavTargetCategories.Hostile, "hostile", "hostile", CueSounds.GrowlName);

        public static readonly SweepKind Friendly = new SweepKind(NavTargetCategories.Friendly, "friendly", "friendly", CueSounds.ChimeName);

        /// <summary>People on no side. They are heard the most, so theirs is the softest sound.</summary>
        public static readonly SweepKind Neutral = new SweepKind(NavTargetCategories.Neutral, "neutral", "neutral", CueSounds.CooName);

        /// <summary>Whatever is no person: a door, a seat, an item, a horse, a quest marker.</summary>
        public static readonly SweepKind Thing = new SweepKind(null, "thing", "things", CueSounds.PingName);

        /// <summary>Every kind, in the order the sweep's line counts them.</summary>
        public static readonly IReadOnlyList<SweepKind> All = new[] { Hostile, Friendly, Neutral, Thing };

        private readonly string? _category;
        private readonly string _one;
        private readonly string _more;

        private SweepKind(string? category, string one, string more, string defaultCue)
        {
            _category = category;
            _one = one;
            _more = more;
            DefaultCue = defaultCue;
        }

        /// <summary>The kind's sound until a player chooses another, by its name in <see cref="CueSounds"/>.</summary>
        public string DefaultCue { get; }

        public bool IsPerson => _category != null;

        /// <summary>The kind as it is said after its count: "1 thing", "2 things", "2 hostile".</summary>
        public string Words(int count) => count == 1 ? _one : _more;

        /// <summary>
        /// The kind a category of the bracket lists stands for. One that is no kind of person is
        /// a thing. For a target it is asked with <see cref="NavTarget.Kind"/>, never with the
        /// list it stands in: a trainer has a list of their own, and is no thing.
        /// </summary>
        public static SweepKind Of(string category)
        {
            // Asked for every person of every look that pulses make: a plain loop, so
            // that it takes no memory.
            for (int index = 0; index < All.Count; index++)
            {
                if (string.Equals(All[index]._category, category, StringComparison.Ordinal))
                {
                    return All[index];
                }
            }

            return Thing;
        }
    }
}
