using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The game's tooltip over a thing, in words. What it says is the game's own: the tooltip fills
    /// itself, as at a hover, through the refresher the game registered for the thing's kind
    /// (TooltipBaseVM.InvokeRefreshData, read from the game's code, v1.5.7). It is the view a hover
    /// opens with, not the longer one behind the key it names. Built for the campaign map (round
    /// 158, <see cref="MapTooltip"/>), and the same for whatever a screen draws (round 164).
    /// </summary>
    internal sealed class GameTooltips : IGameTooltips
    {
        private readonly LogService _log;

        internal GameTooltips(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public string? Over(object thing, params object[] switches) => ReflectionAccess.Guard<string?>(
            _log, "tooltip over a thing", null, () => Read(_log, PartyOf(thing), thing.GetType(), new[] { thing }.Concat(switches).ToArray()));

        /// <summary>The party whose tooltip may end in an offer to parley with it: the refreshers of these two hand theirs over (v1.5.7).</summary>
        private static PartyBase? PartyOf(object thing)
        {
            switch (thing)
            {
                case MobileParty party:
                    return party.Party;
                case Settlement settlement:
                    return settlement.Party;
                default:
                    return null;
            }
        }

        /// <param name="parley">The party the tooltip may offer a parley with; null for a tooltip that offers none.</param>
        /// <param name="kind">The type the game has registered the tooltip under.</param>
        /// <param name="arguments">What the game hands its refresher at a hover.</param>
        internal static string? Read(LogService log, PartyBase? parley, Type kind, params object[] arguments) =>
            Compose(log, parley, kind, arguments, withoutTitle: false);

        /// <summary>The same without its title, for a row that has said the thing's name already.</summary>
        internal static string? ReadUnderTheTitle(LogService log, Type kind, params object[] arguments) =>
            Compose(log, null, kind, arguments, withoutTitle: true);

        private static string? Compose(LogService log, PartyBase? parley, Type kind, object[] arguments, bool withoutTitle)
        {
            HashSet<string> aboutKeys = RowsAboutKeys(parley);
            var tooltip = new PropertyBasedTooltipVM(kind, arguments);

            // What stands in front of a party's number (the callers of
            // TooltipRefresherCollection.AddPartyTroopProperties, read from the game's code, v1.5.7).
            var numbers = new TroopNumbers(
                GameTexts.FindText("str_map_tooltip_troops").ToString(),
                GameTexts.FindText("str_map_tooltip_prisoners").ToString());
            return TooltipReader.ComposeRows(
                tooltip.TooltipPropertyList.Where(row => !aboutKeys.Contains(row.ValueLabel)), log,
                inWords: numbers.InWords, withoutTitle: withoutTitle);
        }

        /// <summary>
        /// The rows at the tooltip's end are no part of the thing: which key to hold for the longer
        /// view, and where a parley is possible, how to click for it. They are asked of the method
        /// that writes them into the tooltip, so that they are known in every language.
        /// </summary>
        private static HashSet<string> RowsAboutKeys(PartyBase? parley)
        {
            // A neutral type keeps the tooltip's own refresh, which goes by the registry, inert.
            var rows = new PropertyBasedTooltipVM(typeof(string), Array.Empty<object>());
            TooltipRefresherCollection.AddTooltipHintProperties(rows, isExtendInfoAvailable: true, parley);
            return new HashSet<string>(rows.TooltipPropertyList.Select(row => row.ValueLabel).Where(text => !string.IsNullOrEmpty(text)));
        }
    }
}
