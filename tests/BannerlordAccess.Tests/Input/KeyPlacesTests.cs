using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// A key a player chose is the mod's alone wherever it is asked (round 153): the filter
    /// takes it from the game there. So a table asks a key that can change only where its
    /// action works. Each action of the smithy, the map and a scene in turn is given a key
    /// that no action has, and every table runs in each place as the mod runs it there: the
    /// key is asked in no place where its action does not work, and in one where it does.
    /// The places of Anywhere work everywhere, and the typing rest is the modes' own test.
    /// Behind a story notice the map's keys are asked wherever it comes up, to say that they
    /// rest (round 158): the game takes no key there, so it loses none.
    /// </summary>
    public class KeyPlacesTests
    {
        /// <summary>Where the player is, as the tables see it.</summary>
        private enum Where
        {
            Nowhere,
            OnAScreen,
            InTheSmithy,
            OnTheMap,
            OnAMenuOverTheMap,
            OnAWaitOverTheMap,
            OnAWaitWithRowsOverTheMap,
            InCharacterCreation,
            InAScene,
        }

        /// <summary>The places whose actions work there. The map's work on the screens over it, and its F4 reads the character in character creation.</summary>
        private static readonly Dictionary<Where, KeyPlace[]> WorksThere = new Dictionary<Where, KeyPlace[]>
        {
            { Where.Nowhere, Array.Empty<KeyPlace>() },
            { Where.OnAScreen, Array.Empty<KeyPlace>() },
            { Where.InTheSmithy, new[] { KeyPlace.Smithy } },
            { Where.OnTheMap, new[] { KeyPlace.Map } },
            { Where.OnAMenuOverTheMap, new[] { KeyPlace.Map } },
            { Where.OnAWaitOverTheMap, new[] { KeyPlace.Map } },
            { Where.OnAWaitWithRowsOverTheMap, new[] { KeyPlace.Map } },
            { Where.InCharacterCreation, new[] { KeyPlace.Map } },
            { Where.InAScene, new[] { KeyPlace.Scene } },
        };

        /// <summary>A key that no action of the catalog has, and that the filter can take.</summary>
        private static readonly Key Free = Enum.GetValues(typeof(Key)).Cast<Key>()
            .First(key => !KeyClaims.IsNeverTaken(key) && !KeyActions.All.SelectMany(action => action.Defaults).Any(chord => chord.Key == key));

        public static IEnumerable<object[]> SlotsOfAPlace =>
            KeyActions.All.Where(action => action.Place != KeyPlace.Anywhere).SelectMany(action => action.Slots).Select(slot => new object[] { slot.Id });

        [Theory]
        [MemberData(nameof(SlotsOfAPlace))]
        public void A_chosen_key_is_asked_only_where_its_action_works(string slotId)
        {
            KeySlot slot = KeyActions.All.SelectMany(action => action.Slots).Single(candidate => candidate.Id == slotId);
            var bindings = new KeyBindings(KeyActions.All);
            bindings.Choose(KeyChoices.None.With(slot, Free));

            var problems = new List<string>();
            bool askedWhereItWorks = false;
            foreach (Where where in Enum.GetValues(typeof(Where)))
            {
                bool works = WorksThere[where].Contains(slot.Action.Place);
                bool asked = IsAsked(where, bindings);
                askedWhereItWorks |= works && asked;
                if (asked && !works)
                {
                    problems.Add($"{slot.Id} on {Free} is asked {where}, and does not work there.");
                }
            }

            if (!askedWhereItWorks)
            {
                problems.Add($"{slot.Id} on {Free} is asked nowhere it works: this test does not see its tables.");
            }

            Problems.AssertNone(problems);
        }

        /// <summary>Whether the free key is asked in two frames there, with nothing pressed: each table asks all its keys then.</summary>
        private static bool IsAsked(Where where, KeyBindings bindings)
        {
            var input = new FakeInputSource();
            var reader = new FakeScreenReader();
            var log = new LogService(new FakeLogSink());
            var modes = new KeyModes { Use = KeyModeUse.InUse };
            modes.Set(KeyMode.Combat, where == Where.InAScene);
            var location = new FakeGameLocation
            {
                IsOnCampaignMap = WorksThere[where].Contains(KeyPlace.Map) && where != Where.InCharacterCreation,
                IsInCharacterCreation = where == Where.InCharacterCreation,
                IsInScene = where == Where.InAScene,
                IsAtMainMenu = where == Where.Nowhere || where == Where.OnAScreen,
            };

            // The tables the mod ticks in every frame, each behind its own gate, as the mod makes them.
            NarrationCoordinator coordinator = Coordinator(where, reader, log);
            var travel = new MapTravelNavigator(reader, new FakeMapTravelProvider(), log);
            NavigationHotkeys screens = KeyTables.Navigation(coordinator, input, bindings, modes);
            MapStatusHotkeys status = KeyTables.MapStatus(new FakeCampaignStatus(), reader, input, location, bindings: bindings, modes: modes);
            MapTimeHotkeys mapTime = KeyTables.MapTime(
                travel, () => coordinator.TimeKeysReach, input, location, new FakeStuckLockSentry(), bindings: bindings, modes: modes);
            MapTravelHotkeys mapTravel = KeyTables.MapTravel(travel, () => coordinator.MapKeysReach, input, location, bindings, modes);
            MapLookupHotkeys lookup = KeyTables.MapLookup(
                reader, new FakeMapLookupProvider(), travel, () => coordinator.MapKeysReach, input, location, log, bindings, modes);
            var list = new MapNoticesScreen(
                new FakeMapNotices(), new KeyQuestion(input, modes), _ => { }, _ => { }, reader, log, new FakeModalHost(), _ => { }, _ => { });
            OwnScreenHotkeys notices = KeyTables.MapNotices(
                input, list, OwnScreenHotkeys.OnTheOpenMap(location, () => coordinator.MapKeysReach), bindings, modes);
            SceneHotkeys? scene = where == Where.InAScene
                ? KeyTables.Scene(input, new FakeSceneKeyActions(), new ArrowTurn(), modes, bindings: bindings)
                : null;

            for (int frame = 0; frame < 2; frame++)
            {
                input.Press();
                mapTime.Tick();
                screens.Tick(1f / 60f);
                status.Tick();
                mapTravel.Tick();
                lookup.Tick(1f / 60f);
                notices.Tick();
                if (scene != null)
                {
                    scene.Tick(1f / 60f);
                    KeyTables.CombatKeysHeld(input, modes, bindings: bindings);
                }
            }

            return input.AskedFor.Contains(Free);
        }

        private sealed class FakeListScreen
        {
        }

        private sealed class FakeWaitScreen
        {
        }

        /// <summary>The coordinator, with the screen that is up there.</summary>
        private static NarrationCoordinator Coordinator(Where where, FakeScreenReader reader, LogService log)
        {
            var registry = new ScreenDescriptorRegistry();
            var coordinator = new NarrationCoordinator(reader, registry, log);
            switch (where)
            {
                case Where.OnAScreen:
                case Where.OnAMenuOverTheMap:
                case Where.InCharacterCreation:
                    registry.Register(typeof(FakeListScreen).FullName!, new ScreenDescriptor("List") { CustomListSource = (vm, _) => Rows(mainRow: false) });
                    coordinator.OnMovieLoaded("List", new FakeListScreen());
                    break;
                case Where.InTheSmithy:
                    registry.Register(
                        typeof(FakeListScreen).FullName!,
                        new ScreenDescriptor("Smithy") { CustomListSource = (vm, _) => Rows(mainRow: true), HasMainRow = true });
                    coordinator.OnMovieLoaded("Smithy", new FakeListScreen());
                    break;
                case Where.OnAWaitOverTheMap:
                    // Held prisoner: a menu with no rows whose time runs, so the map's keys reach through it.
                    registry.Register(typeof(FakeWaitScreen).FullName!, new ScreenDescriptor("Wait") { GameTimeKeys = (vm, _) => true });
                    coordinator.OnMovieLoaded("Wait", new FakeWaitScreen());
                    break;
                case Where.OnAWaitWithRowsOverTheMap:
                    // A siege: a menu with rows whose time runs, from which the player can turn to the map's keys.
                    registry.Register(typeof(FakeWaitScreen).FullName!, new ScreenDescriptor("Wait")
                    {
                        CustomListSource = (vm, _) => Rows(mainRow: false),
                        GameTimeKeys = (vm, _) => true,
                        SuppressTabFocusCycle = true,
                        Shows = (vm, _) => "a siege",
                        MapTurn = new MapTurn((vm, _) => null, _ => "Map.", () => "On the map.", (vm, _) => null),
                    });
                    coordinator.OnMovieLoaded("Wait", new FakeWaitScreen());
                    break;
            }

            return coordinator;
        }

        private static ListSource Rows(bool mainRow) => new ListSource(
            count: () => 3,
            textAt: index => $"Row {index + 1}",
            isDisabledAt: _ => false,
            isHiddenAt: _ => false,
            activateAt: _ => { },
            marksAt: index => mainRow && index == 2 ? RowMarks.MainAction : RowMarks.None);
    }
}
