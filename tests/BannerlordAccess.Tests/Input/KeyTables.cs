using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;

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

        private static KeyReader Keys(IInputSource input) => new KeyReader(input, Bindings);

        internal static NavigationHotkeys Navigation(NarrationCoordinator coordinator, IInputSource input, LogService? log = null)
            => new NavigationHotkeys(coordinator, Keys(input), new SearchTyping(input), log);

        internal static SceneHotkeys Scene(IInputSource input, ISceneKeyActions actions, ArrowTurn arrowTurn)
            => new SceneHotkeys(Keys(input), actions, arrowTurn);

        /// <summary>What the focus patch asks at the game's own moment: whether F went down.</summary>
        internal static bool InteractKeyPressed(IInputSource input) => SceneHotkeys.InteractKeyPressed(Keys(input));

        /// <summary>What the combat patch asks: the moves whose keys are held.</summary>
        internal static CombatKeys CombatKeysHeld(IInputSource input) => CombatHotkeys.Held(Keys(input));

        internal static MapStatusHotkeys MapStatus(
            ICampaignStatusProvider status, IScreenReaderService screenReader, IInputSource input, IGameLocation location)
            => new MapStatusHotkeys(status, screenReader, Keys(input), location);

        internal static MapTravelHotkeys MapTravel(
            MapTravelNavigator navigator, Func<bool> narrationContextActive, IInputSource input, IGameLocation location, IStuckLockSentry sentry)
            => new MapTravelHotkeys(navigator, narrationContextActive, Keys(input), location, sentry);

        internal static MapLookupHotkeys MapLookup(
            IScreenReaderService screenReader, IMapLookupProvider lookup, MapTravelNavigator travel, Func<bool> narrationContextActive,
            IInputSource input, IGameLocation location, LogService log)
            => new MapLookupHotkeys(screenReader, lookup, travel, narrationContextActive, Keys(input), location, log);

        internal static ModOptionsHotkeys ModOptions(IInputSource input, ModOptionsScreen screen) => new ModOptionsHotkeys(Keys(input), screen);

        internal static HearingQuizHotkeys HearingQuiz(IInputSource input, HearingQuiz quiz) => new HearingQuizHotkeys(Keys(input), quiz);

        internal static SoundCheckHotkeys SoundCheck(IInputSource input, Action runSoundCheck) => new SoundCheckHotkeys(Keys(input), runSoundCheck);
    }
}
