using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 95: who a character acts together with lives in private members of the
    /// game's AnimationPoint (_pairState, GetPairEntityUsers), and a chair's spot is a
    /// subclass of it. Type.GetField and Type.GetMethod never return a base class's
    /// private member for a derived instance, so these reads walk up the hierarchy.
    /// A member that is not there is a plain false, with nothing logged: the caller
    /// decides what a miss means.
    /// </summary>
    public class ReflectionAccessInheritedMembersTests
    {
        private enum PairState
        {
            NoPair,
            Pair,
        }

        private class Spot
        {
#pragma warning disable CS0414 // read by reflection only
            private PairState _pairState = PairState.Pair;
#pragma warning restore CS0414

            private List<string> GetPairEntityUsers() => new List<string> { "Townswoman" };

            private int Broken() => throw new System.InvalidOperationException("no scene");
        }

        private sealed class ChairSpot : Spot
        {
        }

        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly LogService _log;

        public ReflectionAccessInheritedMembersTests()
        {
            _log = new LogService(_sink);
        }

        [Fact]
        public void ReadsAPrivateFieldDeclaredOnABaseClass()
        {
            bool found = ReflectionAccess.TryReadInheritedField(new ChairSpot(), "_pairState", out object? value);

            Assert.True(found);
            Assert.Equal("Pair", value?.ToString());
        }

        [Fact]
        public void AMissingFieldIsFalse_AndNothingIsLogged()
        {
            bool found = ReflectionAccess.TryReadInheritedField(new ChairSpot(), "_gone", out object? value);

            Assert.False(found);
            Assert.Null(value);
            Assert.Empty(_sink.Entries);
        }

        [Fact]
        public void InvokesAPrivateMethodDeclaredOnABaseClass()
        {
            bool invoked = ReflectionAccess.TryInvokeInheritedFunction(
                new ChairSpot(), "GetPairEntityUsers", _log, out object? result);

            Assert.True(invoked);
            Assert.Equal(new[] { "Townswoman" }, Assert.IsType<List<string>>(result));
        }

        [Fact]
        public void AMissingMethodIsFalse_AndNothingIsLogged()
        {
            Assert.False(ReflectionAccess.TryInvokeInheritedFunction(new ChairSpot(), "Gone", _log, out _));
            Assert.Empty(_sink.Entries);
        }

        [Fact]
        public void AThrowingMethodIsFalse_AndLogged()
        {
            Assert.False(ReflectionAccess.TryInvokeInheritedFunction(new ChairSpot(), "Broken", _log, out _));
            Assert.Contains(_sink.Entries, entry => entry.Message.Contains("Broken"));
        }

        [Fact]
        public void ANullTargetIsFalse()
        {
            Assert.False(ReflectionAccess.TryReadInheritedField(null, "_pairState", out _));
            Assert.False(ReflectionAccess.TryInvokeInheritedFunction(null, "GetPairEntityUsers", _log, out _));
        }
    }
}
