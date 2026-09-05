using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// Map lookup (round 84, the user's design): the sighted player pans the campaign
    /// map camera with W A S D and looks; the blind player pans with the same keys and
    /// hears. Whenever the camera has been panned away from the party and comes to
    /// rest, the point under it is read — terrain, the nearest settlement from there,
    /// and where the party is. A camera following the party stays quiet (it moves
    /// constantly while traveling). Period reads the current point on demand, on the
    /// party too. Home runs the game's own fast move back onto the party. The game's
    /// own Q and E rotate and Shift speeds the pan, untouched.
    /// </summary>
    public sealed class MapLookupHotkeys
    {
        /// <summary>How long the camera must stand still after a pan before the point is read.</summary>
        public const float RestSecondsBeforeReading = 0.35f;

        /// <summary>Camera movement smaller than this, in map units, counts as standing still.</summary>
        public const float StillEpsilon = 0.05f;

        private readonly IScreenReaderService _screenReader;
        private readonly IMapLookupProvider _lookup;
        private readonly IMapTravelProvider _travel;
        private readonly Func<bool> _narrationContextActive;
        private readonly IInputSource _input;
        private readonly IGameLocation _location;
        private readonly LogService _log;

        private MapCameraPoint? _lastPoint;
        private bool _panned;
        private float _restSeconds;

        public MapLookupHotkeys(
            IScreenReaderService screenReader,
            IMapLookupProvider lookup,
            IMapTravelProvider travel,
            Func<bool> narrationContextActive,
            IInputSource input,
            IGameLocation location,
            LogService log)
        {
            _screenReader = screenReader;
            _lookup = lookup;
            _travel = travel;
            _narrationContextActive = narrationContextActive;
            _input = input;
            _location = location;
            _log = log;
        }

        public void Tick(float dt)
        {
            if (!_location.IsOnCampaignMap)
            {
                _lastPoint = null;
                _panned = false;
                return;
            }

            if (_narrationContextActive())
            {
                return;
            }

            try
            {
                if (_input.IsKeyPressed(Key.Home))
                {
                    ReturnToParty();
                    return;
                }

                if (_input.IsKeyPressed(Key.Period))
                {
                    ReadCurrentPoint();
                    return;
                }

                WatchTheCamera(dt);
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
                ReadCurrentPoint();
            }
        }

        private void ReadCurrentPoint()
        {
            MapCameraPoint? camera = _lookup.ReadCameraPoint();
            if (camera == null)
            {
                return;
            }

            MapCameraPoint point = camera.Value;
            string? terrain = _lookup.DescribeTerrainAt(point.X, point.Y);
            MapPartyState? party = _travel.ReadParty();
            var destinations = new List<MapDestination>();
            _travel.CollectDestinations(destinations);
            MapDestination? nearest = MapLookupComposer.Nearest(destinations, point.X, point.Y);
            string text = party == null
                ? (terrain == null ? MapLookupComposer.OffTheMap : terrain)
                : MapLookupComposer.ComposeLookup(
                    terrain, point.X, point.Y, party.Value.X, party.Value.Y, party.Value.SpeedPerHour, nearest);
            _screenReader.Announce(text, AnnouncementPriority.Interrupt);
        }

        private void ReturnToParty()
        {
            if (_lookup.ReturnCameraToParty())
            {
                _panned = false;
                _screenReader.Announce(MapLookupComposer.BackOnParty, AnnouncementPriority.Interrupt);
            }
        }
    }
}
