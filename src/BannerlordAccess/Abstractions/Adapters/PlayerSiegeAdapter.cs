using System;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Siege;
using TaleWorlds.Core;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The player's siege behind the <see cref="IPlayerSiege"/> seam (round 158), read from the
    /// game at every call as the siege's view on the map reads it (MapSiegeVM, v1.5.7).
    /// </summary>
    public sealed class PlayerSiegeAdapter : IPlayerSiege
    {
        private readonly LogService _log;

        public PlayerSiegeAdapter(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public PlayerSiegeState? Read()
        {
            try
            {
                // The game asks the main party without a check, and there is none before a campaign.
                SiegeEvent? siege = Campaign.Current == null || MobileParty.MainParty == null
                    ? null
                    : PlayerSiege.PlayerSiegeEvent;
                SiegeEvent.SiegeEnginesContainer? engines = siege?.GetSiegeEventSide(PlayerSiege.PlayerSide)?.SiegeEngines;
                return engines == null ? null : new PlayerSiegeState(Camp(engines));
            }
            catch (Exception exception)
            {
                // Once: it is read again and again while a siege lasts.
                _log.ErrorOnce("The player's siege could not be read.", exception);
                return null;
            }
        }

        /// <summary>
        /// The camp, which the game keeps beside the engines of the besiegers. The besieged have
        /// none there (Settlement.InitializeSiegeEventSide), and the view hides its bar from them.
        /// </summary>
        private static SiegeCampState? Camp(SiegeEvent.SiegeEnginesContainer engines)
        {
            SiegeEvent.SiegeEngineConstructionProgress? camp = engines.SiegePreparations;
            return camp == null
                ? (SiegeCampState?)null
                : new SiegeCampState(
                    GameTexts.FindText("str_building_siege_camp").ToString(),
                    camp.Progress,
                    camp.IsConstructed);
        }
    }
}
