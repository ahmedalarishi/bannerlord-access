using System;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.Core;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The campaign's menu that waits behind the <see cref="IWaitMenu"/> seam (round 158): the
    /// menu that is up, its wait, and what decides about time, read from the game at every call
    /// (Campaign, GameMenu and GameStateManager, v1.5.7).
    /// </summary>
    public sealed class WaitMenuAdapter : IWaitMenu
    {
        private readonly LogService _log;

        public WaitMenuAdapter(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public WaitMenuState? Read()
        {
            try
            {
                Campaign? campaign = Campaign.Current;
                GameMenu? menu = campaign?.CurrentMenuContext?.GameMenu;
                return campaign == null || menu == null || !menu.IsWaitMenu
                    ? null
                    : new WaitMenuState(
                        menu.StringId,
                        menu.IsWaitActive,
                        campaign.TimeControlMode.ToString(),
                        campaign.TimeControlModeLock,
                        GameStateManager.Current?.ActiveStateDisabledByUser == true);
            }
            catch (Exception exception)
            {
                // Once: it is read in every frame on the map.
                _log.ErrorOnce("The menu that waits could not be read.", exception);
                return null;
            }
        }
    }
}
