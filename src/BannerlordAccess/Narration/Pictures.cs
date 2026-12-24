using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The picture of a person, a place or a party that a row names, as in "Owner: Derthert" (round
    /// 164). Over it the mouse shows the tooltip of the thing in it, and a click opens that thing's
    /// page of the encyclopedia: Period reads the one, and Ctrl plus Period opens the other. A row
    /// has one picture at most, so several under one title are a row each (KnownScreens.AddPictures,
    /// round 165). Each kind of picture is a declaration, and nothing read is kept.
    /// </summary>
    internal sealed class Pictures
    {
        // Read from the game's code, v1.5.7: the thing and the switches from each view model's
        // ExecuteBeginHint, the page from its ExecuteLink. A person's and a party's tooltip need
        // their switches, and a place's takes no notice of its own (TooltipRefresherCollection).

        /// <summary>A person's portrait (HeroVM).</summary>
        internal static readonly Kind Person = new Kind("NameText", "Hero", "Hero.EncyclopediaLink", false);

        /// <summary>A member of the player's clan, on the clan screen (ClanLordItemVM).</summary>
        internal static readonly Kind ClansMember = new Kind("Name", "_hero", "_hero.EncyclopediaLink", true);

        /// <summary>A town, a castle or a village of the player's clan, on the clan screen (ClanSettlementItemVM).</summary>
        internal static readonly Kind ClansPlace = new Kind("Name", "Settlement", "Settlement.EncyclopediaLink");

        /// <summary>A workshop of theirs, over whose picture there is a tooltip and no page (ClanFinanceWorkshopItemVM).</summary>
        internal static readonly Kind ClansWorkshop = new Kind("Name", "Workshop", null);

        /// <summary>An alley of theirs: its picture is that of the one who leads it (ClanFinanceAlleyItemVM). It opens no page.</summary>
        internal static readonly Kind ClansAlley = new Kind("Name", "_alleyOwner", null, true);

        /// <summary>A notable who supports them (ClanSupporterItemVM). The picture opens no page.</summary>
        internal static readonly Kind ClansSupporter = new Kind("Hero.NameText", "Hero.Hero", null, false);

        /// <summary>A town or a castle of a clan, on the kingdom screen (KingdomClanFiefItemVM).</summary>
        internal static readonly Kind ClansFief = new Kind("FiefName", "Settlement", "Settlement.EncyclopediaLink", true);

        /// <summary>A town or a castle of the kingdom, in its list and in its panel (KingdomSettlementItemVM).</summary>
        internal static readonly Kind KingdomsFief = new Kind("Name", "Settlement", "Settlement.EncyclopediaLink", true);

        /// <summary>A village in that panel (KingdomSettlementVillageItemVM).</summary>
        internal static readonly Kind FiefsVillage = new Kind("Name", "_village.Settlement", "_village.Settlement.EncyclopediaLink", true);

        /// <summary>A party of an army, on the kingdom screen (KingdomArmyPartyItemVM): the page is its leader's.</summary>
        internal static readonly Kind ArmysParty = new Kind("Name", "_party", "_party.LeaderHero.EncyclopediaLink", true, false);

        /// <summary>A village or a fief on the panel of an election (EncyclopediaSettlementVM).</summary>
        internal static readonly Kind Place = new Kind("NameText", "_settlement", "_settlement.EncyclopediaLink");

        private readonly IGameTooltips _tooltips;
        private readonly LogService _log;

        internal Pictures(IGameTooltips tooltips, LogService log)
        {
            _tooltips = tooltips;
            _log = log;
        }

        /// <summary>A kind of picture: where its view model keeps what the mod asks it for.</summary>
        internal sealed class Kind
        {
            /// <param name="name">The name the screen writes beside it.</param>
            /// <param name="thing">The thing in it, which the tooltip is about.</param>
            /// <param name="page">The link to the page that a click opens; null where it opens none.</param>
            /// <param name="switches">What the screen hands the game beside the thing at a hover.</param>
            public Kind(string name, string thing, string? page, params object[] switches)
            {
                Name = name;
                Thing = thing;
                Page = page;
                Switches = switches;
            }

            public string Name { get; }

            public string Thing { get; }

            public string? Page { get; }

            public object[] Switches { get; }
        }

        /// <summary>What Period and Ctrl plus Period find behind a row with the picture at this place of the screen.</summary>
        /// <param name="further">What the mouse shows over the rest of the row, read after the picture's.</param>
        internal Func<object?> At(Kind kind, object owner, string path, Func<string?>? further = null) =>
            Behind(kind, () => ReflectionAccess.ReadProperty<object>(owner, path, _log), further);

        /// <summary>The same for a picture that is at hand.</summary>
        internal Func<object?> Of(Kind kind, object picture) => Behind(kind, () => picture, further: null);

        /// <summary>The link to the page behind a picture, for a row that has more to do with it than its name.</summary>
        internal string? PageOf(Kind kind, object? picture) =>
            kind.Page == null ? null : ReflectionAccess.ReadProperty<string>(picture, kind.Page, _log);

        private Func<object?> Behind(Kind kind, Func<object?> picture, Func<string?>? further) => ScreenRows.Details(
            () => TooltipReader.Together(new[] { Tooltip(kind, picture()), further?.Invoke() }),
            () => PageOf(kind, picture()));

        private string? Tooltip(Kind kind, object? picture) =>
            ReflectionAccess.ReadProperty<object>(picture, kind.Thing, _log) is object thing ? _tooltips.Over(thing, kind.Switches) : null;
    }
}
