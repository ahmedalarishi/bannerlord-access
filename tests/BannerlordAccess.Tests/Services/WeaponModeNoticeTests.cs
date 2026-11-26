using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Round 96 (the user's ask: say what the mode keys did). Some weapons can be used in
    /// a second way, which X switches, and a short press of U: a javelin thrown or held
    /// as a spear, a long sword in one hand or two. The game shows the switch as a change
    /// of grip and writes nothing, so a blind player cannot tell which mode they are in.
    /// </summary>
    public class WeaponModeNoticeTests
    {
        private static readonly object Sword = new object();
        private static readonly object Javelins = new object();

        private readonly WeaponModeNotice _notice = new WeaponModeNotice();
        private int _nameLookups;

        private string? Observe(bool hasWeapon, int slot, object? item, int mode, string? name = "Two Handed Sword")
        {
            return _notice.Observe(hasWeapon, slot, item, mode, () =>
            {
                _nameLookups++;
                return name;
            });
        }

        [Fact]
        public void TheKeyWithEmptyHands_SaysThereIsNoWeapon()
        {
            Assert.Equal("No weapon in hand.", WeaponModeNotice.OnKeyPressed(hasWeapon: false, modeCount: 0));
        }

        [Fact]
        public void TheKeyOnAWeaponWithOneWayToUseIt_SaysSoAtOnce()
        {
            Assert.Equal("No other mode.", WeaponModeNotice.OnKeyPressed(hasWeapon: true, modeCount: 1));
        }

        /// <summary>With another mode to go to, the change speaks for itself once the game makes it.</summary>
        [Fact]
        public void TheKeyOnAWeaponWithAnotherMode_SaysNothingYet()
        {
            Assert.Null(WeaponModeNotice.OnKeyPressed(hasWeapon: true, modeCount: 2));
        }

        [Fact]
        public void TheSameWeaponInANewMode_SaysTheModesName()
        {
            Assert.Null(Observe(true, 0, Sword, 0));

            Assert.Equal("Two Handed Sword mode.", Observe(true, 0, Sword, 1));
        }

        [Fact]
        public void EveryFurtherSwitchIsSpoken_AndAnUnchangedLookIsQuiet()
        {
            Observe(true, 0, Sword, 0);
            Observe(true, 0, Sword, 1);

            Assert.Null(Observe(true, 0, Sword, 1));
            Assert.Equal("One Handed Sword mode.", Observe(true, 0, Sword, 0, "One Handed Sword"));
        }

        /// <summary>The name is the game's text, looked up only when there is something to say.</summary>
        [Fact]
        public void TheNameIsLookedUpOnlyOnAChange()
        {
            Observe(true, 0, Sword, 0);
            Observe(true, 0, Sword, 0);
            Assert.Equal(0, _nameLookups);

            Observe(true, 0, Sword, 1);
            Assert.Equal(1, _nameLookups);
        }

        /// <summary>Another weapon coming to hand is a wield change, which is announced on its own.</summary>
        [Fact]
        public void AnotherWeaponComingToHand_IsNotAModeChange()
        {
            Observe(true, 0, Sword, 0);

            Assert.Null(Observe(true, 1, Javelins, 1));
            Assert.Null(Observe(true, 0, Javelins, 0)); // the same item kind in another slot
        }

        [Fact]
        public void EmptyHandsInBetween_StartAfresh()
        {
            Observe(true, 0, Sword, 0);
            Assert.Null(Observe(false, -1, null, 0));

            Assert.Null(Observe(true, 0, Sword, 1));
            Assert.Equal("One Handed Sword mode.", Observe(true, 0, Sword, 0, "One Handed Sword"));
        }

        /// <summary>A new body in the arena carries the same kind of weapon in the same slot.</summary>
        [Fact]
        public void AfterForgetting_TheSameSlotAndItemInAnotherModeIsNotAChange()
        {
            Observe(true, 0, Sword, 1);
            _notice.Forget();

            Assert.Null(Observe(true, 0, Sword, 0));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void AModeTheGameHasNoNameFor_IsStillAnnounced(string? name)
        {
            Observe(true, 0, Sword, 0);

            Assert.Equal("Weapon mode changed.", Observe(true, 0, Sword, 1, name));
        }
    }
}
