using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.CampaignSystem.MapNotificationTypes;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.ViewModelCollection.Map;
using TaleWorlds.CampaignSystem.ViewModelCollection.Map.MapNotificationTypes;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The notices of the campaign map (round 158), read from the game's code, v1.5.7. The game
    /// hands each one, an InformationData, to MBInformationManager.AddNotice, whose event the map
    /// makes its picture from. A load does the same once more for every notice that still stands
    /// (CampaignInformationManager.OnGameLoaded), before it calls the game loaded
    /// (SandBoxGameManager.OnLoadFinished).
    ///
    /// The pictures stand in the map's own list, MapNotificationVM.NotificationItems, the oldest
    /// first: also those that its screen hides behind "+N". The map's screen and the view that
    /// holds the list are the SandBox module's, which the mod does not reference.
    /// </summary>
    internal sealed class MapNoticesAdapter : IMapNotices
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
            string type = data.GetType().Name;
            string? text = Part(type, "text", null, () => data.DescriptionText?.ToString());
            return new MapNotice(
                Part(type, "kind", type, () => KindOf(data, text)),
                Part(type, "title", null, () => data.TitleText?.ToString()),
                text);
        }

        public IReadOnlyList<MapNotice>? Standing()
        {
            try
            {
                object? screen = GameLocation.TopMapScreen();
                MBBindingList<MapNotificationItemBaseVM>? items = ItemsOn(screen);
                if (items == null)
                {
                    _log.WarnOnce("The notices of the campaign map were not found (MapNoticesAdapter): "
                        + (screen == null ? "the map is not the top screen." : "its screen has no list of them."));
                    return null;
                }

                bool underAMenu = ReflectionAccess.ReadProperty<bool>(screen, "IsInMenu", _log);
                return items.Reverse().Select(item => Read(item, underAMenu)).ToList();
            }
            catch (Exception exception)
            {
                _log.ErrorOnce("The notices of the campaign map could not be read (MapNoticesAdapter.Standing).", exception);
                return null;
            }
        }

        public bool Open(MapNotice notice) => Do("opened", notice, item => item.ExecuteAction());

        public bool PutAway(MapNotice notice) => Do("put away", notice, item => item.ExecuteRemove());

        /// <summary>
        /// The game's own command on a notice, where it still stands. The command itself does not
        /// look: on one that has ended it would act once more (MapNotificationItemBaseVM, v1.5.7).
        /// </summary>
        private bool Do(string done, MapNotice notice, Action<MapNotificationItemBaseVM> command)
        {
            try
            {
                if (!(notice.Item is MapNotificationItemBaseVM item) || ItemsOn(GameLocation.TopMapScreen())?.Contains(item) != true)
                {
                    _log.Info($"Map notice [{notice.Kind}] not {done}: it is not on the map any more.");
                    return false;
                }

                command(item);
                _log.Info($"Map notice [{notice.Kind}] {done}.");
                return true;
            }
            catch (Exception exception)
            {
                _log.Error($"Map notice [{notice.Kind}] could not be {done}.", exception);
                return false;
            }
        }

        /// <summary>The pictures of the map's notices, the oldest first; null where the map is not on top, or its screen has none to give.</summary>
        private MBBindingList<MapNotificationItemBaseVM>? ItemsOn(object? mapScreen)
        {
            object? view = ReflectionAccess.ReadProperty<object>(mapScreen, "MapNotificationView", _log);
            return ReflectionAccess.TryReadInheritedField(view, "_dataSource", out object? list) ? (list as MapNotificationVM)?.NotificationItems : null;
        }

        private MapNotice Read(MapNotificationItemBaseVM item, bool underAMenu)
        {
            MapNotice notice = Read(item.Data);
            notice.Item = item;
            notice.HasToBeOpened = item.ForceInspection;
            notice.HasNoClick = Part(notice.Kind, "click", false, () => HasNoClick(item));
            notice.IsUnderAMenu = underAMenu;
            notice.IsWithoutAKingdom = Part(notice.Kind, "player's kingdom", false, () => !Hero.MainHero.MapFaction.IsKingdomFaction);
            notice.PlaceId = Part(notice.Kind, "place", null, () => PlaceOf(item.Data)?.StringId);
            return notice;
        }

        /// <summary>
        /// The settlement that a click on a notice turns the camera to (each kind's own view model
        /// calls GoToMapPosition with its position, v1.5.7). A new army's notice turns it to the
        /// leader's party, which is no place, and which the player may not see.
        /// </summary>
        internal static Settlement? PlaceOf(InformationData data)
        {
            switch (data)
            {
                case SettlementOwnerChangedMapNotification changed:
                    return changed.Settlement;
                case SettlementUnderSiegeMapNotification siege:
                    return siege.BesiegedSettlement;
                case SettlementRebellionMapNotification rebellion:
                    return rebellion.RebelliousSettlement;
                case AlleyUnderAttackMapNotification attack:
                    return attack.Alley?.Settlement;
                case BloodFeudClanMemberCapturedMapNotification captured:
                    return captured.Settlement;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Whether a click on a notice finds nothing to do: a war with a clan or bandits has none,
        /// and two kinds look for a child or a settlement that this one may not name
        /// (WarNotificationItemVM, NewBornNotificationItemVM and
        /// BloodFeudClanMemberCapturedMapNotificationItemVM, v1.5.7).
        /// </summary>
        private static bool HasNoClick(MapNotificationItemBaseVM item)
        {
            switch (item.Data)
            {
                case ChildBornMapNotification { NewbornHero: null }:
                case BloodFeudClanMemberCapturedMapNotification { Settlement: null }:
                    return true;
                default:
                    return ReflectionAccess.TryReadInheritedField(item, "_onInspect", out object? click) && click == null;
            }
        }

        /// <summary>One part of a notice. The list reads it in every frame while it is open, so a failure is logged once.</summary>
        private T Part<T>(string kind, string what, T fallback, Func<T> read)
        {
            try
            {
                return read();
            }
            catch (Exception exception)
            {
                _log.ErrorOnce($"The {what} of a map notice could not be read [{kind}] (MapNoticesAdapter).", exception);
                return fallback;
            }
        }

        /// <summary>The kind of a notice as the mod's table names it: the game's type, and for three of them which of its notices this is.</summary>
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
                case PeaceOfferMapNotification _:
                    return MapNoticeKinds.ForAPeaceOffer(thePlayerRules: Hero.MainHero.MapFaction.Leader == Hero.MainHero);
                default:
                    return data.GetType().Name;
            }
        }
    }
}
