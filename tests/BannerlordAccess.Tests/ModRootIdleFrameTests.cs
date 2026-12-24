using BannerlordAccess.Tests.Audio;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests
{
    /// <summary>
    /// How much memory a frame takes in which nothing happens (round 169): no key is down, nothing
    /// changes, nothing is said and nothing goes into the log. Most frames are like that, and what
    /// they take the runtime has to collect again. The adapters to the game are fakes here, so what
    /// those take is not in these numbers.
    ///
    /// Five things in the mod's code take it. The numbers are those of a program of 64 bits.
    /// 1. The place that the clock over the keys' work is told: "on " with the name of the screen on
    ///    top, a new text in every frame (ModRoot.Tick). For MapScreen that is 56 bytes.
    /// 2. The list of the companions' names, for each question to the engine that first takes dead
    ///    screens off its stack (NarrationCoordinator.PurgeDeadContexts). With no companion there it is
    ///    40 bytes.
    /// 3. The flag of the story notices, for each of those questions that asks whether one is up
    ///    (NarrationCoordinator.FindShowingModalOverlay): 24 bytes. The game loads the view model of
    ///    these notices before its first screen (GauntletSceneNotification, read from the game's code,
    ///    v1.5.7), so it is there from the start.
    /// 4. Two steps of the engine's upkeep, while a screen is up: 64 bytes. What their lambdas hold is
    ///    made as the step begins, also where it has nothing to do (LetGoOfTheListLeft and
    ///    GoOnFromARowThatWent).
    /// 5. What is read of a menu through reflection. Whether the map's keys reach under it depends on
    ///    whether it shows a row (NarrationCoordinator.MapKeysReach), so each such question reads all
    ///    of its rows. That is asked once in a frame at the main menu, and nine times in a menu over the
    ///    map. Three of the nine are for the game's time keys (NarrationCoordinator.TimeKeysReach).
    ///    Those also ask whether the menu waits, and where it does, for the row in focus.
    ///
    /// Each limit is a little above what a frame takes today, and lower than what it would take with one
    /// more question to the engine. The room is for the runtime: where it collects memory in between,
    /// about 1200 bytes come on top, once for each time.
    /// </summary>
    public class ModRootIdleFrameTests : ModRootHarness
    {
        private const int Frames = 1000;

        public ModRootIdleFrameTests() =>
            TheGameLoads("TaleWorlds.Core.ViewModelCollection.Information.SceneNotificationVM", new FakeSceneNotification());

        /// <summary>1264 bytes with six rows.</summary>
        [Fact]
        public void At_the_main_menu()
        {
            ArriveAtTheMainMenu();
            _screens.TopScreenName = "GauntletInitialScreen";
            var menu = new FakeMenuViewModel();
            for (int row = 1; row <= 6; row++)
            {
                menu.MenuOptions.Add(new FakeMenuOption("Row " + row));
            }

            TheGameLoads("TaleWorlds.MountAndBlade.ViewModelCollection.InitialMenu.InitialMenuVM", menu);

            AnIdleFrameTakesLessThan(1290, "at the main menu");
        }

        /// <summary>736 bytes: 56 for the text, and eleven questions to the engine, ten of which ask for the story notices.</summary>
        [Fact]
        public void On_the_open_map()
        {
            OnTheCampaignMap();

            AnIdleFrameTakesLessThan(760, "on the open map");
        }

        /// <summary>18736 bytes with four options, in a menu that waits: a siege's. With one option it is 10888.</summary>
        [Fact]
        public void In_a_menu_over_the_map()
        {
            OnTheFirstOptionOfASiege(isEnabled: false);
            for (int option = 2; option <= 4; option++)
            {
                _menu!.ItemList.Add(new FakeGameMenuItemVM("Option " + option));
            }

            AnIdleFrameTakesLessThan(18770, "in a siege's menu");
        }

        /// <summary>232 bytes: 64 for the text, and three questions to the engine, two of which ask for the story notices.</summary>
        [Fact]
        public void In_a_scene()
        {
            _location.IsInScene = true;
            _screens.TopScreenName = "MissionScreen";

            AnIdleFrameTakesLessThan(260, "in a scene");
        }

        private void AnIdleFrameTakesLessThan(long limit, string where)
        {
            // What comes with the place itself is over by then.
            _input.ReleaseAll();
            RunFrames(300);
            int spoken = _speech.Spoken.Count;
            int logged = _sink.Entries.Count;

            Allocations.TakesLessThan(limit * Frames, $"{Frames} idle frames {where}", () => RunFrames(Frames));

            Assert.Equal(spoken, _speech.Spoken.Count);
            Assert.Equal(logged, _sink.Entries.Count);
        }

        private void RunFrames(int count)
        {
            for (int frame = 0; frame < count; frame++)
            {
                NextFrame();
                _timing.Calls.Clear(); // the fake's own notes: they would take memory as they grow
            }
        }
    }
}
