using System;
using System.Collections.Generic;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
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

                // The container stands for the side. It holds the engines and nothing else of the
                // siege, so whoever keeps it to compare does not keep a campaign alive.
                return engines == null
                    ? null
                    : new PlayerSiegeState(
                        engines, Camp(engines), Ready(engines), PlayerCommands(siege!), engines.DeployedSiegeEngines.Count > 0,
                        siege!.BesiegedSettlement, siege.BesiegedSettlement.CurrentSiegeState == Settlement.SiegeState.InTheLordsHall);
            }
            catch (Exception exception)
            {
                // Once: it is read again and again while a siege lasts.
                _log.ErrorOnce("The player's siege could not be read.", exception);
                return null;
            }
        }

        /// <summary>Whether the view on the map takes a choice from the player (MapSiegeVM.IsPlayerLeaderOfSiegeEvent, v1.5.7).</summary>
        private static bool PlayerCommands(SiegeEvent siege) =>
            siege.IsPlayerSiegeEvent
            && Campaign.Current.Models.EncounterModel.GetLeaderOfSiegeEvent(siege, PlayerSiege.PlayerSide) == Hero.MainHero;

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

        /// <summary>
        /// The finished engines, those that stand in their places and those in reserve. The game
        /// keeps one object for an engine wherever it is moved to.
        /// </summary>
        private static IReadOnlyList<SiegeEngineState> Ready(SiegeEvent.SiegeEnginesContainer engines)
        {
            var ready = new List<SiegeEngineState>();
            foreach (var kept in new[] { engines.DeployedSiegeEngines, engines.ReservedSiegeEngines })
            {
                foreach (SiegeEvent.SiegeEngineConstructionProgress engine in kept)
                {
                    if (engine.IsConstructed)
                    {
                        ready.Add(new SiegeEngineState(engine, engine.SiegeEngine.Name.ToString()));
                    }
                }
            }

            return ready;
        }
    }
}
