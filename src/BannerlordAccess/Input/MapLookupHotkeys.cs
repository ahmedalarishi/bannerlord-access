using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// Map lookup (rounds 84 and 85, the user's design): the sighted player pans the
    /// campaign map camera with the game's own keys and looks; the blind player pans with
    /// the same keys and hears. Whenever the camera has been panned away from the party
    /// and comes to rest, the point under it is read in one short line: terrain, compass
    /// from the party, travel time. A camera following the party stays quiet (it moves
    /// constantly while traveling).
    ///
    /// Its keys read the point's details, the terrain's travel penalty, the nearest
    /// settlement, and on the party its speed breakdown; make the map click where the
    /// camera looks, which on open terrain travels there, and on the party is the click on
    /// your own party, which the game treats as hold position; zoom, a tap for one wheel
    /// notch, held to keep going; and run the game's own fast move back onto the party.
    /// The game's own keys that rotate the camera and speed the pan stay untouched.
    /// </summary>
    internal sealed class MapLookupHotkeys
    {
        /// <summary>How long the camera must stand still after a pan before the point is read.</summary>
        public const float RestSecondsBeforeReading = 0.35f;

        /// <summary>Camera movement smaller than this, in map units, counts as standing still.</summary>
        public const float StillEpsilon = 0.05f;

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
        private readonly Func<bool> _narrationContextActive;
        private readonly KeyReader _keys;
        private readonly IGameLocation _location;
        private readonly LogService _log;
        private readonly FirstPressed _atThePoint;
        private readonly HoldRepeatTracker _zoomIn = new HoldRepeatTracker(ZoomHoldDelaySeconds);
        private readonly HoldRepeatTracker _zoomOut = new HoldRepeatTracker(ZoomHoldDelaySeconds);

        private MapCameraPoint? _lastPoint;
        private bool _panned;
        private float _restSeconds;
        private bool _zoomHeldMoved;

        internal MapLookupHotkeys(
            IScreenReaderService screenReader,
            IMapLookupProvider lookup,
            MapTravelNavigator travel,
            Func<bool> narrationContextActive,
            KeyReader keys,
            IGameLocation location,
            LogService log)
        {
            _screenReader = screenReader ?? throw new ArgumentNullException(nameof(screenReader));
            _lookup = lookup ?? throw new ArgumentNullException(nameof(lookup));
            _travel = travel ?? throw new ArgumentNullException(nameof(travel));
            _narrationContextActive = narrationContextActive ?? throw new ArgumentNullException(nameof(narrationContextActive));
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _location = location ?? throw new ArgumentNullException(nameof(location));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _atThePoint = new FirstPressed(keys)
            {
                { MapActions.BackToParty, ReturnToParty },
                { MapActions.Spot, ReadDetails },
                { MapActions.ClickUnderTheCamera, ClickWhereTheCameraLooks },
            };
        }

        public void Tick(float dt)
        {
            if (!_location.IsOnCampaignMap)
            {
                _lastPoint = null;
                _panned = false;
                ResetZoomHold();
                return;
            }

            if (_narrationContextActive())
            {
                ResetZoomHold();
                return;
            }

            try
            {
                HandleZoom(dt);

                if (!_atThePoint.Act())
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

            MapCameraPoint point = camera.Value;
            if (point.IsLockedToParty)
            {
                // Following the party: the camera moves with every step; nothing to read.
                _lastPoint = point;
                _panned = false;
                return;
            }

            if (_lastPoint == null)
            {
                _lastPoint = point;
                return;
            }

            float dx = point.X - _lastPoint.Value.X;
            float dy = point.Y - _lastPoint.Value.Y;
            _lastPoint = point;
            if (Math.Sqrt(dx * dx + dy * dy) > StillEpsilon)
            {
                _panned = true;
                _restSeconds = 0f;
                return;
            }

            if (!_panned)
            {
                return;
            }

            _restSeconds += dt;
            if (_restSeconds >= RestSecondsBeforeReading)
            {
                _panned = false;
                ReadGlance();
            }
        }

        /// <summary>The resting camera's one line: terrain, compass from the party, travel time.</summary>
        private void ReadGlance()
        {
            if (!TryReadPoint(out float x, out float y, out MapPartyState? party, out MapTerrain? terrain))
            {
                return;
            }

            string text = party == null
                ? (terrain?.Name ?? MapLookupComposer.OffTheMap)
                : MapLookupComposer.ComposeGlance(
                    terrain?.Name, x, y, party.Value.X, party.Value.Y, party.Value.SpeedPerHour);
            _screenReader.Announce(text, AnnouncementPriority.Interrupt);
        }

        /// <summary>The point's details: the travel penalty, the nearest settlement, the party's speed on the party.</summary>
        private void ReadDetails()
        {
            if (!TryReadPoint(out float x, out float y, out MapPartyState? party, out MapTerrain? terrain))
            {
                return;
            }

            if (party == null)
            {
                _screenReader.Announce(terrain?.Name ?? MapLookupComposer.OffTheMap, AnnouncementPriority.Interrupt);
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
                _panned = false;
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
                _panned = false;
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
