using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// Map lookup through the real key table (rounds 84 and 85): a camera panned away
    /// from the party speaks one short line as the pan's key is let go; a following camera
    /// stays quiet; where the game sends its camera to a place, the place is said at once; Period reads the details of what the player turned to last, the chosen
    /// place or the ground (round 158), on the party too; Shift+G clicks where the
    /// camera looks (travel there, or hold position on the party); PageUp and
    /// PageDown zoom with tap-or-hold; Home returns the camera through the game's own
    /// move; nothing happens off the map or while a screen owns the keys.
    /// </summary>
    public class MapLookupHotkeysTests
    {
        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeGameLocation _location = new FakeGameLocation { IsOnCampaignMap = true };
        private readonly FakeMapLookupProvider _lookup = new FakeMapLookupProvider();
        private readonly FakeMapTravelProvider _travel = new FakeMapTravelProvider();
        private readonly MapTravelNavigator _navigator;
        private readonly LogService _log = new LogService(new FakeLogSink());
        private readonly List<string?> _pagesAskedFor = new List<string?>();
        private readonly FakeGameKeyBindings _game = new FakeGameKeyBindings();
        private MapKeysReach _reach = MapKeysReach.Everything;

        public MapLookupHotkeysTests()
        {
            _navigator = new MapTravelNavigator(_reader, _travel, _log);
        }

        private MapLookupHotkeys Create(KeyBindings? bindings = null)
        {
            _travel.Destinations.Add(new MapDestination("poros", "Poros", 12f, 20f, MapDestinationCategories.Towns));
            _travel.Tooltips["poros"] = PorosTooltip;
            _travel.Links["poros"] = PorosLink;
            return KeyTables.MapLookup(_reader, _lookup, _navigator, () => _reach, _input, _location, _log, bindings, openPage: _pagesAskedFor.Add);
        }

        private const string PorosTooltip = "Poros. Owner. Clan: Leonipardes";
        private const string PorosDetails = PorosTooltip + ".";
        private const string PorosLink = "Settlement-poros";
        private const string PorosRow = "Poros, northeast, about 2 hours away, 1 of 1.";
        private const string GroundAt20 = "Steppe, east, about 2 hours away.";

        /// <summary>The camera stands 2 units beside the party. The pan's key goes down and takes it to a point 20 units east of the party.</summary>
        private void PanTo20(MapLookupHotkeys hotkeys)
        {
            StandAt2(hotkeys);
            PanOn(hotkeys, 18f);
        }

        private void StandAt2(MapLookupHotkeys hotkeys)
        {
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
        }

        /// <summary>The pan's key is held, and the camera moves on along the same line: a frame of a fiftieth of a second for each step.</summary>
        private void PanOn(MapLookupHotkeys hotkeys, params float[] steps)
        {
            foreach (float step in steps)
            {
                Move(step);
                HoldOn(hotkeys);
            }
        }

        /// <summary>A frame in which the pan's key is held, and other keys may go down.</summary>
        private void HoldOn(MapLookupHotkeys hotkeys, params Key[] keys)
        {
            _input.Hold(Key.W);
            Tick(hotkeys, 0.02f, keys);
        }

        /// <summary>The camera moves on with no key of the pan's, as after a zoom.</summary>
        private void MoveOn(MapLookupHotkeys hotkeys, params float[] steps)
        {
            foreach (float step in steps)
            {
                Move(step);
                Tick(hotkeys, 0.02f);
            }
        }

        private void Move(float step) =>
            _lookup.Camera = new MapCameraPoint(_lookup.Camera!.Value.X + step, 0f, isLockedToParty: false);

        /// <summary>The pan's key comes up, or has come up: a frame without it. The camera stops with it.</summary>
        private void LetGo(MapLookupHotkeys hotkeys) => Tick(hotkeys, 0.016f);

        /// <summary>For longer than any line waits.</summary>
        private void StandStill(MapLookupHotkeys hotkeys)
        {
            for (int frame = 0; frame < 50; frame++)
            {
                Tick(hotkeys, 0.016f);
            }
        }

        private void Tick(MapLookupHotkeys hotkeys, float dt, params Key[] keys)
        {
            _input.Press(keys);
            hotkeys.Tick(dt);
            _input.ReleaseAll();
        }

        private string Last => _reader.Announced.Last().Text;

        private void ShiftG(MapLookupHotkeys hotkeys)
        {
            _input.Hold(Key.LeftShift);
            Tick(hotkeys, 0.016f, Key.G);
        }

        private void CtrlPeriod(MapLookupHotkeys hotkeys)
        {
            _input.Hold(Key.LeftControl);
            Tick(hotkeys, 0.016f, Key.Period);
        }

        /// <summary>
        /// Round 162, the owner's word: nothing while the key is held, and the line at once as it is
        /// let go. A pan by keys stops with its key.
        /// </summary>
        [Fact]
        public void APannedCameraSpeaksOneShortLine_AsSoonAsTheKeyIsLetGo()
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);
            Assert.Empty(_reader.Announced);

            LetGo(hotkeys);
            Assert.Equal((GroundAt20, AnnouncementPriority.Interrupt), Assert.Single(_reader.Announced));

            StandStill(hotkeys); // still there: no repeat
            Assert.Single(_reader.Announced);
        }

        /// <summary>Every key that the game pans with, on the key it is bound to now, and two at once: the line comes as the last one is let go.</summary>
        [Fact]
        public void EachOfTheGamesPanKeysCounts_AndTheLastOneThatIsLetGo()
        {
            foreach (Key key in new[] { Key.W, Key.A, Key.S, Key.D })
            {
                _reader.Announced.Clear();
                _travel.Destinations.Clear();
                MapLookupHotkeys hotkeys = Create();
                StandAt2(hotkeys);

                Move(18f);
                Tick(hotkeys, 0.02f, key, Key.D);
                Tick(hotkeys, 0.02f, key);
                Assert.Empty(_reader.Announced);

                LetGo(hotkeys);
                Assert.Equal(GroundAt20, Assert.Single(_reader.Announced).Text);
            }
        }

        [Fact]
        public void APanKeyThatWasMovedInTheGamesOptions_IsThePanKey()
        {
            _game.Keys[GameKeyId.MapMoveUp] = Key.K;
            MapLookupHotkeys hotkeys = Create(new KeyBindings(KeyActions.All, _game));
            StandAt2(hotkeys);

            Move(18f);
            Tick(hotkeys, 0.02f, Key.K);
            LetGo(hotkeys);

            Assert.Equal((GroundAt20, AnnouncementPriority.Interrupt), Assert.Single(_reader.Announced));
        }

        /// <summary>A pan is the key that is held. However little the camera has moved with it, or not at all, the player hears where it stands.</summary>
        [Theory]
        [InlineData(0f)]
        [InlineData(0.008f)] // one short frame at the closest view
        public void TheShortestTap_IsAPan(float moved)
        {
            MapLookupHotkeys hotkeys = Create();
            StandAt2(hotkeys);

            PanOn(hotkeys, moved);
            LetGo(hotkeys);

            Assert.Equal("Steppe, east, less than an hour away.", Assert.Single(_reader.Announced).Text);
        }

        /// <summary>
        /// At the map's edge the game sets the camera back in each frame and moves it by that frame's
        /// step again (MapCameraView, read from the game's code, v1.5.7). So with the key held it
        /// trembles by what one frame is longer than the next: it stands and moves in turn. Nothing is
        /// said of that, and the line comes with the key, whether or not the camera moved last.
        /// </summary>
        [Theory]
        [InlineData(0.3f, 0f, 0f, -0.2f, 0f, 0f, 0f)]
        [InlineData(0f, 0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(0.2f, -0.2f, 0.2f, -0.2f, 0.2f, -0.2f, 0.2f)]
        public void AtTheMapsEdge_NothingIsSaidWhileTheKeyIsHeld_AndTheLineComesWithIt(params float[] trembling)
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Terrain = (_, __) => null;
            PanTo20(hotkeys);

            for (int time = 0; time < 40; time++)
            {
                PanOn(hotkeys, trembling);
            }

            Assert.Empty(_reader.Announced);
            LetGo(hotkeys);
            Assert.Equal("Off the map.", Assert.Single(_reader.Announced).Text);
            StandStill(hotkeys);
            Assert.Single(_reader.Announced);
        }

        /// <summary>
        /// What moves the camera with no key of the pan's, such as a zoom while it is free, is read once
        /// the camera has stood still for a moment. It is no answer to a key, so it cuts nothing off:
        /// "Camera height" of the same zoom may still be read then.
        /// </summary>
        [Fact]
        public void ACameraThatMovedWithoutAPanKey_IsReadOnceItHasStoodStill_AndCutsNothingOff()
        {
            MapLookupHotkeys hotkeys = Create();
            StandAt2(hotkeys);
            float[] easing = Enumerable.Range(0, 35).Select(step => (float)System.Math.Pow(0.84, step)).ToArray();

            MoveOn(hotkeys, easing);
            Assert.Empty(_reader.Announced);
            StandStill(hotkeys);

            Assert.Equal(("Steppe, east, less than an hour away.", AnnouncementPriority.High), Assert.Single(_reader.Announced));
        }

        /// <summary>
        /// A camera that follows another party than the player's is no pan either. A stop of a quarter
        /// second is not read, nor do two of them add up to a rest. Its rest is read.
        /// </summary>
        [Fact]
        public void AShortStopOfACameraThatMovesByItself_IsNotItsRest()
        {
            MapLookupHotkeys hotkeys = Create();
            StandAt2(hotkeys);
            float[] aStop = new float[12];

            MoveOn(hotkeys, 6f, 6f);
            MoveOn(hotkeys, aStop);
            MoveOn(hotkeys, 3f);
            MoveOn(hotkeys, aStop);
            MoveOn(hotkeys, 3f);
            Assert.Empty(_reader.Announced);
            StandStill(hotkeys);

            Assert.Equal((GroundAt20, AnnouncementPriority.High), Assert.Single(_reader.Announced));
        }

        /// <summary>A line that was due is gone once the camera was with the party again, as after a click on the map.</summary>
        [Fact]
        public void ALineThatWasDue_IsGoneOnceTheCameraWasWithTheParty()
        {
            MapLookupHotkeys hotkeys = Create();
            StandAt2(hotkeys);
            MoveOn(hotkeys, 6f, 6f, 6f);

            _lookup.Camera = new MapCameraPoint(20f, 0f, isLockedToParty: true);
            Tick(hotkeys, 0.016f);
            _lookup.Camera = new MapCameraPoint(20f, 0f, isLockedToParty: false);
            StandStill(hotkeys);

            Assert.Empty(_reader.Announced);
        }

        /// <summary>
        /// Found in round 146: the short line of the resting camera came 0.26 seconds after Period's
        /// answer began, and cut it off. Once Period has told the point, the short line is not said:
        /// neither where the pan's key is held a moment longer, nor where it comes up in the frame in
        /// which Period goes down.
        /// </summary>
        [Theory]
        [InlineData(true, 10)]
        [InlineData(true, 0)]
        [InlineData(false, 0)]
        public void OnceAKeyHasAnswered_TheShortLineOfTheSamePanIsNotSaidIntoIt(bool isHeldAsPeriodGoesDown, int framesHeldOn)
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);

            if (isHeldAsPeriodGoesDown)
            {
                HoldOn(hotkeys, Key.Period);
            }
            else
            {
                Tick(hotkeys, 0.02f, Key.Period);
            }

            PanOn(hotkeys, Enumerable.Repeat(0.1f, framesHeldOn).ToArray());
            LetGo(hotkeys);
            StandStill(hotkeys);

            Assert.StartsWith(GroundAt20 + " Nearest settlement", Assert.Single(_reader.Announced).Text);
        }

        /// <summary>The same for a bracket, a category key and M: their line stands, and Period reads the place they named.</summary>
        [Fact]
        public void ABracketBeforeTheShortLine_TakesItsPlace_AndPeriodReadsThePlace()
        {
            foreach ((System.Action key, string said) in new (System.Action, string)[]
            {
                (_navigator.CycleNext, PorosRow),
                (_navigator.CycleCategoryNext, "Towns: 1 destination."),
                (_navigator.AnnounceCurrent, PorosRow),
            })
            {
                _reader.Announced.Clear();
                _travel.Destinations.Clear();
                MapLookupHotkeys hotkeys = Create();
                PanTo20(hotkeys);

                key();
                PanOn(hotkeys, 0.1f, 0.1f, 0.1f);
                LetGo(hotkeys);
                StandStill(hotkeys);
                Assert.Equal(said, Assert.Single(_reader.Announced).Text);

                Tick(hotkeys, 0.016f, Key.Period);
                Assert.Equal(PorosDetails, Last);
            }
        }

        /// <summary>G sets off for the chosen place, and what it says of that stands too. The player looks at the ground all the same: the pan turned to it, and G turns to nothing.</summary>
        [Fact]
        public void TheAnswerOfTheTravelKey_StandsToo_AndPeriodReadsTheGround()
        {
            MapLookupHotkeys hotkeys = Create();
            _navigator.CycleNext();
            _reader.Announced.Clear();
            PanTo20(hotkeys);

            _navigator.TravelToSelected();
            PanOn(hotkeys, 0f);
            LetGo(hotkeys);
            StandStill(hotkeys);
            Assert.StartsWith("Traveling to Poros", Assert.Single(_reader.Announced).Text);

            Tick(hotkeys, 0.016f, Key.Period);
            Assert.StartsWith(GroundAt20 + " Nearest settlement", Last);
        }

        /// <summary>Each answer counts anew: a second one while the key is held stands as the first does.</summary>
        [Fact]
        public void ASecondAnswerInOnePan_StandsAsTheFirst()
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);

            _navigator.CycleNext();
            PanOn(hotkeys, Enumerable.Repeat(0.1f, 10).ToArray());
            _navigator.CycleNext();
            PanOn(hotkeys, Enumerable.Repeat(0.1f, 10).ToArray());
            LetGo(hotkeys);
            StandStill(hotkeys);

            Assert.Equal(new[] { PorosRow, PorosRow }, _reader.Announced.Select(line => line.Text));
        }

        private const string TheDate = "Day 12 of Summer, year 1084. Paused.";

        /// <summary>
        /// Round 162: any other key that was answered a moment before the pan's comes up, such as F1 or
        /// a key of the time, says nothing of where the player looks. So the line is wanted, and waits
        /// for that answer, which has hardly begun. One that is longer ago it cuts off, as every key does.
        /// </summary>
        [Theory]
        [InlineData(0, AnnouncementPriority.High)]
        [InlineData(1, AnnouncementPriority.High)]
        [InlineData(10, AnnouncementPriority.High)]
        [InlineData(15, AnnouncementPriority.Interrupt)]
        public void TheLineWaitsForAnotherKeysAnswer_ThatHasHardlyBegun(int framesHeldOn, AnnouncementPriority priority)
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);

            _reader.Announce(TheDate, AnnouncementPriority.Interrupt);
            PanOn(hotkeys, new float[framesHeldOn]);
            LetGo(hotkeys);
            StandStill(hotkeys);

            Assert.Equal(new[] { (TheDate, AnnouncementPriority.Interrupt), (GroundAt20, priority) }, _reader.Announced);
        }

        /// <summary>The same for the zoom: with its key and the pan's let go together, the height is heard, and then the ground.</summary>
        [Fact]
        public void WithTheZoomLetGoInTheSameMoment_BothLinesAreHeard()
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);
            for (int frame = 0; frame < 30; frame++)
            {
                HoldOn(hotkeys, Key.PageDown);
            }

            _reader.Announced.Clear();
            LetGo(hotkeys);

            Assert.Equal(2, _reader.Announced.Count);
            Assert.StartsWith("Camera height", _reader.Announced[0].Text);
            Assert.Equal((GroundAt20, AnnouncementPriority.High), _reader.Announced[1]);
        }

        /// <summary>
        /// An answer from before the pan's key went down is over for the player: they press on. So a
        /// quick tap right after another key cuts that one's answer off, and each of several quick taps
        /// the line of the one before, so that they never queue.
        /// </summary>
        [Fact]
        public void AnAnswerFromBeforeThePan_IsCutOff_AlsoTheLineOfTheLastTap()
        {
            MapLookupHotkeys hotkeys = Create();
            StandAt2(hotkeys);
            _reader.Announce(TheDate, AnnouncementPriority.Interrupt);
            Tick(hotkeys, 0.016f);

            for (int tap = 0; tap < 3; tap++)
            {
                PanOn(hotkeys, 6f, 0f);
                LetGo(hotkeys);
            }

            Assert.Equal(4, _reader.Announced.Count);
            Assert.All(_reader.Announced, line => Assert.Equal(AnnouncementPriority.Interrupt, line.Priority));
            Assert.Equal(GroundAt20, Last);
        }

        /// <summary>
        /// A camera that is zoomed while it is free eases to its new height, and its point moves
        /// towards the mouse pointer meanwhile, an eighth of a second's worth of its speed in all
        /// (MapCameraView.GetMapCameraInput, read from the game's code, v1.5.7). What is left of
        /// that way when a key answers, or when the pan's key is let go, is no new move, however
        /// long it takes.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ACameraThatEasesOnAfterTheAnswer_IsNotReadAgain(bool answersAKey)
        {
            MapLookupHotkeys hotkeys = Create();
            StandAt2(hotkeys);
            float[] easing = Enumerable.Range(0, 30).Select(step => (float)System.Math.Pow(0.84, step)).ToArray();
            if (answersAKey)
            {
                MoveOn(hotkeys, 1f, 1f);
                Tick(hotkeys, 0.02f, Key.Period);
            }
            else
            {
                PanOn(hotkeys, 1f, 1f);
                MoveOn(hotkeys, 1f);
            }

            Assert.Single(_reader.Announced);
            MoveOn(hotkeys, easing);
            StandStill(hotkeys);

            Assert.Single(_reader.Announced);
        }

        /// <summary>A pan that goes on after the answer is a pan: the point where it ends is read, and is what Period reads then.</summary>
        [Fact]
        public void ACameraThatIsPannedOnAfterTheAnswer_IsReadWhereTheKeyIsLetGo()
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);
            PanOn(hotkeys, 1f);

            _navigator.CycleNext();
            PanOn(hotkeys, Enumerable.Repeat(1f, 20).ToArray());
            LetGo(hotkeys);
            Assert.Equal(new[] { PorosRow, "Steppe, east, about 4 hours away." }, _reader.Announced.Select(line => line.Text));

            Tick(hotkeys, 0.016f, Key.Period);
            Assert.StartsWith("Steppe, east, about 4 hours away. Nearest settlement", Last);
        }

        /// <summary>And a key that is pressed anew is a new pan, however soon after the answer and however short.</summary>
        [Fact]
        public void APanKeyPressedAnewAfterTheAnswer_IsANewPan()
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);
            HoldOn(hotkeys, Key.Period);
            LetGo(hotkeys);
            Assert.Single(_reader.Announced);

            PanOn(hotkeys, 0.5f);
            LetGo(hotkeys);

            Assert.Equal(2, _reader.Announced.Count);
            Assert.Equal((GroundAt20, AnnouncementPriority.Interrupt), _reader.Announced.Last());
        }

        /// <summary>Home in the middle of a pan: the camera is with the party from then on, and nothing of the pan is held against the next one.</summary>
        [Fact]
        public void APanAfterHomeInTheMiddleOfOne_IsRead()
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);
            HoldOn(hotkeys, Key.Home);
            _lookup.Camera = new MapCameraPoint(0f, 0f, isLockedToParty: true);
            HoldOn(hotkeys);
            StandStill(hotkeys);
            Assert.Equal("Camera back on your party.", Assert.Single(_reader.Announced).Text);

            PanTo20(hotkeys);
            LetGo(hotkeys);

            Assert.Equal(GroundAt20, Last);
        }

        // ---- the game sends its camera to a place, as its click on a notice does (round 162) ----

        /// <summary>The middle of Poros: the click sends the camera there, while the brackets measure to the gate beside it.</summary>
        private static readonly MapCameraPoint SentToPoros = new MapCameraPoint(13f, 21f, isLockedToParty: false, isSent: true);

        private const string GroundOfPoros = "Steppe, northeast, about 2 hours away.";
        private const string PorosAndItsGround = "Poros. " + GroundOfPoros;
        private const string GroundInTheSouth = "Steppe, south, about 4 hours away.";

        /// <summary>
        /// By the owner's word the place's name comes before the ground, and the place is what the
        /// brackets have chosen: Period, Ctrl plus Period and G act on it. It is said at the click, for
        /// the mod knows where the camera goes. The way there takes as long as the computer needs for it,
        /// and a line at its end would cut into what is said by then.
        /// </summary>
        [Fact]
        public void WhereTheGameSendsTheCameraToAPlace_ItIsNamedAtOnce_AndItIsChosen()
        {
            MapLookupHotkeys hotkeys = Create();
            StandAt2(hotkeys);

            _lookup.Camera = SentToPoros;
            hotkeys.TheGameTurnsTheCameraTo("poros");
            Assert.Equal((PorosAndItsGround, AnnouncementPriority.High), Assert.Single(_reader.Announced));
            StandStill(hotkeys);
            Assert.Single(_reader.Announced);

            Tick(hotkeys, 0.016f, Key.Period);
            Assert.Equal(PorosDetails, Last);
            CtrlPeriod(hotkeys);
            Assert.Equal(PorosLink, Assert.Single(_pagesAskedFor));
            _navigator.TravelToSelected();
            Assert.Equal("poros", Assert.Single(_travel.TravelRequests));
        }

        /// <summary>
        /// A second click on the same notice: the camera goes nowhere, and the player hears what they
        /// turned to all the same. The notice of a new army names no place.
        /// </summary>
        [Theory]
        [InlineData("poros", PorosAndItsGround)]
        [InlineData("a place of no list", GroundOfPoros)]
        [InlineData(null, GroundOfPoros)]
        public void EachClickIsAnswered_AlsoWhereTheCameraIsThereAlready(string? placeId, string said)
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = SentToPoros;

            hotkeys.TheGameTurnsTheCameraTo(placeId);
            StandStill(hotkeys);
            hotkeys.TheGameTurnsTheCameraTo(placeId);
            StandStill(hotkeys);

            Assert.Equal(new[] { said, said }, _reader.Announced.Select(line => line.Text));
        }

        /// <summary>A key on the way answers as anywhere, and nothing of the way is said into it. What a bracket turned to stays.</summary>
        [Fact]
        public void AKeyOnTheWay_IsNotCutOff_AndWhatItTurnedToStays()
        {
            MapLookupHotkeys hotkeys = Create();
            _travel.Destinations.Add(new MapDestination("sagora", "Sagora", 0f, 50f, MapDestinationCategories.Towns));
            _travel.Tooltips["sagora"] = "Sagora. Owner";
            StandAt2(hotkeys);
            _lookup.Camera = SentToPoros;
            hotkeys.TheGameTurnsTheCameraTo("poros");
            Tick(hotkeys, 0.016f);

            _navigator.CycleNext();
            StandStill(hotkeys);

            Assert.Equal(new[] { PorosAndItsGround, "Sagora, north, about 5 hours away, 2 of 2." }, _reader.Announced.Select(line => line.Text));
            Tick(hotkeys, 0.016f, Key.Period);
            Assert.Equal("Sagora. Owner.", Last);
        }

        /// <summary>
        /// The game sends its camera from other places too, such as the kingdom screen's armies and the
        /// notice of a new one. Nothing names such a point: its ground is read at once, and is what
        /// Period reads, whatever was chosen before. It is no answer to a key, so it cuts nothing off.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AWayThatNobodyTellsOf_IsReadAsItBegins_AndNamesNoPlace(bool afterANoticesPlace)
        {
            MapLookupHotkeys hotkeys = Create();
            StandAt2(hotkeys);
            if (afterANoticesPlace)
            {
                _lookup.Camera = SentToPoros;
                hotkeys.TheGameTurnsTheCameraTo("poros");
                StandStill(hotkeys);
            }
            else
            {
                _navigator.CycleNext();
            }

            _reader.Announced.Clear();
            _lookup.Camera = new MapCameraPoint(0f, -40f, isLockedToParty: false, isSent: true);
            Tick(hotkeys, 0.016f);
            Assert.Equal((GroundInTheSouth, AnnouncementPriority.High), Assert.Single(_reader.Announced));
            StandStill(hotkeys);
            Assert.Single(_reader.Announced);

            Tick(hotkeys, 0.016f, Key.Period);
            Assert.StartsWith(GroundInTheSouth + " Nearest settlement", Last);
        }

        /// <summary>The same for a notice's place that stands in no list of the brackets, and for a notice that turns the camera to no place.</summary>
        [Theory]
        [InlineData("a place of no list")]
        [InlineData(null)]
        public void ANoticesPlaceThatHasNoRow_IsReadAsTheGround(string? placeId)
        {
            MapLookupHotkeys hotkeys = Create();
            StandAt2(hotkeys);
            _navigator.CycleNext();

            _lookup.Camera = SentToPoros;
            hotkeys.TheGameTurnsTheCameraTo(placeId);
            StandStill(hotkeys);

            Assert.Equal(new[] { PorosRow, GroundOfPoros }, _reader.Announced.Select(line => line.Text));
            Tick(hotkeys, 0.016f, Key.Period);
            Assert.StartsWith(GroundOfPoros + " Nearest settlement", Last);
        }

        /// <summary>
        /// The camera stays where the game sent it while a list or a story notice is over the map. That
        /// is no new way: what was said of it is not said again as the map comes back. A screen in the
        /// map's place is another matter: as the map comes back, the game turns its camera to the party
        /// (MapScreen.OnActivate, read from the game's code, v1.5.7). One that is sent then was sent
        /// anew, as by a second "Show on map" for somebody in the same town, and the player hears where.
        /// </summary>
        [Theory]
        [InlineData(false, 1)]
        [InlineData(true, 2)]
        public void AWayThatWasSaid_IsSaidAgainOnlyWhereTheMapWasGone(bool leavesTheMap, int times)
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(0f, -40f, isLockedToParty: false, isSent: true);
            Tick(hotkeys, 0.016f);
            Assert.Single(_reader.Announced);

            Cover(hotkeys, leavesTheMap);
            StandStill(hotkeys);

            Assert.Equal(Enumerable.Repeat((GroundInTheSouth, AnnouncementPriority.High), times), _reader.Announced);
        }

        /// <summary>But a way that began under a screen is read once the map is back, as the one from the clan screen: "Show on map" closes it.</summary>
        [Fact]
        public void AWayThatBeganUnderAScreen_IsReadOnceTheMapIsBack()
        {
            MapLookupHotkeys hotkeys = Create();
            StandAt2(hotkeys);
            _location.IsOnCampaignMap = false;
            Tick(hotkeys, 0.016f);
            _lookup.Camera = new MapCameraPoint(0f, -40f, isLockedToParty: false, isSent: true);
            Tick(hotkeys, 0.016f);
            Assert.Empty(_reader.Announced);

            _location.IsOnCampaignMap = true;
            Tick(hotkeys, 0.016f);

            Assert.Equal(GroundInTheSouth, Assert.Single(_reader.Announced).Text);
        }

        /// <summary>Once the camera was with the party again, the same way is a new one.</summary>
        [Fact]
        public void TheSameWayAfterTheCameraCameBack_IsReadAgain()
        {
            MapLookupHotkeys hotkeys = Create();
            var way = new MapCameraPoint(0f, -40f, isLockedToParty: false, isSent: true);
            _lookup.Camera = way;
            Tick(hotkeys, 0.016f);
            _lookup.Camera = new MapCameraPoint(0f, 0f, isLockedToParty: true);
            Tick(hotkeys, 0.016f);

            _lookup.Camera = way;
            Tick(hotkeys, 0.016f);

            Assert.Equal(new[] { GroundInTheSouth, GroundInTheSouth }, _reader.Announced.Select(line => line.Text));
        }

        /// <summary>The player's own pan ends the game's way, and leaves the place as it leaves one that a bracket chose: the ground where they let go is read, and Period reads it.</summary>
        [Fact]
        public void APanOnTheWay_IsAPan()
        {
            MapLookupHotkeys hotkeys = Create();
            StandAt2(hotkeys);
            _lookup.Camera = SentToPoros;
            hotkeys.TheGameTurnsTheCameraTo("poros");
            Tick(hotkeys, 0.016f);

            PanTo20(hotkeys);
            LetGo(hotkeys);

            Assert.Equal(new[] { PorosAndItsGround, GroundAt20 }, _reader.Announced.Select(line => line.Text));
            Tick(hotkeys, 0.016f, Key.Period);
            Assert.StartsWith(GroundAt20 + " Nearest settlement", Last);
        }

        /// <summary>
        /// Where the mod cannot read where the camera goes, as after an update of the game, it says no
        /// ground of the place the camera leaves. The ground is read as the camera comes to rest.
        /// </summary>
        [Fact]
        public void WhereNothingSaysWhereTheCameraGoes_TheGroundIsReadAsItComesToRest()
        {
            MapLookupHotkeys hotkeys = Create();
            StandAt2(hotkeys);

            hotkeys.TheGameTurnsTheCameraTo("poros");
            Assert.Empty(_reader.Announced);
            MoveOn(hotkeys, 9f, 9f);
            StandStill(hotkeys);

            Assert.Equal((GroundAt20, AnnouncementPriority.High), Assert.Single(_reader.Announced));
            Tick(hotkeys, 0.016f, Key.Period);
            Assert.StartsWith(GroundAt20 + " Nearest settlement", Last);
        }

        [Fact]
        public void ACameraFollowingThePartyStaysQuiet()
        {
            MapLookupHotkeys hotkeys = Create();
            for (int i = 0; i < 5; i++)
            {
                _lookup.Camera = new MapCameraPoint(i * 3f, 0f, isLockedToParty: true);
                Tick(hotkeys, 0.016f);
            }

            Tick(hotkeys, 1f);
            Assert.Empty(_reader.Announced);
        }

        /// <summary>
        /// Round 158, the owner's word: Period reads the details of whatever was turned to last.
        /// With nothing chosen that is the ground; after a bracket, a category key or M the chosen
        /// place; and after the camera was panned the ground again.
        /// </summary>
        [Fact]
        public void PeriodReadsWhatWasTurnedToLast_TheChosenPlaceOrTheGround()
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);
            StandStill(hotkeys);

            foreach (System.Action key in new System.Action[] { _navigator.CycleNext, _navigator.CycleCategoryNext, _navigator.AnnounceCurrent })
            {
                Tick(hotkeys, 0.016f, Key.Period);
                Assert.StartsWith("Steppe, ", Last);

                key();
                Tick(hotkeys, 0.016f, Key.Period);
                Assert.Equal(PorosDetails, Last);
                Tick(hotkeys, 0.016f, Key.Period);
                Assert.Equal(PorosDetails, Last);

                PanTo20(hotkeys);
                StandStill(hotkeys);
                Assert.Equal(GroundAt20, Last);
            }
        }

        /// <summary>
        /// Round 158, the owner's word: Ctrl plus Period opens the encyclopedia page of what Period
        /// reads, the chosen place or the ground, which has none. The place stays chosen: back from
        /// the page, Period reads it as before.
        /// </summary>
        [Fact]
        public void CtrlPeriod_OpensThePageOfWhatPeriodReads()
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);
            StandStill(hotkeys);

            foreach (System.Action key in new System.Action[] { _navigator.CycleNext, _navigator.CycleCategoryNext, _navigator.AnnounceCurrent })
            {
                _pagesAskedFor.Clear();
                CtrlPeriod(hotkeys);
                Assert.Equal(new string?[] { null }, _pagesAskedFor);

                key();
                int said = _reader.Announced.Count;
                CtrlPeriod(hotkeys);
                Assert.Equal(new[] { null, PorosLink }, _pagesAskedFor);
                Assert.Equal(said, _reader.Announced.Count);

                Tick(hotkeys, 0.016f, Key.Period);
                Assert.Equal(PorosDetails, Last);
                PanTo20(hotkeys);
                StandStill(hotkeys);
            }
        }

        /// <summary>The only destination is gone by the time of the key: that is said, and no page is asked for.</summary>
        [Fact]
        public void CtrlPeriod_WithNoDestinationLeft_AsksForNoPage()
        {
            MapLookupHotkeys hotkeys = Create();
            _navigator.CycleNext();
            _travel.Destinations.Clear();

            CtrlPeriod(hotkeys);

            Assert.Empty(_pagesAskedFor);
            Assert.Equal("No destinations.", Last);
        }

        /// <summary>Home turns to the ground, where the party is: so Period reads the party's speed after it.</summary>
        [Fact]
        public void AfterHome_PeriodReadsTheParty()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.PartySpeed = "Party Speed. Total: 4.3";
            _lookup.Camera = new MapCameraPoint(0f, 0f, isLockedToParty: true);
            _navigator.CycleNext();
            Tick(hotkeys, 0.016f, Key.Period);
            Assert.Equal(PorosDetails, Last);

            Tick(hotkeys, 0.016f, Key.Home);
            Tick(hotkeys, 0.016f, Key.Period);

            Assert.StartsWith("Steppe, your party is here. Party Speed. Total: 4.3.", Last);
        }

        /// <summary>The zoom, the click and the camera that follows the party turn to nothing: the chosen place stays what Period reads.</summary>
        [Fact]
        public void TheZoom_TheClickAndTheFollowingCamera_LeaveTheChosenPlace()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(0f, 20f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            _navigator.CycleNext();

            Tick(hotkeys, 0.016f, Key.PageUp);
            ShiftG(hotkeys);
            for (int i = 0; i < 5; i++)
            {
                _lookup.Camera = new MapCameraPoint(i * 3f, 0f, isLockedToParty: true);
                Tick(hotkeys, 0.016f);
            }

            Tick(hotkeys, 0.016f, Key.Period);

            Assert.Equal(PorosDetails, Last);
        }

        /// <summary>A screen over the map changes nothing about it: a town's menu, the encyclopedia and a scene come and go.</summary>
        [Fact]
        public void AScreenThatCameAndWent_LeavesTheChosenPlace()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(0f, 0f, isLockedToParty: true);
            _navigator.CycleNext();

            _reach = MapKeysReach.Nothing;
            Tick(hotkeys, 0.016f);
            _reach = MapKeysReach.Everything;
            Tick(hotkeys, 0.016f, Key.Period);
            Assert.Equal(PorosDetails, Last);

            _location.IsOnCampaignMap = false;
            Tick(hotkeys, 0.016f);
            _location.IsOnCampaignMap = true;
            Tick(hotkeys, 0.016f, Key.Period);
            Assert.Equal(PorosDetails, Last);

            _navigator.Forget();
            Tick(hotkeys, 0.016f, Key.Period);
            Assert.StartsWith("Steppe, ", Last);
        }

        [Fact]
        public void PeriodReadsTheDetails_WithThePenaltyAndTheNearestSettlement()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Terrain = (_, __) => new MapTerrain("Forest", 30);
            _lookup.Camera = new MapCameraPoint(12f, 0f, isLockedToParty: false);

            Tick(hotkeys, 0.016f, Key.Period);

            Assert.Equal(
                "Forest, east, about 1 hour away. Slows travel by up to 30 percent. Nearest settlement: Poros, north, about 2 hours away.",
                Last);
        }

        [Fact]
        public void PeriodOnThePartyReadsItsSpeedBreakdown_EvenWhenTheFollowingCameraLags()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.PartySpeed = "Party Speed. Base: 4.6. Total: 4.3";
            // The camera follows the party but its point lags a few units behind.
            _lookup.Camera = new MapCameraPoint(-4f, 0f, isLockedToParty: true);

            Tick(hotkeys, 0.016f, Key.Period);

            Assert.Equal(
                "Steppe, your party is here. Party Speed. Base: 4.6. Total: 4.3. Nearest settlement: Poros, northeast, about 2 hours away.",
                Last);
        }

        /// <summary>Round 161: at a town's gate the key says of the town what the brackets say of it.</summary>
        [Fact]
        public void PeriodOnThePartyAtATownsGate_SaysThatThePartyIsThere()
        {
            MapLookupHotkeys hotkeys = Create();
            _travel.Destinations.Clear();
            _travel.Destinations.Add(new MapDestination("poros", "Poros", 1f, 1f, MapDestinationCategories.Towns, isHere: true));
            _lookup.PartySpeed = "Party Speed. Total: 4.3";
            _lookup.Camera = new MapCameraPoint(0f, 0f, isLockedToParty: true);

            Tick(hotkeys, 0.016f, Key.Period);

            Assert.Equal("Steppe, your party is here. Party Speed. Total: 4.3. Nearest settlement: Poros, your party is here.", Last);
        }

        [Fact]
        public void ShiftGTravelsToThePointLikeAMapClick_AndTheCameraFollowsThePartyAgain()
        {
            MapLookupHotkeys hotkeys = Create();
            _travel.Party = FakeMapTravelProvider.PartyAt(0f, 0f, paused: true);
            _lookup.Camera = new MapCameraPoint(0f, 20f, isLockedToParty: false);

            ShiftG(hotkeys);

            Assert.Equal((0f, 20f), Assert.Single(_travel.PointTravelRequests));
            Assert.Equal("Traveling there, about 2 hours away. Time is paused, press Space to start.", Last);
            Assert.Equal(1, _lookup.FollowCalls);
        }

        [Fact]
        public void ShiftGOnThePartyIsTheClickOnYourOwnParty_HoldPosition()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(0.5f, 0f, isLockedToParty: false);
            ShiftG(hotkeys);
            Assert.Equal("Holding position.", Last);
            Assert.Equal(1, _travel.StopCalls);

            _lookup.Camera = new MapCameraPoint(30f, 0f, isLockedToParty: true);
            ShiftG(hotkeys);
            Assert.Equal(2, _travel.StopCalls);

            Assert.Empty(_travel.PointTravelRequests);
            Assert.Equal(0, _lookup.FollowCalls);
        }

        [Fact]
        public void BareGIsTheTravelTablesKey_NotTheLookups()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(0f, 20f, isLockedToParty: false);

            Tick(hotkeys, 0.016f, Key.G);

            Assert.Empty(_travel.PointTravelRequests);
            Assert.Equal(0, _travel.StopCalls);
            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void ARefusedPointTravelLeavesTheCameraWhereItIs()
        {
            MapLookupHotkeys hotkeys = Create();
            _travel.PointVerdict = PointTravelVerdict.Unreachable;
            _lookup.Camera = new MapCameraPoint(0f, 20f, isLockedToParty: false);

            ShiftG(hotkeys);

            Assert.Equal("Cannot travel there.", Last);
            Assert.Equal(0, _lookup.FollowCalls);
        }

        [Fact]
        public void PageUpZoomsInByOneNotch_PageDownOut_AndSpeaksTheHeight()
        {
            // Distance 38: one notch is a tenth of 58 = 5.8 (the game's wheel step).
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(0f, 0f, isLockedToParty: true);

            Tick(hotkeys, 0.016f, Key.PageUp);
            Assert.Equal(32.2f, Assert.Single(_lookup.ZoomTargets), 2);
            Assert.Equal("Camera height 15 percent.", Last);

            Tick(hotkeys, 0.016f, Key.PageDown);
            Assert.Equal(37.42f, _lookup.ZoomTargets.Last(), 2);
            Assert.Equal("Camera height 17 percent.", Last);
        }

        [Fact]
        public void ZoomStopsAtTheGamesLimits()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Zoom = new MapCameraZoom(4f, 4f, 2.5f, 202.5f);

            Tick(hotkeys, 0.016f, Key.PageUp);

            Assert.Equal(2.5f, _lookup.ZoomTargets.Last(), 3);
            Assert.Equal("Closest view.", Last);
        }

        [Fact]
        public void AHeldZoomKeyKeepsGoingAndSpeaksOnceOnRelease()
        {
            MapLookupHotkeys hotkeys = Create();

            _input.Press(Key.PageDown);
            hotkeys.Tick(0.016f); // the tap: one notch, spoken
            Assert.Single(_reader.Announced);
            float afterTap = _lookup.ZoomTargets.Last();

            _input.Press();
            _input.Hold(Key.PageDown);
            hotkeys.Tick(0.2f); // still inside the hold delay
            Assert.Equal(afterTap, _lookup.ZoomTargets.Last());
            hotkeys.Tick(0.2f); // past the delay: continuous
            hotkeys.Tick(0.2f);
            Assert.True(_lookup.ZoomTargets.Last() > afterTap);
            Assert.Single(_reader.Announced); // no chatter while held

            _input.ReleaseAll();
            hotkeys.Tick(0.016f);
            Assert.Equal(2, _reader.Announced.Count);
            Assert.StartsWith("Camera height", Last);
        }

        [Fact]
        public void HomeReturnsTheCameraThroughTheGamesOwnMove()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(40f, 40f, isLockedToParty: false);

            Tick(hotkeys, 0.016f, Key.Home);

            Assert.Equal(1, _lookup.ReturnCalls);
            Assert.Equal("Camera back on your party.", Last);
        }

        [Fact]
        public void OffTheMapPointsReadAsSuch()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Terrain = (_, __) => null;
            _lookup.Camera = new MapCameraPoint(900f, 900f, isLockedToParty: false);

            Tick(hotkeys, 0.016f, Key.Period);

            Assert.Equal("Off the map.", Last);
        }

        [Fact]
        public void APointWithoutGround_IsReadLikeAnyOther()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Terrain = (_, __) => new MapTerrain(string.Empty);
            _lookup.Camera = new MapCameraPoint(12f, 0f, isLockedToParty: false);

            Tick(hotkeys, 0.016f, Key.Period);

            Assert.StartsWith("No open ground, east, ", Last);
        }

        /// <summary>Where the party cannot be read there is no direction and no way to say: the ground is said alone, by the camera at rest and by Period.</summary>
        [Fact]
        public void WithoutAParty_TheGroundIsSaidAlone()
        {
            MapLookupHotkeys hotkeys = Create();
            _travel.Party = null;
            PanTo20(hotkeys);

            LetGo(hotkeys);
            Tick(hotkeys, 0.016f, Key.Period);

            Assert.Equal(new[] { "Steppe", "Steppe" }, _reader.Announced.Select(line => line.Text));
        }

        /// <summary>
        /// A screen, a scene, or a menu or a list over the map ends a move of the camera that had not
        /// ended: neither that nor where the camera stands afterwards is read, into what is said then.
        /// </summary>
        [Theory]
        [InlineData(true, true, 20f)] // where it was
        [InlineData(true, true, 50f)] // the game has put it elsewhere meanwhile
        [InlineData(true, false, 20f)]
        [InlineData(false, true, 20f)]
        [InlineData(false, false, 20f)]
        public void AfterAScreenOverAPan_NothingIsRead(bool byAKey, bool leavesTheMap, float where)
        {
            MapLookupHotkeys hotkeys = Create();
            StandAt2(hotkeys);
            if (byAKey)
            {
                PanOn(hotkeys, 18f);
            }
            else
            {
                MoveOn(hotkeys, 18f);
            }

            Cover(hotkeys, leavesTheMap);
            _lookup.Camera = new MapCameraPoint(where, 0f, isLockedToParty: false);
            StandStill(hotkeys);

            Assert.Empty(_reader.Announced);
        }

        /// <summary>Something is over the map for a frame: a screen or a scene in its place, or a menu or a list over it.</summary>
        private void Cover(MapLookupHotkeys hotkeys, bool leavesTheMap)
        {
            _location.IsOnCampaignMap = !leavesTheMap;
            _reach = leavesTheMap ? MapKeysReach.Everything : MapKeysReach.Nothing;
            Tick(hotkeys, 0.016f);
            _location.IsOnCampaignMap = true;
            _reach = MapKeysReach.Everything;
        }

        [Fact]
        public void NothingHappensOffTheMapOrUnderAScreen()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(12f, 0f, isLockedToParty: false);

            _location.IsOnCampaignMap = false;
            Tick(hotkeys, 0.016f, Key.Period);
            Tick(hotkeys, 0.016f, Key.Home);
            ShiftG(hotkeys);
            Tick(hotkeys, 0.016f, Key.PageUp);

            _location.IsOnCampaignMap = true;
            _reach = MapKeysReach.Nothing;
            Tick(hotkeys, 0.016f, Key.Period);
            Tick(hotkeys, 0.016f, Key.Home);
            ShiftG(hotkeys);
            Tick(hotkeys, 0.016f, Key.PageDown);

            Assert.Empty(_reader.Announced);
            Assert.Equal(0, _lookup.ReturnCalls);
            Assert.Empty(_travel.PointTravelRequests);
            Assert.Equal(0, _travel.StopCalls);
            Assert.Empty(_lookup.ZoomTargets);
        }

        /// <summary>
        /// Round 152, captivity: under a wait with nothing to choose the camera follows the captor,
        /// and no key of the game's pans it at a menu (MapCameraView, read from the game's code,
        /// v1.5.7). Period and the zoom answer as on the map. Home and Shift plus G, which would
        /// move the camera or the party, say the game's own reason. A camera that moves with the
        /// captor reads no line of its own. The same where the player turned to the map from a menu
        /// that waits (round 158).
        /// </summary>
        [Theory]
        [InlineData(MapKeysReach.TimeAndLook)]
        [InlineData(MapKeysReach.TurnedTo)]
        public void UnderAWait_PeriodAndTheZoomAnswer_AndWhatWouldMoveSaysTheGamesReason(MapKeysReach reach)
        {
            const string Reason = "You cannot perform this action while you are imprisoned.";
            MapLookupHotkeys hotkeys = Create();
            _reach = reach;
            _travel.MapActionRefusalText = Reason;
            _lookup.Camera = new MapCameraPoint(6f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            _lookup.Camera = new MapCameraPoint(0f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            StandStill(hotkeys);
            Assert.Empty(_reader.Announced);

            Tick(hotkeys, 0.016f, Key.Period);
            Assert.StartsWith("Steppe, your party is here.", Last);
            _navigator.CycleNext();
            Tick(hotkeys, 0.016f, Key.Period);
            Assert.Equal(PorosDetails, Last);
            CtrlPeriod(hotkeys);
            Assert.Equal(new[] { PorosLink }, _pagesAskedFor);
            Tick(hotkeys, 0.016f, Key.PageUp);
            Assert.NotEmpty(_lookup.ZoomTargets);
            Tick(hotkeys, 0.016f, Key.Home);
            Assert.Equal(Reason, Last);
            ShiftG(hotkeys);
            Assert.Equal(Reason, Last);
            Assert.Equal(0, _lookup.ReturnCalls);
            Assert.Empty(_travel.PointTravelRequests);
            Assert.Equal(0, _travel.StopCalls);
        }

        /// <summary>
        /// Keys go down with the given ones held and come up in the next frame, on a map of
        /// their own. The camera rests away from the party.
        /// </summary>
        private static string Pressed(Key[] held, params Key[] keys)
        {
            var map = new MapLookupHotkeysTests();
            MapLookupHotkeys hotkeys = map.Create();
            map._lookup.Camera = new MapCameraPoint(0f, 20f, isLockedToParty: false);
            map.Tick(hotkeys, 0.016f);
            map._input.Hold(held);
            map.Tick(hotkeys, 0.016f, keys);
            map.Tick(hotkeys, 0.016f);
            return string.Join(" | ", map._reader.Announced.Select(line => line.Text)
                .Concat(map._travel.PointTravelRequests.Select(point => $"goes to {point.X:F0}, {point.Y:F0}"))
                .Concat(map._pagesAskedFor.Select(link => link ?? "the page of the ground")));
        }

        [Fact]
        public void EveryKey_AloneWithShiftWithCtrlAndWithBoth()
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    "W: Steppe, north, about 2 hours away.",
                    "A: Steppe, north, about 2 hours away.",
                    "S: Steppe, north, about 2 hours away.",
                    "D: Steppe, north, about 2 hours away.",
                    "G: nothing; Shift: Traveling there, about 2 hours away. | goes to 0, 20; Ctrl+Shift: Traveling there, about 2 hours away. | goes to 0, 20",
                    "Period: Steppe, north, about 2 hours away. Nearest settlement: Poros, east, about 1 hour away.; "
                        + "Ctrl: the page of the ground; Ctrl+Shift: the page of the ground",
                    "Home: Camera back on your party.",
                    "PageUp: Camera height 15 percent.",
                    "PageDown: Camera height 21 percent.",
                },
                (key, held) => Pressed(held, key));
            KeySweep.AssertTheFirstOfTwoActs(
                new[] { Key.Home, Key.Period, Key.G },
                (keys, held) => Pressed(held, keys));
        }
    }
}
