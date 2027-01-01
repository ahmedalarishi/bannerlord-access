using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// Makes each key table over a scripted keyboard, as the mod makes it over the game's
    /// (round 146): with every action on the keys it starts with. Every test that needs a
    /// table makes it here. So a test of a gesture says which keys go down and what follows,
    /// and nothing about what a table reads its keys through: the tables came to ask for
    /// actions, and only this file changed for it.
    /// </summary>
    internal static class KeyTables
    {
        private static readonly KeyBindings Bindings = new KeyBindings(KeyActions.All);

        private static KeyReader Keys(IInputSource input, KeyModes? modes = null, KeyClaims? claims = null, KeyBindings? bindings = null) =>
            new KeyReader(input, bindings ?? Bindings, modes, claims);

        /// <summary>The keyboard as the patches on the game's methods read it: every action on the keys it starts with.</summary>
        internal static KeyReader ForThePatches(IInputSource input) => Keys(input);

        /// <summary>The claims on the catalog's keys, as the filter in front of the game's keyboard asks them: a table made with them claims its keys there.</summary>
        internal static KeyClaims Claims(IInputSource input) => new KeyClaims(input, Bindings.OfAMode, new LogService(new FakeLogSink()));

        /// <param name="caret">The watch over the game's text field. Left out, no field has the keyboard.</param>
        internal static NavigationHotkeys Navigation(NarrationCoordinator coordinator, IInputSource input, LogService? log = null, CaretWatch? caret = null)
            => new NavigationHotkeys(coordinator, Keys(input), new SearchTyping(input), caret ?? new CaretWatch(new FakeTextCaret(), new FakeScreenReader()), log);

        /// <summary>The same over keys a player chose (round 153), with the modes and the claims they are read with.</summary>
        internal static NavigationHotkeys Navigation(
            NarrationCoordinator coordinator, IInputSource input, KeyBindings bindings, KeyModes modes, KeyClaims? claims = null)
            => new NavigationHotkeys(
                coordinator, Keys(input, modes, claims, bindings), new SearchTyping(input), new CaretWatch(new FakeTextCaret(), new FakeScreenReader()), null);

        /// <param name="modes">Which modes are on. Left out, none is in use: every key acts as it did before there were any.</param>
        /// <param name="bindings">The keys a player chose. Left out, every action is on the keys it starts with.</param>
        internal static SceneHotkeys Scene(
            IInputSource input, ISceneKeyActions actions, ArrowTurn arrowTurn, KeyModes? modes = null, KeyClaims? claims = null,
            KeyBindings? bindings = null)
            => new SceneHotkeys(Keys(input, modes, claims, bindings), actions, arrowTurn);

        /// <summary>What the focus patch asks at the game's own moment: whether F went down.</summary>
        internal static bool InteractKeyPressed(IInputSource input) => SceneHotkeys.InteractKeyPressed(Keys(input));

        /// <summary>What the combat patch asks: the moves whose keys are held.</summary>
        internal static CombatKeys CombatKeysHeld(IInputSource input, KeyModes? modes = null, KeyClaims? claims = null, KeyBindings? bindings = null) =>
            CombatHotkeys.Held(Keys(input, modes, claims, bindings));

        internal static MapStatusHotkeys MapStatus(
            ICampaignStatusProvider status, IScreenReaderService screenReader, IInputSource input, IGameLocation location,
            Action? readScreenSummary = null, KeyBindings? bindings = null, KeyModes? modes = null)
            => new MapStatusHotkeys(status, screenReader, Keys(input, modes, bindings: bindings), location, () => false, readScreenSummary ?? (() => { }));

        /// <param name="waitMenu">The game's menu that waits. Left out, none is up.</param>
        /// <param name="screens">Who has the keyboard, for the log. Left out, the map.</param>
        internal static MapTimeHotkeys MapTime(
            MapTravelNavigator navigator, Func<TimeKeysReach> reach, IInputSource input, IGameLocation location, IStuckLockSentry sentry,
            IWaitMenu? waitMenu = null, IGameScreens? screens = null, LogService? log = null, KeyBindings? bindings = null, KeyModes? modes = null)
            => new MapTimeHotkeys(
                navigator, reach, Keys(input, modes, bindings: bindings), location, sentry,
                waitMenu ?? new FakeWaitMenu(), screens ?? new FakeGameScreens(), log ?? new LogService(new FakeLogSink()));

        internal static MapTravelHotkeys MapTravel(
            MapTravelNavigator navigator, Func<MapKeysReach> reach, IInputSource input, IGameLocation location,
            KeyBindings? bindings = null, KeyModes? modes = null)
            => new MapTravelHotkeys(navigator, reach, Keys(input, modes, bindings: bindings), location);

        /// <param name="openPage">What opens an encyclopedia page by its link. Left out, nothing does.</param>
        internal static MapLookupHotkeys MapLookup(
            IScreenReaderService screenReader, IMapLookupProvider lookup, MapTravelNavigator travel, Func<MapKeysReach> reach,
            IInputSource input, IGameLocation location, LogService log, KeyBindings? bindings = null, KeyModes? modes = null,
            Action<string?>? openPage = null)
            => new MapLookupHotkeys(
                screenReader, lookup, travel, reach, Keys(input, modes, bindings: bindings), location, log, openPage ?? (_ => { }));

        internal static OwnScreenHotkeys ModOptions(IInputSource input, ModOptionsScreen screen) =>
            new OwnScreenHotkeys(Keys(input), screen, AnywhereActions.Options);

        /// <summary>The same over keys a player chose (round 153), with the modes they are read with.</summary>
        internal static OwnScreenHotkeys ModOptions(IInputSource input, ModOptionsScreen screen, KeyBindings bindings, KeyModes modes) =>
            new OwnScreenHotkeys(Keys(input, modes, bindings: bindings), screen, AnywhereActions.Options);

        /// <summary>The list of the map's notices, on its own key and on the one that goes on from panel to panel.</summary>
        /// <param name="opensHere">Whether its key opens it now. Left out, it does.</param>
        internal static OwnScreenHotkeys MapNotices(
            IInputSource input, OwnScreen screen, Func<bool>? opensHere = null, KeyBindings? bindings = null, KeyModes? modes = null) =>
            new OwnScreenHotkeys(Keys(input, modes, bindings: bindings), screen, MapActions.Notices, opensHere ?? (() => true), ScreenActions.NextPanel);

        /// <summary>A screen that a row of a menu opens, and no key of its own.</summary>
        internal static OwnScreenHotkeys FromAMenu(IInputSource input, OwnScreen screen, KeyBindings? bindings = null, KeyModes? modes = null) =>
            new OwnScreenHotkeys(Keys(input, modes, bindings: bindings), screen);

        internal static HearingQuizHotkeys HearingQuiz(IInputSource input, HearingQuiz quiz) => new HearingQuizHotkeys(Keys(input), quiz);

        internal static ConsoleHotkeys Console(IInputSource input, ConsoleWindow console, Func<bool>? isAltHeld = null) =>
            new ConsoleHotkeys(Keys(input), console, isAltHeld ?? (() => false));

        internal static SoundCheckHotkeys SoundCheck(IInputSource input, Action runSoundCheck) => new SoundCheckHotkeys(Keys(input), runSoundCheck);
    }
}
