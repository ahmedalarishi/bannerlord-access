using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The pictures of people, places and parties that a row names, as in "Owner: Derthert" or
    /// "Members: Derthert, Aldric" (round 164). Over each the mouse shows the tooltip of the thing in
    /// it, and a click opens that thing's page of the encyclopedia. Period reads the tooltips one
    /// after the other. Ctrl plus Period opens the page where the row has one picture alone. Each
    /// kind of picture is a declaration, and nothing read is kept.
    /// </summary>
    internal sealed class Pictures
    {
        // Read from the game's code, v1.5.7: the thing and the switches from each view model's
        // ExecuteBeginHint, the page from its ExecuteLink. A person's and a party's tooltip need
        // their switches, and a place's takes no notice of its own (TooltipRefresherCollection).

        /// <summary>A person's portrait (HeroVM).</summary>
        internal static readonly Kind Person = new Kind("NameText", "Hero", "Hero.EncyclopediaLink", false);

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
            /// <param name="page">The link to the page that a click opens.</param>
            /// <param name="switches">What the screen hands the game beside the thing at a hover.</param>
            public Kind(string name, string thing, string page, params object[] switches)
            {
                Name = name;
                Thing = thing;
                Page = page;
                Switches = switches;
            }

            public string Name { get; }

            public string Thing { get; }

            public string Page { get; }

            public object[] Switches { get; }
        }

        /// <summary>What Period and Ctrl plus Period find behind a row with the pictures at these places of the screen.</summary>
        internal Func<object?> At(Kind kind, object owner, params string[] paths) =>
            Of(kind, () => paths.Select(path => ReflectionAccess.ReadProperty<object>(owner, path, _log)));

        /// <summary>The same for a row that names a whole list of them.</summary>
        internal Func<object?> InList(Kind kind, object owner, string listPath) =>
            Of(kind, () => ReflectionAccess.ReadList(owner, listPath, _log));

        /// <summary>The same for pictures that are at hand.</summary>
        /// <param name="further">What the mouse shows over the rest of the row, read after them.</param>
        internal Func<object?> Of(Kind kind, Func<IEnumerable<object?>> pictures, Func<string?>? further = null)
        {
            List<object> Shown() => pictures().OfType<object>().ToList();
            return ScreenRows.Details(
                () => TooltipReader.Together(Shown().Select(picture => Tooltip(kind, picture)).Append(further?.Invoke())),
                () => Shown() is { Count: 1 } one ? ReflectionAccess.ReadProperty<string>(one[0], kind.Page, _log) : null);
        }

        private string? Tooltip(Kind kind, object picture) =>
            ReflectionAccess.ReadProperty<object>(picture, kind.Thing, _log) is object thing ? _tooltips.Over(thing, kind.Switches) : null;
    }
}
