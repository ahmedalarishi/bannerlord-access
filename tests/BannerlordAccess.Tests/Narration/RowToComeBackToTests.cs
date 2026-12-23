using System;
using System.Runtime.CompilerServices;
using BannerlordAccess.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The row a screen begins at when the game makes it anew over the same thing (round 164). What
    /// it does on the party screen is in <see cref="PartyHeroCardTests"/>.
    /// </summary>
    public class RowToComeBackToTests
    {
        private readonly RowToComeBackTo _left = new RowToComeBackTo();
        private readonly object _party = new object();

        [Fact]
        public void TheRow_IsGivenOnce_ToTheScreenItWasLeftOn()
        {
            Assert.Null(_left.Take(_party));

            _left.Keep(_party, "Gudra");

            Assert.Null(_left.Take(new object()));
            Assert.Null(_left.Take(null));
            Assert.Equal("Gudra", _left.Take(_party));
            Assert.Null(_left.Take(_party));
        }

        [Fact]
        public void TheRowLeftLast_IsTheOneToComeBackTo()
        {
            _left.Keep(_party, "Gudra");
            _left.Keep(_party, "Ellea");

            Assert.Equal("Ellea", _left.Take(_party));
        }

        /// <summary>Without something the screen is made over there is no telling it again.</summary>
        [Fact]
        public void WithNothingToKnowTheScreenBy_NothingIsGiven()
        {
            _left.Keep(null, "Gudra");

            Assert.Null(_left.Take(null));
            Assert.Null(_left.Take(_party));
        }

        /// <summary>Behind a party screen stands a whole campaign, and a player who loads another one must not keep both in memory.</summary>
        [Fact]
        public void WhatTheScreenWasMadeOver_IsNotHeld()
        {
            WeakReference party = KeepOneThatNobodyElseHolds();

            GC.Collect();

            Assert.False(party.IsAlive);
        }

        // On its own, so that no variable of the test's holds it.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private WeakReference KeepOneThatNobodyElseHolds()
        {
            var party = new object();
            _left.Keep(party, "Gudra");
            return new WeakReference(party);
        }
    }
}
