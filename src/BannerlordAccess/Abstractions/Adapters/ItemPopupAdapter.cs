using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Inventory;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection;
using TaleWorlds.Localization;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The item popup of the inventory and trade screen as the game's own calls give it (round 137,
    /// step 8 of docs/PLAN-2026-12.md): its stats from the game's tooltip generator, through
    /// <see cref="ItemStatsAdapter"/>, the words of the small pictures on its card (round 167), and
    /// its trade rumors, both read here.
    /// </summary>
    internal sealed class ItemPopupAdapter : IItemPopup
    {
        private const string BuyTextId = "str_trade_rumors_text_buy";
        private const string SellTextId = "str_trade_rumors_text_sell";

        /// <summary>The screen's field that holds the character whose equipment it shows.</summary>
        internal const string ScreensCharacter = "_currentCharacter";

        /// <summary>The screen's field that holds the function its own card asks how a weapon is used.</summary>
        internal const string ScreensUsageFlags = "_getItemUsageSetFlags";

        private readonly LogService _log;

        internal ItemPopupAdapter(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public string? Stats(object itemRow) => ItemStatsAdapter.ReadItemStats(itemRow, _log);

        /// <summary>
        /// The words of the small pictures on the item's card (round 167), which the game has as the
        /// hint of each. They come from a card of our own, filled by the game's code as it fills the
        /// one a hover brings up (SPInventoryVM.ProcessItemTooltip and ItemMenuVM.SetItem, read from
        /// the game's code, v1.5.7). The card on the screen is left alone: whoever fills that one
        /// also selects the item for the mouse, and the next transfer and the Alt key go by it.
        ///
        /// The pictures are those of a weapon's first use, as the numbers are and as the card begins,
        /// and those for the character on the screen: with the right perk a crossbow is without its
        /// "Can't Reload on Horseback". Where the screen or the character is not found, the log says
        /// so and the numbers are said alone.
        /// </summary>
        public IReadOnlyList<string> Pictures(object itemRow)
        {
            return ReflectionAccess.Guard<IReadOnlyList<string>>(_log, "item card picture", Array.Empty<string>(), () =>
            {
                if (!(itemRow is SPItemVM item) || item.ItemRosterElement.EquipmentElement.Item == null)
                {
                    return Array.Empty<string>();
                }

                // The open screen is what answers a hover (SPInventoryVM.RefreshCallbacks).
                object? screen = ItemVM.ProcessItemTooltip?.Target;
                var usageFlags = ReflectionAccess.ReadProperty<Func<WeaponComponentData, ItemObject.ItemUsageSetFlags>?>(screen, ScreensUsageFlags, _log);
                var character = ReflectionAccess.ReadProperty<CharacterObject?>(screen, ScreensCharacter, _log);
                InventoryLogic? logic = OpenLogic;
                if (usageFlags == null || character == null || logic == null)
                {
                    _log.WarnOnce("The small pictures of an item's card are not said (ItemPopupAdapter): "
                        + $"the hover is answered by {screen?.GetType().Name ?? "nothing"}, "
                        + $"usage flags {(usageFlags == null ? "missing" : "found")}, "
                        + $"character {(character == null ? "missing" : "found")}, "
                        + $"trade {(logic == null ? "missing" : "found")}.");
                    return Array.Empty<string>();
                }

                // Nothing to compare it with. The set of equipment decides a number alone, which is not read here (ItemMenuVM.SetItem).
                var card = new ItemMenuVM((compared, usage) => { }, logic, usageFlags, slot => null);
                card.SetItem(item, InventoryLogic.InventorySide.BattleEquipment, comparedItem: null, character);
                return card.TargetItemFlagList.Select(picture => picture.Hint?.HintText?.ToString() ?? string.Empty).ToList();
            });
        }

        /// <summary>What the open inventory screen trades with, stocks and prices.</summary>
        private static InventoryLogic? OpenLogic => (GameStateManager.Current?.ActiveState as InventoryState)?.InventoryLogic;

        /// <summary>
        /// The "Trade Rumors" section of the item popup (round 86): the prices
        /// the player has seen for this item in other markets, when they beat this one.
        /// Mirrors ItemMenuVM.SetMerchandiseComponentTooltip (decompile-verified v1.4.8):
        /// rumors come from the game's own TradeRumorsCampaignBehavior (every market
        /// entered records its prices for ten days; the Traveling Rumors perk adds the
        /// player's caravans), the current settlement is skipped, and a rumor speaks only
        /// when buying there is a tenth cheaper or selling there pays a tenth more than
        /// here — through the game's own strings ("Can buy at {SETTLEMENT_NAME} for:
        /// {BUY_PRICE}" / "Can sell at ... for: {SELL_PRICE}"), most lucrative first.
        /// </summary>
        public string? TradeRumors(object itemRow)
        {
            return ReflectionAccess.Guard<string?>(_log, "trade rumor read", null, () =>
            {
                Campaign? campaign = Campaign.Current;
                MobileParty? party = MobileParty.MainParty;
                if (campaign == null || party == null || campaign.GameMode != CampaignGameMode.Campaign)
                {
                    return null;
                }

                object? boxedElement = ReflectionAccess.ReadProperty<object>(
                    itemRow, "ItemRosterElement.EquipmentElement", _log);
                if (!(boxedElement is EquipmentElement element) || element.Item == null)
                {
                    return null;
                }

                ITradeRumorCampaignBehavior? rumors = campaign.GetCampaignBehavior<ITradeRumorCampaignBehavior>();
                InventoryLogic? logic = OpenLogic;
                IMarketData? market = logic?.MarketData;
                if (rumors == null || logic == null || market == null)
                {
                    return null;
                }

                ItemObject item = element.Item;
                int buyPriceHere = market.GetPrice(item, party, isSelling: true, logic.OtherParty);
                int sellPriceHere = market.GetPrice(item, party, isSelling: false, logic.OtherParty);
                var texts = new List<string>();
                IEnumerable<TradeRumor> ordered = rumors.TradeRumors
                    .Where(rumor => rumor != null && rumor.ItemCategory == item)
                    .OrderByDescending(rumor => rumor.SellPrice)
                    .ThenByDescending(rumor => rumor.BuyPrice);
                foreach (TradeRumor rumor in ordered)
                {
                    if (rumor.Settlement == null || rumor.Settlement == Settlement.CurrentSettlement)
                    {
                        continue;
                    }

                    bool cheaperToBuy = TradeWords.IsCheaperToBuyThere(rumor.BuyPrice, buyPriceHere);
                    bool sellsHigher = TradeWords.SellsHigherThere(rumor.SellPrice, sellPriceHere);
                    if (!cheaperToBuy && !sellsHigher)
                    {
                        continue;
                    }

                    MBTextManager.SetTextVariable("SETTLEMENT_NAME", rumor.Settlement.Name);
                    MBTextManager.SetTextVariable("SELL_PRICE", rumor.SellPrice);
                    MBTextManager.SetTextVariable("BUY_PRICE", rumor.BuyPrice);
                    texts.Add(GameTexts.FindText(cheaperToBuy ? BuyTextId : SellTextId).ToString());
                }

                return TradeWords.Rumors(texts);
            });
        }
    }
}
