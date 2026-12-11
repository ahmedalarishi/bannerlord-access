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
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The item popup of the inventory and trade screen as the game's own calls give it (round 137,
    /// step 8 of docs/PLAN-2026-12.md): its stats from the game's tooltip generator, through
    /// <see cref="ItemStatsAdapter"/>, and its trade rumors, read here.
    /// </summary>
    internal sealed class ItemPopupAdapter : IItemPopup
    {
        private const string BuyTextId = "str_trade_rumors_text_buy";
        private const string SellTextId = "str_trade_rumors_text_sell";

        private readonly LogService _log;

        internal ItemPopupAdapter(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public string? Stats(object itemRow) => ItemStatsAdapter.ReadItemStats(itemRow, _log);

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
                InventoryLogic? logic = (GameStateManager.Current?.ActiveState as InventoryState)?.InventoryLogic;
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
