using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// What the mod's parts ask of the game besides its screens and keys, behind the
    /// <see cref="IGameActions"/> seam (round 132; the start did each itself before): the
    /// game's interface sounds, the encyclopedia's search box and its links, the game's menu over
    /// the map, the order panel of the running scene and the edge of its area, and the game's
    /// texts by their ids.
    /// </summary>
    internal sealed class GameActions : IGameActions
    {
        private readonly LogService _log;
        private readonly EncyclopediaSearchFieldFocus _searchField;

        /// <param name="searchField">The encyclopedia's search box, which the movie patch shows where it lies.</param>
        internal GameActions(LogService log, EncyclopediaSearchFieldFocus searchField)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _searchField = searchField ?? throw new ArgumentNullException(nameof(searchField));
        }

        /// <summary>
        /// The mouse path plays button audio at the widget layer our ViewModel invocations
        /// bypass; this is the same call the game's own views make around their actions
        /// (experimental: remove or make configurable if doubles annoy in the field).
        /// </summary>
        public void PlayClick() => PlaySound("event:/ui/default");

        /// <summary>One of the game's interface sounds: the click above, or the sound a screen names for a button of its own (round 122).</summary>
        public void PlaySound(string eventPath)
        {
            try
            {
                TaleWorlds.MountAndBlade.View.UISoundsHelper.PlayUISound(eventPath);
            }
            catch (Exception exception)
            {
                // Sound is garnish; a missing audio backend must never break activation.
                // Each sound that fails is written once, so a missing backend fills no log.
                _log.ErrorOnce($"The game's interface sound {eventPath} could not be played.", exception);
            }
        }

        public bool FocusSearchField() => _searchField.TryFocus();

        public void ReleaseSearchField() => _searchField.Release();

        /// <summary>
        /// Ctrl+Period's link route with the game's own gates checked first (round 87: on
        /// prisoner rows the jump was invoked and nothing followed, silently). A link is
        /// "{page identifier}-{string id}" (CharacterObject.EncyclopediaLink,
        /// decompile-verified); the page must know the identifier, the object must exist
        /// and pass the page's IsValidEncyclopediaItem (the same check the party card's
        /// own right-click makes), and the manager must hold the navigator bar's link
        /// callback. Returns the refusal to speak, or null once the game's GoToLink ran.
        /// </summary>
        public string? OpenEncyclopediaLink(string link)
        {
            TaleWorlds.CampaignSystem.Encyclopedia.EncyclopediaManager? manager =
                TaleWorlds.CampaignSystem.Campaign.Current?.EncyclopediaManager;
            if (manager == null)
            {
                return "The encyclopedia is not available here.";
            }

            int dash = link.IndexOf('-');
            if (dash <= 0 || dash == link.Length - 1)
            {
                _log.Warn($"Encyclopedia link without a page part: '{link}'.");
                return EngineWords.NoEncyclopediaEntry;
            }

            string pageType = link.Substring(0, dash);
            string stringId = link.Substring(dash + 1);
            TaleWorlds.CampaignSystem.Encyclopedia.EncyclopediaPage? page = null;
            foreach (TaleWorlds.CampaignSystem.Encyclopedia.EncyclopediaPage candidate in manager.GetEncyclopediaPages())
            {
                if (Array.IndexOf(candidate.GetIdentifierNames(), pageType) >= 0)
                {
                    page = candidate;
                    break;
                }
            }

            if (page == null)
            {
                _log.Warn($"Encyclopedia link names an unknown page: '{link}'.");
                return EngineWords.NoEncyclopediaEntry;
            }

            TaleWorlds.ObjectSystem.MBObjectBase? target = page.GetObject(pageType, stringId);
            if (target == null || !page.IsValidEncyclopediaItem(target))
            {
                _log.Debug($"Encyclopedia link refused by its page: '{link}' ({(target == null ? "no such object" : "not a valid entry")}).");
                return "No encyclopedia page for this entry.";
            }

            if (Narration.ReflectionAccess.ReadProperty<object>(manager, "_executeLink", _log) == null)
            {
                _log.Warn($"The encyclopedia's link callback is not set; '{link}' cannot open from here.");
                return "The encyclopedia cannot open from here.";
            }

            _log.Debug(
                $"Encyclopedia link '{link}' from state {TaleWorlds.Core.GameStateManager.Current?.ActiveState?.GetType().Name ?? "none"}, "
                + $"top screen {TaleWorlds.ScreenSystem.ScreenManager.TopScreen?.GetType().Name ?? "none"}.");
            manager.GoToLink(pageType, stringId);
            return null;
        }

        public bool OpenTheMapsMenu()
        {
            object? map = Abstractions.Adapters.GameLocation.TopMapScreen();
            return map != null && Narration.ReflectionAccess.InvokeParameterlessMethod(map, Narration.ScreenEscape.MapsMenu, _log);
        }

        /// <summary>
        /// The order panel as the mod's behavior in the running scene reads it, for the
        /// order overlay; null outside a scene (round 132: asked of the game's scene).
        /// </summary>
        public OrderPanel? ReadOrderPanel()
            => Mission.Current?.GetMissionBehavior<AccessMissionBehavior>()?.ReadOrderPanel();

        /// <summary>
        /// The player's place and the scene's edge, asked as the game's own handler asks them
        /// (MissionBoundaryCrossingHandler, v1.5.7; for a player on a ship it asks the ship's
        /// place, and the mod knows no ships yet). The nearest point of the edge is the
        /// engine's answer: the game puts whatever may not lie outside, such as a formation's
        /// place, onto that point.
        /// </summary>
        public AreaEdge? ReadAreaEdge()
        {
            Mission? mission = Mission.Current;
            if (mission == null || !(SceneNavigation.ReadPlayerState() is NavPlayerState player))
            {
                return null;
            }

            var here = new Vec2(player.X, player.Y);
            if (mission.IsPositionInsideBoundaries(here))
            {
                return AreaEdge.Inside;
            }

            Vec2 edge = mission.GetClosestBoundaryPosition(here);
            _log.Debug(FormattableString.Invariant($"Outside the area at {here.x:F1}, {here.y:F1}. The nearest point of its edge: {edge.x:F1}, {edge.y:F1}."));
            return AreaEdge.Outside(edge.x - here.x, edge.y - here.y, player.HeadingX, player.HeadingY);
        }

        /// <summary>The current text of a game text id, the way the game composes its own messages; null when absent.</summary>
        public string? FindText(string id) => TaleWorlds.Core.GameTexts.FindText(id)?.ToString();
    }
}
