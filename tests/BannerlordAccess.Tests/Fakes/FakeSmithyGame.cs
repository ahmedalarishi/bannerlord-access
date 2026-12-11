using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The smithy's side of the game as the tests set it: each card's and each row's hint, and the dialog for a name, which the test answers.</summary>
    public sealed class FakeSmithyGame : ISmithyGame
    {
        /// <summary>The hint of each piece's card; a card not in it has none.</summary>
        public readonly Dictionary<object, string> PieceStatsOf = new Dictionary<object, string>();

        /// <summary>The stats of each weapon's row on the Smelt tab; a row not in it has none.</summary>
        public readonly Dictionary<object, string> WeaponStatsOf = new Dictionary<object, string>();

        /// <summary>The title of the last dialog that was asked for; null while none was.</summary>
        public string? AskedTitle { get; private set; }

        /// <summary>Where the last dialog hands its answer; null while none was asked for.</summary>
        public Action<string>? Answer { get; private set; }

        public string? PieceStats(object? pieceCard) =>
            pieceCard != null && PieceStatsOf.TryGetValue(pieceCard, out string? stats) ? stats : null;

        public string? WeaponStats(object weaponRow) => WeaponStatsOf.TryGetValue(weaponRow, out string? stats) ? stats : null;

        public void AskName(string title, Action<string> named)
        {
            AskedTitle = title;
            Answer = named;
        }
    }
}
