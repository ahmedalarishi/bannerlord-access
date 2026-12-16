using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// The fight's keys through the input seam (round 135, step 6 of the plan): two clusters
    /// that do the same, the letters J L I K H and the numpad's 7 9 8 5 0, read as long as
    /// they are held. The numpad's 1 to 4 stay the game's own weapon keys.
    /// </summary>
    public class CombatHotkeysTests
    {
        private readonly FakeInputSource _input = new FakeInputSource();

        private string Held => KeyTables.CombatKeysHeld(_input).ToString();

        [Theory]
        [InlineData(Key.J, "SwingLeft")]
        [InlineData(Key.Numpad7, "SwingLeft")]
        [InlineData(Key.L, "SwingRight")]
        [InlineData(Key.Numpad9, "SwingRight")]
        [InlineData(Key.I, "Overhead")]
        [InlineData(Key.Numpad8, "Overhead")]
        [InlineData(Key.K, "Thrust")]
        [InlineData(Key.Numpad5, "Thrust")]
        [InlineData(Key.H, "Block")]
        [InlineData(Key.Numpad0, "Block")]
        public void EachKeyOfTheFight_AsksForItsMove(Key key, string expected)
        {
            _input.Hold(key);

            Assert.Equal(expected, Held);
        }

        [Theory]
        [InlineData(Key.Numpad1)]
        [InlineData(Key.Numpad2)]
        [InlineData(Key.Numpad3)]
        [InlineData(Key.Numpad4)]
        [InlineData(Key.Numpad6)]
        [InlineData(Key.F)]
        public void TheGamesOwnKeys_AreNoMoveOfTheMods(Key key)
        {
            _input.Hold(key);

            Assert.Equal("None", Held);
        }

        [Fact]
        public void AKeyHeldAcrossFrames_IsHeldInEach()
        {
            _input.Hold(Key.J);
            _input.Press();
            Assert.Equal("SwingLeft", Held);
            _input.Press();
            Assert.Equal("SwingLeft", Held);
        }

        [Fact]
        public void TwoKeysHeld_AreBothAskedFor()
        {
            _input.Hold(Key.I, Key.Numpad0);

            Assert.Equal("Overhead, Block", Held);
        }

        [Fact]
        public void NoKeyHeld_IsNoMove()
        {
            Assert.Equal("None", Held);
        }

        [Fact]
        public void EveryKeyHeld_AloneAndWithModifiers()
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    "I: Overhead",
                    "H: Block",
                    "J: SwingLeft",
                    "K: Thrust",
                    "L: SwingRight",
                    "Numpad7: SwingLeft",
                    "Numpad8: Overhead",
                    "Numpad9: SwingRight",
                    "Numpad5: Thrust",
                    "Numpad0: Block",
                },
                (key, held) =>
                {
                    var fight = new CombatHotkeysTests();
                    fight._input.Hold(held);
                    fight._input.Hold(key);
                    return fight.Held == "None" ? string.Empty : fight.Held;
                });
        }
    }
}
