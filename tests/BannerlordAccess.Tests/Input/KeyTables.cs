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

        private static KeyReader Keys(IInputSource input, KeyModes? modes = null, KeyClaims? claims = null) =>
            new KeyReader(input, Bindings, modes, claims);

        /// <summary>The claims on the catalog's keys, as the filter in front of the game's keyboard asks them: a table made with them claims its keys there.</summary>
        internal static KeyClaims Claims(IInputSource input) => new KeyClaims(input, Bindings.OfAMode, new LogService(new FakeLogSink()));

        /// <param name="caret">The watch over the game's text field. Left out, no field has the keyboard.</param>
        internal static NavigationHotkeys Navigation(NarrationCoordinator coordinator, IInputSource input, LogService? log = null, CaretWatch? caret = null)
            => new NavigationHotkeys(coordinator, Keys(input), new SearchTyping(input), caret ?? new CaretWatch(new FakeTextCaret(), new FakeScreenReader()), log);

        /// <param name="modes">Which modes are on. Left out, none is in use: every key acts as it did before there were any.</param>
        internal static SceneHotkeys Scene(
            IInputSource input, ISceneKeyActions actions, ArrowTurn arrowTurn, KeyModes? modes = null, KeyClaims? claims = null)
            => new SceneHotkeys(Keys(input, modes, claims), actions, arrowTurn);

        /// <summary>What the focus patch asks at the game's own moment: whether F went down.</summary>
        internal static bool InteractKeyPressed(IInputSource input) => SceneHotkeys.InteractKeyPressed(Keys(input));

        /// <summary>What the combat patch asks: the moves whose keys are held.</summary>
        internal static CombatKeys CombatKeysHeld(IInputSource input, KeyModes? modes = null, KeyClaims? claims = null) =>
            CombatHotkeys.Held(Keys(input, modes, claims));

        internal static MapStatusHotkeys MapStatus(
            ICampaignStatusProvider status, IScreenReaderService screenReader, IInputSource input, IGameLocation location,
            Action? readScreenSummary = null)
            => new MapStatusHotkeys(status, screenReader, Keys(input), location, readScreenSummary ?? (() => { }));

        internal static MapTravelHotkeys MapTravel(
            MapTravelNavigator navigator, Func<bool> narrationContextActive, IInputSource input, IGameLocation location, IStuckLockSentry sentry)
            => new MapTravelHotkeys(navigator, narrationContextActive, Keys(input), location, sentry);

        internal static MapLookupHotkeys MapLookup(
            IScreenReaderService screenReader, IMapLookupProvider lookup, MapTravelNavigator travel, Func<bool> narrationContextActive,
            IInputSource input, IGameLocation location, LogService log)
            => new MapLookupHotkeys(screenReader, lookup, travel, narrationContextActive, Keys(input), location, log);

        internal static ModOptionsHotkeys ModOptions(IInputSource input, ModOptionsScreen screen) => new ModOptionsHotkeys(Keys(input), screen);

        internal static HearingQuizHotkeys HearingQuiz(IInputSource input, HearingQuiz quiz) => new HearingQuizHotkeys(Keys(input), quiz);

        internal static ConsoleHotkeys Console(IInputSource input, ConsoleWindow console, Func<bool>? isAltHeld = null) =>
            new ConsoleHotkeys(Keys(input), console, isAltHeld ?? (() => false));

        internal static SoundCheckHotkeys SoundCheck(IInputSource input, Action runSoundCheck) => new SoundCheckHotkeys(Keys(input), runSoundCheck);
    }
}
