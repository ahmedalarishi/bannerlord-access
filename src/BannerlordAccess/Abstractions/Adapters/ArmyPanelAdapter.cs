using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The army's panel on the campaign map (round 160), read from the game's code, v1.5.7. The
    /// map's screen puts a view up for it as soon as the player's party has an army, and takes it
    /// away as the army ends or is left (MapScreen.AddArmyOverlay and RemoveArmyOverlay). A menu
    /// does not hide it. The screen and the view are the SandBox modules', which the mod does not
    /// reference; the view holds the panel's view model (GauntletMapOverlayView).
    /// </summary>
    internal sealed class ArmyPanelAdapter : IArmyPanel
    {
        private readonly LogService _log;

        public ArmyPanelAdapter(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public object? Shown()
        {
            try
            {
                object? screen = GameLocation.TopMapScreen();
                if (screen == null)
                {
                    return null;
                }

                if (!ReflectionAccess.TryReadInheritedField(screen, "_armyOverlay", out object? view))
                {
                    _log.WarnOnce("The army's panel was not found (ArmyPanelAdapter): the map's screen has no place for one.");
                    return null;
                }

                if (view == null)
                {
                    return null; // the player's party belongs to no army
                }

                if (ReflectionAccess.TryReadInheritedField(view, "_overlayDataSource", out object? panel) && panel is ArmyMenuOverlayVM)
                {
                    return panel;
                }

                _log.WarnOnce($"The army's panel was not found (ArmyPanelAdapter): its view holds {panel?.GetType().Name ?? "nothing"}.");
                return null;
            }
            catch (Exception exception)
            {
                _log.ErrorOnce("The army's panel could not be read (ArmyPanelAdapter.Shown).", exception);
                return null;
            }
        }
    }
}
