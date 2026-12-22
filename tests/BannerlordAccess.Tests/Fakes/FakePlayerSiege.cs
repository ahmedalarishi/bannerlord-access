using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The player's siege, as the test sets it: none until it does.</summary>
    public sealed class FakePlayerSiege : IPlayerSiege
    {
        /// <summary>The game's title of the camp's bar (str_building_siege_camp, v1.5.7).</summary>
        public const string CampTitle = "Building Siege Camp";

        public PlayerSiegeState? Now { get; set; }

        /// <summary>The read fails, as no adapter's may.</summary>
        public bool Fails { get; set; }

        public PlayerSiegeState? Read() => Fails ? throw new InvalidOperationException("planted at the siege") : Now;

        /// <summary>The player besieges, and the camp is so far.</summary>
        public void CampIsAt(float progress) => Now = new PlayerSiegeState(new SiegeCampState(CampTitle, progress, isReady: progress >= 1f));

        /// <summary>The player is in the settlement, and the camp is none of theirs.</summary>
        public void IsBesieged() => Now = new PlayerSiegeState(camp: null);
    }
}
