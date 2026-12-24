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
            RegisterAll(registry, new ModSettings(), noGame, noGame, noGame, noGame);
        }

        /// <summary>
        /// Registers every screen family, each from its own partial file. The settings
        /// file decides the few behaviors a player can switch (round 94: the board game's
        /// move wording). The trade screen's Period reads the item popup through
        /// <paramref name="itemPopup"/> (round 137), and so does the barter's (round 158).
        /// The smithy's Period and its dialog for a
        /// weapon's name go through <paramref name="smithy"/> (round 139). The board game
        /// reads its board and makes its moves through <paramref name="boardGame"/> (round
        /// 142). The game's dialog for a name is <paramref name="names"/>: the smithy's, and
        /// character creation's for the hero and the clan (round 150). A barter's gold asks it for
        /// an amount (round 158). In a scene, the order overlay reads the order panel through
        /// <paramref name="readOrderPanel"/>, which asks the game's scene for the mod's
        /// behavior in it; without one it reads the panel's sets alone. The warning at the edge
        /// of a scene's area asks <paramref name="readAreaEdge"/> for the way back. A hint that names
        /// a key a player can change names the player's, from <paramref name="keys"/> (round 153).
        /// The siege's menu asks <paramref name="readSiege"/> how far the camp is (round 158).
        /// From a menu Slash goes on to <paramref name="notices"/>: the map's notices (round 158), and
        /// in an army the choice between these and the army's panel (round 160).
        /// From a menu the player can turn to the map's keys where <paramref name="mapTurnActsAlone"/>
        /// says that the mod alone would act on a press of the key for it (rounds 158 and 162).
        /// The siege's menu has a row that opens <paramref name="siegeEngines"/>, the list of its
        /// engines (round 163). Recruiting's Period reads a volunteer's popup through
        /// <paramref name="troops"/>, and over a portrait or a picture Period reads what the mouse
        /// shows there through <paramref name="tooltips"/> (round 164).
        /// </summary>
        internal static void RegisterAll(
            ScreenDescriptorRegistry registry,
            ModSettings settings,
            IItemPopup itemPopup,
            ISmithyGame smithy,
            IBoardGame boardGame,
            INameDialog names,
            System.Func<OrderPanel?>? readOrderPanel = null,
            System.Func<AreaEdge?>? readAreaEdge = null,
            Services.KeyBindings? keys = null,
            System.Func<PlayerSiegeState?>? readSiege = null,
            FurtherList? notices = null,
            System.Func<bool>? mapTurnActsAlone = null,
            FurtherList? siegeEngines = null,
            ITroopPopup? troops = null,
            IGameTooltips? tooltips = null)
        {
            keys ??= new Services.KeyBindings(Services.KeyActions.All);
            tooltips ??= new NoGame();
            RegisterMenus(registry);
            RegisterCharacterCreation(registry, names);
            RegisterAppearance(registry);
            RegisterConversations(registry);
            RegisterTrade(registry, settings, itemPopup, names);
            RegisterSettlement(registry, notices, troops ?? new NoGame(), tooltips);
            RegisterJournal(registry);
            RegisterClan(registry, tooltips);
            RegisterDynasty(registry);
            RegisterEncyclopedia(registry);
            RegisterCharacterSheet(registry);
            RegisterEducation(registry);
            RegisterParty(registry);
            RegisterMissions(registry, settings, boardGame, readOrderPanel, readAreaEdge, keys);
            RegisterCampaign(registry, keys, readSiege, notices, mapTurnActsAlone, siegeEngines);
            RegisterCampaignEnd(registry);
            RegisterKingdom(registry, tooltips);
            RegisterSmithy(registry, smithy, names, keys);
        }

        /// <summary>
        /// The game's side where no game stands behind the screens: it reads nothing, and asks
        /// nothing. No board game runs, so the board game screen asks nothing more of it. The
        /// tests hand in this same one where no board game runs (round 142).
        /// </summary>
        internal sealed class NoGame : IItemPopup, ITroopPopup, ISmithyGame, IBoardGame, INameDialog, IGameTooltips
        {
            string? IItemPopup.Stats(object itemRow) => null;

            string? ITroopPopup.Stats(object? troop) => null;

            public string? Over(object thing, params object[] switches) => null;

            public IReadOnlyList<string> Pictures(object itemRow) => Array.Empty<string>();

            public string? TradeRumors(object itemRow) => null;

            public string? TooLittleRelation(int have, int need) => null;

            public string? PieceStats(object? pieceCard) => null;

            public string? WeaponStats(object weaponRow) => null;

            public void Ask(NameKind kind, string title, string startsWith, Action<string> named)
            {
            }

            public object? FindBoard() => null;

            public bool IsReady(object board) => false;

            public bool InPlacementStage(object board) => false;

            public bool IsPlayersTurn(object board) => false;

            public BoardSnapshot ReadSnapshot(object board) =>
                new BoardSnapshot(new List<BoardPawn>(), 0, 0, false, new Dictionary<object, (int X, int Y)>());

            public List<object> ValidMoveTiles(object board, object pawn) => new List<object>();

            public bool CommitMove(object board, object pawn, object tile) => false;

            public List<object> RemovablePawns(object board) => new List<object>();

            public bool RemovePawn(object board, object pawn) => false;
        }
    }
}
