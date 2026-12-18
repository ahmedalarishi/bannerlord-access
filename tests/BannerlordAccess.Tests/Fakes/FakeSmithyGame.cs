using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The smithy's side of the game as the tests set it: each card's and each row's hint.</summary>
    public sealed class FakeSmithyGame : ISmithyGame
    {
        /// <summary>The hint of each piece's card; a card not in it has none.</summary>
        public readonly Dictionary<object, string> PieceStatsOf = new Dictionary<object, string>();

        /// <summary>The stats of each weapon's row on the Smelt tab; a row not in it has none.</summary>
        public readonly Dictionary<object, string> WeaponStatsOf = new Dictionary<object, string>();

        public string? PieceStats(object? pieceCard) =>
            pieceCard != null && PieceStatsOf.TryGetValue(pieceCard, out string? stats) ? stats : null;

        public string? WeaponStats(object weaponRow) => WeaponStatsOf.TryGetValue(weaponRow, out string? stats) ? stats : null;
    }
}
