using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The rules of choice that the sweep and pulses share (round 144), asked directly
    /// where neither system reaches with the numbers it has: both keep fewer places for
    /// the kinds than they have places in all. What the two systems do with the rules
    /// is in <see cref="SweepPlanTests"/> and <see cref="PulseChoiceTests"/>.
    /// </summary>
    public class ThingChoiceTests
    {
        private static SweepThing Thing(string id, SweepKind kind) => new SweepThing(id, kind, 0f, 0f, 0f);

        [Fact]
        public void The_places_kept_for_the_kinds_never_go_beyond_the_most()
        {
            // Nearest first, two of each kind. Each kind keeps two places, and there are three in all.
            var nearestFirst = new List<SweepThing>
            {
                Thing("townsman 1", SweepKind.Neutral), Thing("townsman 2", SweepKind.Neutral),
                Thing("enemy 1", SweepKind.Hostile), Thing("enemy 2", SweepKind.Hostile),
                Thing("friend 1", SweepKind.Friendly), Thing("friend 2", SweepKind.Friendly),
                Thing("door 1", SweepKind.Thing), Thing("door 2", SweepKind.Thing),
            };

            List<SweepThing> chosen = ThingChoice.NearestOfEachKind(nearestFirst, thing => thing.Kind, keptForEachKind: 2, most: 3);

            Assert.Equal(new[] { "townsman 1", "townsman 2", "enemy 1" }, chosen.Select(thing => thing.Id));
        }
    }
}
