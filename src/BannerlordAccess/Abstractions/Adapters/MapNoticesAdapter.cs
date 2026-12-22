using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.CampaignSystem.MapNotificationTypes;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The notices of the campaign map (round 158), read from the game's code, v1.5.7. The game
    /// hands each one, an InformationData, to MBInformationManager.AddNotice, whose event the map
    /// makes its picture from. A load does the same once more for every notice that still stands
    /// (CampaignInformationManager.OnGameLoaded), before it calls the game loaded
    /// (SandBoxGameManager.OnLoadFinished).
    /// </summary>
    internal sealed class MapNoticesAdapter
    {
        private readonly LogService _log;

        public MapNoticesAdapter(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>Whether a load is still running: a notice that comes then is put up again.</summary>
        public static bool ALoadIsRunning => MBGameManager.Current?.IsLoaded == false;

        /// <summary>A notice as the game hands it out. A part that cannot be read is left out, and the log says so.</summary>
        public MapNotice Read(InformationData data)
        {
            string? text = ReflectionAccess.Guard(_log, "map notice text", null, () => data.DescriptionText?.ToString());
            return new MapNotice(
                ReflectionAccess.Guard(_log, "map notice kind", data.GetType().Name, () => KindOf(data, text)),
                ReflectionAccess.Guard(_log, "map notice title", null, () => data.TitleText?.ToString()),
                text);
        }

        /// <summary>The kind of a notice as the mod's table names it: the game's type, and for two of them which of its notices this is.</summary>
        private static string KindOf(InformationData data, string? text)
        {
            switch (data)
            {
                case KingdomDecisionMapNotification { Decision: KingdomDecision decision }:
                    return MapNoticeKinds.ForADecision(text, decision.GetChooseTitle()?.ToString(), decision.GetSupportTitle()?.ToString());
                case SettlementOwnerChangedMapNotification { PreviousOwner: Hero before } changed:
                    IFaction own = Hero.MainHero.MapFaction;
                    return MapNoticeKinds.ForANewOwner(
                        fromAnEnemy: before.MapFaction != null && before.MapFaction.IsAtWarWith(own),
                        fromTheRuler: before == own.Leader,
                        wasThePlayersBefore: before == changed.NewOwner);
                default:
                    return data.GetType().Name;
            }
        }
    }
}
