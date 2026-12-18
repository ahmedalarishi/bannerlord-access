using System;
using BannerlordAccess.Services;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The smithy's side of the game as the game's own calls give it (round 139, step 8 of
    /// docs/PLAN-2026-12.md). A piece's hint and a weapon's stats come from the game's tooltip
    /// generator, through <see cref="ItemStatsAdapter"/>, which the trade's popup shares. A
    /// crafted weapon's name is asked in the game's dialog for a name (NameDialogAdapter).
    /// </summary>
    internal sealed class SmithyGameAdapter : ISmithyGame
    {
        private readonly LogService _log;

        internal SmithyGameAdapter(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public string? PieceStats(object? pieceCard) => ItemStatsAdapter.ReadPieceStats(pieceCard, _log);

        public string? WeaponStats(object weaponRow) => ItemStatsAdapter.ReadSmeltingItemStats(weaponRow, _log);
    }
}
