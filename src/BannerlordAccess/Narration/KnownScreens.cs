using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Every screen the mod narrates, as data: one partial file per screen family holds
    /// that family's registrations and the list sources they need. Adding a screen means
    /// adding a registration to its family (or a new family file) and one line below.
    /// Type names are strings so nothing here loads game assemblies; every name is
    /// verified against the decompiled game binaries before it is registered.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>
        /// Registers every screen family with the default settings and no game behind them, as
        /// the tests and the catalog's checks do: what a screen reads through the game's side
        /// reads nothing.
        /// </summary>
        public static void RegisterAll(ScreenDescriptorRegistry registry)
        {
            var noGame = new NoGame();
            RegisterAll(registry, new ModSettings(), noGame, noGame);
        }

        /// <summary>
        /// Registers every screen family, each from its own partial file. The settings
        /// file decides the few behaviors a player can switch (round 94: the board game's
        /// move wording). The trade screen's Period reads the item popup through
        /// <paramref name="itemPopup"/> (round 137). The smithy's Period and its dialog for a
        /// weapon's name go through <paramref name="smithy"/> (round 139). In a scene, the
        /// order overlay reads the order panel through <paramref name="describeOrderPanel"/>,
        /// which asks the game's scene for the mod's behavior in it; without one it reads the
        /// panel's sets alone.
        /// </summary>
        internal static void RegisterAll(
            ScreenDescriptorRegistry registry,
            ModSettings settings,
            IItemPopup itemPopup,
            ISmithyGame smithy,
            System.Func<string?>? describeOrderPanel = null)
        {
            RegisterMenus(registry);
            RegisterCharacterCreation(registry);
            RegisterAppearance(registry);
            RegisterConversations(registry);
            RegisterTrade(registry, itemPopup);
            RegisterSettlement(registry);
            RegisterJournal(registry);
            RegisterClan(registry);
            RegisterEncyclopedia(registry);
            RegisterCharacterSheet(registry);
            RegisterParty(registry);
            RegisterMissions(registry, settings, describeOrderPanel);
            RegisterCampaign(registry);
            RegisterKingdom(registry);
            RegisterSmithy(registry, smithy);
        }

        /// <summary>The game's side where no game stands behind the screens: it reads nothing, and asks nothing.</summary>
        private sealed class NoGame : IItemPopup, ISmithyGame
        {
            public string? Stats(object itemRow) => null;

            public string? TradeRumors(object itemRow) => null;

            public string? PieceStats(object? pieceCard) => null;

            public string? WeaponStats(object weaponRow) => null;

            public void AskName(string title, Action<string> named)
            {
            }
        }
    }
}
