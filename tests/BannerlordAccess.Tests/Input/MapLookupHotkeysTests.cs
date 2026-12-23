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
    /// from the party speaks one short line as the pan ends; a following camera stays
    /// quiet; Period reads the details of what the player turned to last, the chosen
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
        private MapKeysReach _reach = MapKeysReach.Everything;

        public MapLookupHotkeysTests()
        {
            _navigator = new MapTravelNavigator(_reader, _travel, _log);
        }

        private MapLookupHotkeys Create()
        {
            _travel.Destinations.Add(new MapDestination("poros", "Poros", 12f, 20f, MapDestinationCategories.Towns));
            _travel.Tooltips["poros"] = PorosTooltip;
            _travel.Links["poros"] = PorosLink;
            return KeyTables.MapLookup(_reader, _lookup, _navigator, () => _reach, _input, _location, _log, openPage: _pagesAskedFor.Add);
        }

        private const string PorosTooltip = "Poros. Owner. Clan: Leonipardes";
        private const string PorosDetails = PorosTooltip + ".";
        private const string PorosLink = "Settlement-poros";
        private const string PorosRow = "Poros, northeast, about 2 hours away, 1 of 1.";
        private const string GroundAt20 = "Steppe, east, about 2 hours away.";

        /// <summary>The camera stands 2 units beside the party and is then panned to a point 20 units east of it.</summary>
        private void PanTo20(MapLookupHotkeys hotkeys)
        {
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            _lookup.Camera = new MapCameraPoint(20f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
        }

        /// <summary>The camera moves on along the same line, a frame of a fiftieth of a second for each step.</summary>
        private void MoveOn(MapLookupHotkeys hotkeys, params float[] steps)
        {
            foreach (float step in steps)
            {
                _lookup.Camera = new MapCameraPoint(_lookup.Camera!.Value.X + step, 0f, isLockedToParty: false);
                Tick(hotkeys, 0.02f);
            }
        }

        /// <summary>The pan has ended: the camera stands still for as many frames as the mod wants to see of that.</summary>
        private void StandStill(MapLookupHotkeys hotkeys)
        {
            Tick(hotkeys, 0.016f);
            Tick(hotkeys, 0.016f);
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
        /// Round 162, the owner's word: nothing while the camera is panned, and the line at once as
        /// the key is let go. A pan by keys stops with its key.
        /// </summary>
        [Fact]
        public void APannedCameraSpeaksOneShortLine_AsSoonAsItStandsStill()
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);
            Assert.Empty(_reader.Announced);

            StandStill(hotkeys);

            var announcement = Assert.Single(_reader.Announced);
            Assert.Equal((GroundAt20, AnnouncementPriority.Interrupt), announcement);

            Tick(hotkeys, 1f); // still there: no repeat
            Tick(hotkeys, 1f);
            Assert.Single(_reader.Announced);
        }

        /// <summary>
        /// At the closest view a key pans 8.2 map units a second (MapCameraView.GetMapCameraInput, read
        /// from the game's code, v1.5.7). In the short frames of a fast computer that is a thirtieth of
        /// a unit or less, and it is a pan all the same.
        /// </summary>
        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(240)]
        [InlineData(1000)]
        public void TheSlowestPan_IsAPan_HoweverShortTheFrames(int framesASecond)
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            Tick(hotkeys, 1f / framesASecond);
            for (int frame = 0; frame < framesASecond; frame++)
            {
                _lookup.Camera = new MapCameraPoint(_lookup.Camera!.Value.X + 8.2f / framesASecond, 0f, isLockedToParty: false);
                Tick(hotkeys, 1f / framesASecond);
            }

            Assert.Empty(_reader.Announced);

            StandStill(hotkeys);

            Assert.Equal("Steppe, east, about 1 hour away.", Assert.Single(_reader.Announced).Text);
        }

        /// <summary>
        /// The game moves the camera in a call of its own, so what the mod sees of a frame can be the
        /// frame before. Where the game stutters, a short frame's way then stands against a long
        /// frame's time and looks like nothing: that is no end of the pan.
        /// </summary>
        [Fact]
        public void AStutterInAPan_IsNotItsEnd()
        {
            MapLookupHotkeys hotkeys = Create();
            float[] frames = Enumerable.Repeat(0.005f, 20).Concat(new[] { 0.8f }).Concat(Enumerable.Repeat(0.005f, 20)).ToArray();
            float before = 0.005f;
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            Tick(hotkeys, before);
            foreach (float frame in frames)
            {
                _lookup.Camera = new MapCameraPoint(_lookup.Camera!.Value.X + 8.2f * before, 0f, isLockedToParty: false);
                Tick(hotkeys, frame);
                before = frame;
            }

            Assert.Empty(_reader.Announced);

            StandStill(hotkeys);
            Assert.Single(_reader.Announced);
        }

        /// <summary>Nor are two of them, with a move between: the pan ends with two still frames in a row.</summary>
        [Fact]
        public void TwoStuttersInAPan_AreNotItsEnd()
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);

            MoveOn(hotkeys, 0f, 1f, 0f, 1f, 0f, 1f);

            Assert.Empty(_reader.Announced);
        }

        /// <summary>A camera that eases to its rest, as after a zoom, is read once, where next to nothing is left of its way.</summary>
        [Fact]
        public void ACameraThatEasesToItsRest_IsReadOnce_NearItsEnd()
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);
            float[] easing = Enumerable.Range(0, 60).Select(step => (float)System.Math.Pow(0.84, step)).ToArray();
            float end = 20f + easing.Sum();
            float? readAt = null;

            foreach (float step in easing)
            {
                MoveOn(hotkeys, step);
                readAt ??= _reader.Announced.Count > 0 ? _lookup.Camera!.Value.X : (float?)null;
            }

            Assert.Single(_reader.Announced);
            Assert.InRange(end - readAt!.Value, 0f, 0.15f);
        }

        /// <summary>
        /// Found in round 146: the short line of the resting camera came 0.26 seconds after Period's
        /// answer began, and cut it off. Once Period has told the point, the short line is not said:
        /// neither while the camera still moves, nor where it has stood still for one frame.
        /// </summary>
        [Theory]
        [InlineData(1f, "Steppe, east, about 2 hours away.")]
        [InlineData(0f, GroundAt20)]
        public void OnceAKeyHasAnswered_TheShortLineOfTheSamePanIsNotSaidIntoIt(float stillMoves, string ground)
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);
            Tick(hotkeys, 0.016f);
            Assert.Empty(_reader.Announced);

            _lookup.Camera = new MapCameraPoint(20f + stillMoves, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f, Key.Period);
            StandStill(hotkeys);
            Tick(hotkeys, 2f);

            Assert.StartsWith(ground + " Nearest settlement", Assert.Single(_reader.Announced).Text);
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
                StandStill(hotkeys);
                Tick(hotkeys, 2f);
                Assert.Equal(said, Assert.Single(_reader.Announced).Text);

                Tick(hotkeys, 0.016f, Key.Period);
                Assert.Equal(PorosDetails, Last);
            }
        }

        /// <summary>
        /// A camera that is zoomed while it is free eases to its new height, and its point moves
        /// towards the mouse pointer meanwhile, an eighth of a second's worth of its speed in all
        /// (MapCameraView.GetMapCameraInput, read from the game's code, v1.5.7). What is left of
        /// that way when a key answers is no new pan, however long it takes.
        /// </summary>
        [Fact]
        public void ACameraThatEasesOnAfterTheAnswer_IsNoNewPan()
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);
            float[] easing = Enumerable.Range(0, 30).Select(step => (float)System.Math.Pow(0.84, step)).ToArray();
            MoveOn(hotkeys, 1f);

            Tick(hotkeys, 0.02f, Key.Period);
            MoveOn(hotkeys, easing);
            StandStill(hotkeys);

            Assert.Contains("Nearest settlement", Assert.Single(_reader.Announced).Text);
        }

        /// <summary>A pan that goes on after the answer is a pan: the point where it ends is read, and is what Period reads then.</summary>
        [Fact]
        public void ACameraThatIsPannedOnAfterTheAnswer_IsReadWhereItComesToRest()
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);
            MoveOn(hotkeys, 1f);

            _navigator.CycleNext();
            MoveOn(hotkeys, Enumerable.Repeat(1f, 20).ToArray());
            StandStill(hotkeys);
            Assert.Equal(new[] { PorosRow, "Steppe, east, about 4 hours away." }, _reader.Announced.Select(line => line.Text));

            Tick(hotkeys, 0.016f, Key.Period);
            Assert.StartsWith("Steppe, east, about 4 hours away. Nearest settlement", Last);
        }

        /// <summary>Once the camera has stood still, the next move is a pan again, however short it is.</summary>
        [Fact]
        public void AfterTheCameraStoodStill_AShortMoveIsAPan()
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);
            Tick(hotkeys, 0.016f, Key.Period);
            StandStill(hotkeys);

            MoveOn(hotkeys, 0.5f);
            StandStill(hotkeys);

            Assert.Equal(2, _reader.Announced.Count);
            Assert.Equal(GroundAt20, Last);
        }

        /// <summary>Home in the middle of a pan: the camera is with the party from then on, and nothing of the pan's speed is held against the next one.</summary>
        [Fact]
        public void APanAfterHomeInTheMiddleOfOne_IsRead()
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);
            Tick(hotkeys, 0.016f, Key.Home);
            _lookup.Camera = new MapCameraPoint(0f, 0f, isLockedToParty: true);
            StandStill(hotkeys);
            Assert.Equal("Camera back on your party.", Assert.Single(_reader.Announced).Text);

            PanTo20(hotkeys);
            StandStill(hotkeys);

            Assert.Equal(GroundAt20, Last);
        }

        // ---- the game turns its camera to a place, as its click on a notice does (round 162) ----

        /// <summary>The middle of Poros: the click turns the camera there, while the brackets measure to the gate beside it.</summary>
        private const float MiddleX = 13f, MiddleY = 21f;

        private const string GroundOfPoros = "Steppe, northeast, about 2 hours away.";
        private const string PorosAndItsGround = "Poros. " + GroundOfPoros;

        /// <summary>The game has just been told to turn the camera to Poros. It stands where it stood, and sets off with the map's next frame.</summary>
        private void TheClickOnANotice(MapLookupHotkeys hotkeys, string placeId = "poros", float y = 0f)
        {
            _lookup.Camera = new MapCameraPoint(2f, y, isLockedToParty: false, MapCameraFlight.OnItsWay);
            hotkeys.TheGameTurnsTheCameraTo(placeId);
        }

        /// <summary>The game sends its camera on a way that no notice of a place began, such as to an army of the kingdom screen: nobody tells the mod.</summary>
        private void TheGameSendsItsCameraFromElsewhere() =>
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false, MapCameraFlight.OnItsWay);

        /// <summary>
        /// Frames of its way: ten times the way that is left in a second, but in one frame never more
        /// than 3.35 units from the distance it flies at. So a long way goes at one speed, and only its
        /// end is slower (MapCameraView.OnBeforeTick, read from the game's code, v1.5.7).
        /// </summary>
        private void Fly(MapLookupHotkeys hotkeys, int frames)
        {
            const float MostInAFrame = 3.35f;
            for (int frame = 0; frame < frames; frame++)
            {
                MapCameraPoint at = _lookup.Camera!.Value;
                var left = (float)System.Math.Sqrt((MiddleX - at.X) * (MiddleX - at.X) + (MiddleY - at.Y) * (MiddleY - at.Y));
                float part = left * 0.2f > MostInAFrame ? MostInAFrame / left : 0.2f;
                float x = at.X + (MiddleX - at.X) * part;
                float y = at.Y + (MiddleY - at.Y) * part;
                bool isThere = MiddleX - x < 0.3f && MiddleY - y < 0.3f;
                _lookup.Camera = new MapCameraPoint(x, y, isLockedToParty: false, isThere ? MapCameraFlight.There : MapCameraFlight.OnItsWay);
                Tick(hotkeys, 0.02f);
            }
        }

        /// <summary>By the owner's word the place's name comes before the ground, and the place is what the brackets have chosen: Period, Ctrl plus Period and G act on it.</summary>
        [Fact]
        public void WhereTheGameTurnsTheCameraToAPlace_ItsNameComesFirst_AndItIsChosen()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            StandStill(hotkeys);

            TheClickOnANotice(hotkeys);
            Fly(hotkeys, 15);
            Assert.Empty(_reader.Announced);
            Fly(hotkeys, 45);

            Assert.Equal((PorosAndItsGround, AnnouncementPriority.Interrupt), Assert.Single(_reader.Announced));
            Tick(hotkeys, 0.016f, Key.Period);
            Assert.Equal(PorosDetails, Last);
            CtrlPeriod(hotkeys);
            Assert.Equal(PorosLink, Assert.Single(_pagesAskedFor));
            _navigator.TravelToSelected();
            Assert.Equal("poros", Assert.Single(_travel.TravelRequests));
        }

        /// <summary>The camera stands still where it was before it sets off: that is no end of its way.</summary>
        [Fact]
        public void BeforeTheCameraSetsOff_NothingIsSaid()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            StandStill(hotkeys);

            TheClickOnANotice(hotkeys);
            StandStill(hotkeys);
            StandStill(hotkeys);
            Assert.Empty(_reader.Announced);

            Fly(hotkeys, 60);
            Assert.Equal(PorosAndItsGround, Assert.Single(_reader.Announced).Text);
        }

        /// <summary>A second click, or the first one where the camera is at the place: it goes nowhere, and the player hears what they turned to.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void WhereTheCameraIsThereAlready_TheLineComesAllTheSame(bool wasSeenBefore)
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(MiddleX, MiddleY, isLockedToParty: false, MapCameraFlight.There);
            if (wasSeenBefore)
            {
                StandStill(hotkeys);
            }

            Assert.Empty(_reader.Announced);

            hotkeys.TheGameTurnsTheCameraTo("poros");
            StandStill(hotkeys);
            StandStill(hotkeys);

            Assert.Equal(PorosAndItsGround, Assert.Single(_reader.Announced).Text);
        }

        /// <summary>A key that answers on the way takes the line's place, and what the key turned to stays.</summary>
        [Fact]
        public void AKeyOnTheWay_TakesTheLinesPlace_AndWhatItTurnedToStays()
        {
            foreach (bool byABracket in new[] { false, true })
            {
                _reader.Announced.Clear();
                _travel.Destinations.Clear();
                MapLookupHotkeys hotkeys = Create();
                _travel.Destinations.Add(new MapDestination("sagora", "Sagora", 0f, 50f, MapDestinationCategories.Towns));
                _travel.Tooltips["sagora"] = "Sagora. Owner";
                _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
                StandStill(hotkeys);
                TheClickOnANotice(hotkeys);
                Fly(hotkeys, 2);

                if (byABracket)
                {
                    _navigator.CycleNext();
                }
                else
                {
                    Tick(hotkeys, 0.02f, Key.Period);
                }

                Fly(hotkeys, 60);
                string answer = byABracket ? "Sagora, north, about 5 hours away, 2 of 2." : PorosDetails;
                Assert.Equal(answer, Assert.Single(_reader.Announced).Text);
                Tick(hotkeys, 0.016f, Key.Period);
                Assert.Equal(byABracket ? "Sagora. Owner." : PorosDetails, Last);
            }
        }

        /// <summary>The rest of the way is the game's and no pan, however far it is: farther here than any camera eases on after a key.</summary>
        [Fact]
        public void AKeyAtTheStartOfALongWay_TakesTheLinesPlaceToo()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(2f, -300f, isLockedToParty: false);
            StandStill(hotkeys);
            TheClickOnANotice(hotkeys, y: -300f);
            Fly(hotkeys, 2);
            Tick(hotkeys, 0.02f, Key.Period);

            Fly(hotkeys, 200);

            Assert.Equal(MapCameraFlight.There, _lookup.Camera!.Value.Flight);
            Assert.Equal(PorosDetails, Assert.Single(_reader.Announced).Text);
        }

        /// <summary>The game flies far faster than any pan. Nothing of that speed is held against a pan of the player's after the answer: it is read, however short it is.</summary>
        [Fact]
        public void AShortPanAfterTheAnswerOnTheWay_IsRead()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            StandStill(hotkeys);
            TheClickOnANotice(hotkeys);
            Fly(hotkeys, 2);
            Tick(hotkeys, 0.02f, Key.Period);

            MapCameraPoint at = _lookup.Camera!.Value;
            _lookup.Camera = new MapCameraPoint(at.X + 0.5f, at.Y, isLockedToParty: false);
            Tick(hotkeys, 0.02f);
            StandStill(hotkeys);

            Assert.Equal(2, _reader.Announced.Count);
            Assert.StartsWith("Steppe, ", Last);
        }

        /// <summary>The answer was for that way alone: where the game sends its camera again, the end of the new way is read.</summary>
        [Fact]
        public void AfterAnAnswerOnTheWay_TheNextWayIsReadAgain()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            StandStill(hotkeys);
            TheClickOnANotice(hotkeys);
            Fly(hotkeys, 2);
            Tick(hotkeys, 0.02f, Key.Period);
            Fly(hotkeys, 60);
            Assert.Single(_reader.Announced);

            TheGameSendsItsCameraFromElsewhere();
            Fly(hotkeys, 60);

            Assert.Equal(new[] { PorosDetails, GroundOfPoros }, _reader.Announced.Select(line => line.Text));
        }

        /// <summary>Home turns to the ground, and the notice's place is left with that: a later way of the camera's has no name.</summary>
        [Fact]
        public void AfterHome_ALaterWayOfTheCamera_NamesNoPlace()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            StandStill(hotkeys);
            TheClickOnANotice(hotkeys);
            Fly(hotkeys, 60);
            Assert.Equal(PorosAndItsGround, Last);
            Tick(hotkeys, 0.016f, Key.Home);
            _lookup.Camera = new MapCameraPoint(0f, 0f, isLockedToParty: true);
            StandStill(hotkeys);

            TheGameSendsItsCameraFromElsewhere();
            Fly(hotkeys, 60);

            Assert.Equal(GroundOfPoros, Last);
        }

        /// <summary>The player's own pan ends the game's: the ground where they let go is read as after any pan, and Period reads it.</summary>
        [Fact]
        public void APanOnTheWay_IsAPan()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            StandStill(hotkeys);
            TheClickOnANotice(hotkeys);
            Fly(hotkeys, 2);

            _lookup.Camera = new MapCameraPoint(20f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.02f);
            StandStill(hotkeys);

            Assert.Equal(GroundAt20, Assert.Single(_reader.Announced).Text);
            Tick(hotkeys, 0.016f, Key.Period);
            Assert.StartsWith(GroundAt20 + " Nearest settlement", Last);
        }

        /// <summary>And a pan after the camera was there leaves the place, as it leaves one that a bracket chose.</summary>
        [Fact]
        public void APanAwayFromThePlace_TurnsToTheGround()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            StandStill(hotkeys);
            TheClickOnANotice(hotkeys);
            Fly(hotkeys, 60);

            _lookup.Camera = new MapCameraPoint(20f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.02f);
            StandStill(hotkeys);

            Assert.Equal(new[] { PorosAndItsGround, GroundAt20 }, _reader.Announced.Select(line => line.Text));
            Tick(hotkeys, 0.016f, Key.Period);
            Assert.StartsWith(GroundAt20 + " Nearest settlement", Last);
        }

        /// <summary>
        /// The game sends its camera from other places too, such as the kingdom screen's armies, and a
        /// place may stand in no list of the brackets. Nothing names it then: the ground is read, and
        /// is what Period reads, as after a pan.
        /// </summary>
        [Theory]
        [InlineData(null)]
        [InlineData("a place of no list")]
        public void AWayToAPlaceThatHasNoRow_EndsAtTheGround(string? placeId)
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            StandStill(hotkeys);
            _navigator.CycleNext();
            if (placeId == null)
            {
                _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false, MapCameraFlight.OnItsWay);
            }
            else
            {
                TheClickOnANotice(hotkeys, placeId);
            }

            Fly(hotkeys, 60);

            Assert.Equal(new[] { PorosRow, GroundOfPoros }, _reader.Announced.Select(line => line.Text));
            Tick(hotkeys, 0.016f, Key.Period);
            Assert.StartsWith(GroundOfPoros + " Nearest settlement", Last);
        }

        /// <summary>The same where the camera is there already: the place that a bracket chose before is left, and the ground is read.</summary>
        [Fact]
        public void AClickThatTurnsToNoRow_WithTheCameraThereAlready_EndsAtTheGround()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(MiddleX, MiddleY, isLockedToParty: false, MapCameraFlight.There);
            StandStill(hotkeys);
            _navigator.CycleNext();

            hotkeys.TheGameTurnsTheCameraTo("a place of no list");
            StandStill(hotkeys);

            Assert.Equal(new[] { PorosRow, GroundOfPoros }, _reader.Announced.Select(line => line.Text));
            Tick(hotkeys, 0.016f, Key.Period);
            Assert.StartsWith(GroundOfPoros + " Nearest settlement", Last);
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
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            _lookup.Camera = new MapCameraPoint(20f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);

            StandStill(hotkeys);
            Tick(hotkeys, 0.016f, Key.Period);

            Assert.Equal(new[] { "Steppe", "Steppe" }, _reader.Announced.Select(line => line.Text));
        }

        /// <summary>A screen or a scene ends a pan that had not ended: neither that pan nor where the camera stands after it is read.</summary>
        [Theory]
        [InlineData(20f)] // where it was
        [InlineData(50f)] // the game has put it elsewhere meanwhile
        public void AfterAScreenOverAPan_NothingIsRead(float where)
        {
            MapLookupHotkeys hotkeys = Create();
            PanTo20(hotkeys);

            _location.IsOnCampaignMap = false;
            Tick(hotkeys, 0.016f);
            _location.IsOnCampaignMap = true;
            _lookup.Camera = new MapCameraPoint(where, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            StandStill(hotkeys);

            Assert.Empty(_reader.Announced);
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
