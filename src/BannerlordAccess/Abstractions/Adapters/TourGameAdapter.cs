using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The game as an unattended tour meets it (round 131), behind ITourGame. Read from the
    /// game's code, v1.5.7. A screen of the map's bar is opened by its element, as a click on
    /// the bar does; the encyclopedia and the game's options by the map screen's own calls,
    /// which its key and its escape menu make; and a screen is closed by the call its Escape
    /// ends in. The names stand in TourStops, where a contract test holds them to the game, so
    /// the mod keeps no reference to the SandBox assemblies. A question of the game is any of
    /// the three kinds its query manager shows. A read that fails is logged, named in Fault,
    /// and answered the way that stops the tour.
    /// </summary>
    public sealed class TourGameAdapter : ITourGame
    {
        private readonly LogService _log;
        private readonly Func<int> _savesRefused;

        public TourGameAdapter(LogService log, Func<int> savesRefused)
        {
            _log = log;
            _savesRefused = savesRefused;
        }

        public string? Fault { get; private set; }

        public bool IsMapUp => Read("whether the map is up", false, () =>
        {
            object? map = GameLocation.TopMapScreen();
            return map != null && ReflectionAccess.ReadProperty<bool>(map, TourStops.MapReady, _log);
        });

        public bool IsIronman => Read("whether the campaign is an ironman one", true, () => CampaignOptions.IsIronmanMode);

        public string TimeControl => Read(
            "the campaign's time", "unread", () => Campaign.Current?.TimeControlMode.ToString() ?? "without a campaign");

        public bool IsQuestionUp => Read("whether a question is up", true, InformationManager.IsAnyInquiryActive);

        public int SavesRefused => _savesRefused();

        public string? MapPopup => Read<string?>("the map's popups", "unread", () =>
        {
            object? map = GameLocation.TopMapScreen();
            return map == null ? null : TourStops.MapPopups.FirstOrDefault(flag => ReflectionAccess.ReadProperty<bool>(map, flag, _log));
        });

        public IReadOnlyList<string> BarElements => Read<IReadOnlyList<string>>(
            "the map's bar", Array.Empty<string>(), () => Elements().Select(Name).ToList());

        public string? Refusal(TourStop stop) => Read<string?>("the game's permission for " + stop.Name, "unread", () =>
        {
            if (stop.BarElement == null)
            {
                // Opened by the map screen's own call: its conditions are the map's popups, read before.
                return null;
            }

            INavigationElement? element = Element(stop);
            if (element == null)
            {
                // The course read the bar in this frame and found it: the opening that follows fails, and the tour stops.
                _log.Warn($"Tour: the map's bar has no {stop.BarElement} now; its permission for {stop.Name} was not read.");
                return null;
            }

            NavigationPermissionItem permission = element.Permission;
            return permission.IsAuthorized ? null : permission.ReasonString?.ToString() ?? string.Empty;
        });

        public void Open(TourStop stop) => Read("the opening of " + stop.Name, false, () =>
        {
            if (stop.BarElement != null)
            {
                INavigationElement? element = Element(stop);
                element?.OpenView();
                if (element == null)
                {
                    _log.Warn($"Tour: the map's bar has no {stop.BarElement}; {stop.Name} was not opened.");
                }

                return element != null;
            }

            object? map = GameLocation.TopMapScreen();
            if (map != null && ReflectionAccess.TryInvokeInheritedFunction(map, stop.OpenCall!, _log, out _))
            {
                return true;
            }

            _log.Warn($"Tour: the map screen's call '{stop.OpenCall}' could not be made; {stop.Name} was not opened.");
            return false;
        });

        public bool IsOpen(TourStop stop) => Read("whether " + stop.Name + " is open", true, () =>
        {
            ScreenBase? top = ScreenManager.TopScreen;
            return top != null && top.GetType().FullName == stop.ScreenType
                && (stop.OpenFlag == null || ReflectionAccess.ReadProperty<bool>(top, stop.OpenFlag, _log));
        });

        public bool Close(TourStop stop) => Read("the closing of " + stop.Name, false, () =>
        {
            ScreenBase? top = ScreenManager.TopScreen;
            if (top == null || top.GetType().FullName != stop.ScreenType)
            {
                _log.Warn($"Tour: {stop.Name} is not on top, {top?.GetType().FullName ?? "no screen"} is; nothing was closed.");
                return false;
            }

            int lastDot = stop.CloseCall.LastIndexOf('.');
            object? target = lastDot < 0 ? top : ReflectionAccess.ReadProperty<object>(top, stop.CloseCall.Substring(0, lastDot), _log);
            if (target != null && ReflectionAccess.TryInvokeInheritedFunction(target, stop.CloseCall.Substring(lastDot + 1), _log, out _))
            {
                return true;
            }

            _log.Warn($"Tour: the call '{stop.CloseCall}' could not be made on {top.GetType().FullName}.");
            return false;
        });

        private IEnumerable<INavigationElement> Elements()
        {
            object? map = GameLocation.TopMapScreen();
            INavigationHandler? bar = map == null ? null : ReflectionAccess.ReadProperty<INavigationHandler?>(map, TourStops.MapBar, _log);
            return bar?.GetElements() ?? Enumerable.Empty<INavigationElement>();
        }

        private INavigationElement? Element(TourStop stop) => Elements().FirstOrDefault(element => Name(element) == stop.BarElement);

        private static string Name(INavigationElement element) => element.GetType().FullName ?? element.GetType().Name;

        private T Read<T>(string what, T failed, Func<T> read)
        {
            try
            {
                return read();
            }
            catch (Exception exception)
            {
                Fault ??= what;
                _log.Error($"Tour: {what} could not be read.", exception);
                return failed;
            }
        }
    }
}
