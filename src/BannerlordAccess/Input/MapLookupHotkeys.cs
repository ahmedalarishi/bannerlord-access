using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// Map lookup (rounds 84 and 85, the user's design): the sighted player pans the
    /// campaign map camera with the game's own keys and looks; the blind player pans with
    /// the same keys and hears. As soon as the pan's key is let go (round 162), the point
    /// under the camera is read in one short line: terrain, compass from the party, travel
    /// time. A camera following the party stays quiet (it moves constantly while traveling).
    ///
    /// Its keys read the details of what the player turned to last (round 158): the chosen
    /// place or party, or the point under the camera, its travel penalty, the nearest
    /// settlement, and on the party its speed breakdown; open the encyclopedia page of the
    /// same place or party; make the map click where the
    /// camera looks, which on open terrain travels there, and on the party is the click on
    /// your own party, which the game treats as hold position; zoom, a tap for one wheel
    /// notch, held to keep going; and run the game's own fast move back onto the party.
    /// The game's own keys that rotate the camera and speed the pan stay untouched.
    /// </summary>
    internal sealed class MapLookupHotkeys
    {
        /// <summary>Holding a zoom key past this repeats it continuously.</summary>
        public const float ZoomHoldDelaySeconds = 0.35f;

        /// <summary>
        /// The game's own wheel notch: a tenth of the camera distance plus twenty
        /// (MapCameraView.OnBeforeTick, decompile-verified v1.4.8).
        /// </summary>
        public const float ZoomNotchFraction = 0.1f;

        public const float ZoomNotchOffset = 20f;

        /// <summary>Notches per second while a zoom key is held — the game's own held-trigger rate.</summary>
        public const float ZoomNotchesPerSecond = 10f;

        private readonly IScreenReaderService _screenReader;
        private readonly IMapLookupProvider _lookup;
        private readonly MapTravelNavigator _travel;
        private readonly Func<MapKeysReach> _reach;
        private readonly KeyReader _keys;
        private readonly IGameLocation _location;
        private readonly LogService _log;
        private readonly Action<string?> _openPage;
        private readonly FirstPressed _atThePoint;
        private readonly HoldRepeatTracker _zoomIn = new HoldRepeatTracker(ZoomHoldDelaySeconds);
        private readonly HoldRepeatTracker _zoomOut = new HoldRepeatTracker(ZoomHoldDelaySeconds);
        private readonly CameraPan _pan = new CameraPan();

        /// <summary>How many answers of the keys that choose and travel the pan has heard of (<see cref="MapTravelNavigator.Answers"/>).</summary>
        private int _answersSeen;

        /// <summary>How many keys had been answered at the end of the last frame, its own among them (<see cref="IScreenReaderService.Answers"/>).</summary>
        private int _keysAnswered;

        private bool _zoomHeldMoved;

        /// <param name="openPage">Opens an encyclopedia page by the game's link to it. Without a link it says that there is no entry.</param>
        internal MapLookupHotkeys(
            IScreenReaderService screenReader,
            IMapLookupProvider lookup,
            MapTravelNavigator travel,
            Func<MapKeysReach> reach,
            KeyReader keys,
            IGameLocation location,
            LogService log,
            Action<string?> openPage)
        {
            _screenReader = screenReader ?? throw new ArgumentNullException(nameof(screenReader));
            _lookup = lookup ?? throw new ArgumentNullException(nameof(lookup));
            _travel = travel ?? throw new ArgumentNullException(nameof(travel));
            _reach = reach ?? throw new ArgumentNullException(nameof(reach));
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _location = location ?? throw new ArgumentNullException(nameof(location));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _openPage = openPage ?? throw new ArgumentNullException(nameof(openPage));
            _atThePoint = new FirstPressed(keys)
            {
                { MapActions.BackToParty, () => WhereTheMapMoves(ReturnToParty) },
                { MapActions.Spot, ReadDetails },
                { MapActions.EncyclopediaPage, OpenThePage },
                { MapActions.ClickUnderTheCamera, () => WhereTheMapMoves(ClickWhereTheCameraLooks) },
            };
        }

        /// <summary>
        /// The game's click on a notice has just sent its camera to a place (round 162, the owner's
        /// word). The place is what the brackets have chosen from now on, so Period tells more of it
        /// and G travels there, and the line about where the camera goes begins with its name. That
        /// line comes at once: the way there takes as long as the computer needs for it, and at its end
        /// the line would cut into what is said by then. It comes at each click, also where the camera
        /// is there already. Where nothing tells where the camera goes, the ground is read as it comes
        /// to rest.
        /// </summary>
        /// <param name="placeId">The place, by the id of its row in the brackets. Null where the click goes to none, as to the leader of a new army.</param>
        public void TheGameTurnsTheCameraTo(string? placeId)
        {
            MapChoice? place = placeId == null ? null : _travel.TurnTo(placeId);
            if (place == null)
            {
                _travel.LookAtTheGround();
            }

            if (_lookup.ReadCameraPoint() is { IsSent: true } goal)
            {
                _pan.IsTold(goal);
                ReadGlance(AnnouncementPriority.High, place?.Destination.Name);
            }
        }

        public void Tick(float dt)
        {
            Act(dt);

            // Its own answers are in: what the count has more in the next frame is another table's.
            _keysAnswered = _screenReader.Answers;
        }

        private void Act(float dt)
        {
            MapKeysReach reach = _location.IsOnCampaignMap ? _reach() : MapKeysReach.Nothing;
            if (reach == MapKeysReach.Nothing)
            {
                // Also under a menu or a list over the map: a line that was still due would come as
                // that closes, into what is said then.
                if (_location.IsOnCampaignMap)
                {
                    _pan.Forget();
                }
                else
                {
                    _pan.TheMapIsGone();
                }

                ResetZoomHold();
                return;
            }

            try
            {
                HandleZoom(dt);

                bool answered = _atThePoint.Act();
                if (reach != MapKeysReach.Everything)
                {
                    // Under a wait (round 152, captivity) the camera follows the captor, and
                    // no key of the game's pans it at a menu: no glance to read.
                    _pan.Forget();
                }
                else if (answered)
                {
                    _pan.Answered();
                }
                else
                {
                    WatchTheCamera(dt);
                }
            }
            catch (Exception exception)
            {
                _log.Error("Map lookup failed.", exception);
            }
        }

        private void WatchTheCamera(float dt)
        {
            MapCameraPoint? camera = _lookup.ReadCameraPoint();
            if (camera == null)
            {
                return;
            }

            if (_answersSeen != _travel.Answers)
            {
                _answersSeen = _travel.Answers;
                _pan.Answered();
            }

            bool anotherKeyAnswered = _keysAnswered != _screenReader.Answers;
            switch (_pan.Watch(camera.Value, _keys.IsHeld(MapActions.MoveTheCamera), anotherKeyAnswered, dt))
            {
                case CameraPan.Step.Moves:
                    _travel.LookAtTheGround();
                    break;
                case CameraPan.Step.LetGo:
                    ReadGlance(AnnouncementPriority.Interrupt);
                    break;
                case CameraPan.Step.LetGoBehindAnAnswer:
                case CameraPan.Step.Rests:
                    ReadGlance(AnnouncementPriority.High);
                    break;
                case CameraPan.Step.Sent:
                    _travel.LookAtTheGround();
                    ReadGlance(AnnouncementPriority.High);
                    break;
            }
        }

        /// <summary>
        /// A key that would move the camera or the party acts where the map is the player's.
        /// Under a wait it says the game's own reason (round 152: a prisoner's).
        /// </summary>
        private void WhereTheMapMoves(Action act)
        {
            if (_reach() == MapKeysReach.Everything)
            {
                act();
            }
            else
            {
                _travel.SayMapActionRefusal();
            }
        }

        /// <summary>The one line about the point under the camera: terrain, compass from the party, travel time.</summary>
        /// <param name="priority">An answer to the pan's key cuts off what is being said, unless that has hardly begun. What the camera did by itself waits.</param>
        /// <param name="place">The place that the game turned the camera to, said first; null for none.</param>
        private void ReadGlance(AnnouncementPriority priority, string? place = null)
        {
            if (!TryReadPoint(out float x, out float y, out MapPartyState? party, out MapTerrain? terrain))
            {
                return;
            }

            string text = party == null
                ? MapLookupComposer.Ground(terrain?.Name)
                : MapLookupComposer.ComposeGlance(
                    terrain?.Name, x, y, party.Value.X, party.Value.Y, party.Value.SpeedPerHour);
            _screenReader.Announce(place == null ? text : MapLookupComposer.AtThePlace(place, text), priority);
        }

        /// <summary>The details of what the player turned to last: the chosen place or party, or the ground under the camera (round 158).</summary>
        private void ReadDetails()
        {
            if (_travel.IsChoiceInFocus)
            {
                _travel.AnnounceDetails();
            }
            else
            {
                ReadTheGround();
            }
        }

        /// <summary>The encyclopedia page of what Period reads. The ground has none.</summary>
        private void OpenThePage()
        {
            if (!_travel.IsChoiceInFocus)
            {
                _openPage(null);
            }
            else if (_travel.TryFindPage(out string? link))
            {
                _openPage(link);
            }
        }

        /// <summary>The point's details: the travel penalty, the nearest settlement, the party's speed on the party.</summary>
        private void ReadTheGround()
        {
            if (!TryReadPoint(out float x, out float y, out MapPartyState? party, out MapTerrain? terrain))
            {
                return;
            }

            if (party == null)
            {
                _screenReader.Announce(MapLookupComposer.Ground(terrain?.Name), AnnouncementPriority.Interrupt);
                return;
            }

            MapDestination? nearest = MapLookupComposer.Nearest(_travel.ReadDestinations(), x, y);
            // The speed breakdown is the map bar's hover tooltip; it is read only when
            // the point IS the party (reading it also fires the game's "player inspected
            // party speed" event, as the hover does).
            string? partySpeed = MapLookupComposer.IsHere(x, y, party.Value.X, party.Value.Y)
                ? _lookup.DescribePartySpeed()
                : null;
            _screenReader.Announce(
                MapLookupComposer.ComposeDetails(
                    terrain, x, y, party.Value.X, party.Value.Y, party.Value.SpeedPerHour, nearest, partySpeed),
                AnnouncementPriority.Interrupt);
        }

        /// <summary>
        /// The map click where the camera looks. On the party it is the click
        /// on your own party, which the game answers with hold position
        /// (MapScreen.HandleLeftMouseButtonClick, decompile-verified v1.4.8); on open
        /// terrain it travels there.
        /// </summary>
        private void ClickWhereTheCameraLooks()
        {
            MapCameraPoint? camera = _lookup.ReadCameraPoint();
            if (camera == null)
            {
                return;
            }

            MapPartyState? party = _travel.ReadParty();
            if (camera.Value.IsLockedToParty
                || (party != null && MapLookupComposer.IsHere(camera.Value.X, camera.Value.Y, party.Value.X, party.Value.Y)))
            {
                _travel.StopParty();
                return;
            }

            if (_travel.TravelToPoint(camera.Value.X, camera.Value.Y))
            {
                // As after a sighted click: the camera follows the party again.
                _lookup.FollowParty();
            }
        }

        /// <summary>
        /// The camera's point with its terrain and the party's state. A camera that
        /// follows the party may lag a step behind it, so a locked camera reads as the
        /// party's own position.
        /// </summary>
        private bool TryReadPoint(out float x, out float y, out MapPartyState? party, out MapTerrain? terrain)
        {
            x = 0f;
            y = 0f;
            party = null;
            terrain = null;
            MapCameraPoint? camera = _lookup.ReadCameraPoint();
            if (camera == null)
            {
                return false;
            }

            party = _travel.ReadParty();
            x = camera.Value.X;
            y = camera.Value.Y;
            if (camera.Value.IsLockedToParty && party != null)
            {
                x = party.Value.X;
                y = party.Value.Y;
            }

            terrain = _lookup.DescribeTerrainAt(x, y);
            return true;
        }

        private void ReturnToParty()
        {
            if (_lookup.ReturnCameraToParty())
            {
                _travel.LookAtTheGround();
                _screenReader.Announce(MapLookupComposer.BackOnParty, AnnouncementPriority.Interrupt);
            }
        }

        private void HandleZoom(float dt)
        {
            ApplyZoom(_zoomIn.Update(_keys.IsHeld(MapActions.ZoomIn), dt), zoomingIn: true);
            ApplyZoom(_zoomOut.Update(_keys.IsHeld(MapActions.ZoomOut), dt), zoomingIn: false);
        }

        private void ApplyZoom(HoldRepeatTracker.Result result, bool zoomingIn)
        {
            if (result.PressedEdge)
            {
                _zoomHeldMoved = false;
                if (StepZoom(zoomingIn, notches: 1f))
                {
                    AnnounceZoom(zoomingIn);
                }
            }
            else if (result.ContinuousSeconds > 0f)
            {
                if (StepZoom(zoomingIn, notches: result.ContinuousSeconds * ZoomNotchesPerSecond))
                {
                    _zoomHeldMoved = true;
                }
            }
            else if (result.Released && _zoomHeldMoved)
            {
                _zoomHeldMoved = false;
                AnnounceZoom(zoomingIn);
            }
        }

        /// <summary>Moves the zoom target by the game's own notch size, clamped to the game's range.</summary>
        private bool StepZoom(bool zoomingIn, float notches)
        {
            MapCameraZoom? current = _lookup.ReadZoom();
            if (current == null)
            {
                return false;
            }

            MapCameraZoom zoom = current.Value;
            float notch = ZoomNotchFraction * (zoom.Distance + ZoomNotchOffset) * notches;
            float target = zoom.TargetDistance + (zoomingIn ? -notch : notch);
            if (zoom.MaxDistance > zoom.MinDistance)
            {
                target = Math.Max(zoom.MinDistance, Math.Min(zoom.MaxDistance, target));
            }

            return _lookup.SetZoomTarget(target);
        }

        private void AnnounceZoom(bool zoomingIn)
        {
            MapCameraZoom? current = _lookup.ReadZoom();
            if (current == null)
            {
                return;
            }

            MapCameraZoom zoom = current.Value;
            _screenReader.Announce(
                MapLookupComposer.DescribeZoom(zoom.TargetDistance, zoom.MinDistance, zoom.MaxDistance, zoomingIn),
                AnnouncementPriority.Interrupt);
        }

        private void ResetZoomHold()
        {
            _zoomIn.Update(isDown: false, 0f);
            _zoomOut.Update(isDown: false, 0f);
            _zoomHeldMoved = false;
        }
    }
}
