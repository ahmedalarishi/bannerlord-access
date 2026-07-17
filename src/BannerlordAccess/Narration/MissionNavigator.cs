using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Target-list navigation for missions: cycle points of interest nearest-first, announce
    /// bearing and distance from the live player pose, detect arrival, optionally snap the
    /// player's facing toward the selected target. Selection is tracked by target identity,
    /// never by list index — every announcement re-queries sources and re-sorts, per the
    /// never-cache rule.
    /// </summary>
    public sealed class MissionNavigator
    {
        internal const float ArrivalRadiusMeters = 2f;
        internal const float ArrivalRearmRadiusMeters = 4f;

        private readonly IScreenReaderService _screenReader;
        private readonly Func<NavPlayerState?> _player;
        private readonly IReadOnlyList<IMissionNavTargetSource> _sources;
        private readonly LogService _log;
        private readonly Action<float, float> _applyFacing;

        private string? _currentId;
        private bool _arrivalAnnounced;

        public MissionNavigator(
            IScreenReaderService screenReader,
            Func<NavPlayerState?> player,
            IReadOnlyList<IMissionNavTargetSource> sources,
            LogService log,
            Action<float, float> applyFacing)
        {
            _screenReader = screenReader;
            _player = player;
            _sources = sources;
            _log = log;
            _applyFacing = applyFacing;
        }

        /// <summary>Live probe: any targets available right now? Never announces.</summary>
        public bool HasTargets
        {
            get
            {
                NavPlayerState? player = ReadPlayerSafely();
                return player != null && QueryTargets(player.Value).Count > 0;
            }
        }

        public void CycleNext() => Cycle(+1);

        public void CyclePrevious() => Cycle(-1);

        /// <summary>Re-announce the selected target from live state (repeat-bearing key).</summary>
        public void AnnounceCurrent()
        {
            if (!TryGetContext(out NavPlayerState player, out List<NavTarget> targets))
            {
                return;
            }

            int index = IndexOfCurrent(targets);
            Select(targets, index < 0 ? 0 : index, player);
        }

        /// <summary>Snap the player's facing toward the selected (or nearest) target.</summary>
        public void TurnToTarget()
        {
            if (!TryGetContext(out NavPlayerState player, out List<NavTarget> targets))
            {
                return;
            }

            int index = IndexOfCurrent(targets);
            if (index < 0)
            {
                index = 0;
            }

            NavTarget target = targets[index];
            SetCurrent(target);
            float dx = target.X - player.X;
            float dy = target.Y - player.Y;
            float length = (float)Math.Sqrt((double)dx * dx + (double)dy * dy);
            if (length > 0.001f)
            {
                _applyFacing(dx / length, dy / length);
            }

            float distance = Distance(player, target);
            _screenReader.Announce(
                $"Facing {target.Name}, {NavBearingComposer.DescribeDistance(distance)}.",
                AnnouncementPriority.Interrupt);
        }

        /// <summary>
        /// Arrival detection; call periodically while a mission runs. Announces once inside
        /// the arrival radius, re-arms only after leaving the wider hysteresis radius.
        /// </summary>
        public void Tick()
        {
            if (_currentId == null)
            {
                return;
            }

            NavPlayerState? playerState = ReadPlayerSafely();
            if (playerState == null)
            {
                return;
            }

            NavPlayerState player = playerState.Value;
            NavTarget? target = QueryTargets(player).FirstOrDefault(t => t.Id == _currentId);
            if (target == null)
            {
                return;
            }

            float distance = Distance(player, target);
            if (!_arrivalAnnounced && distance <= ArrivalRadiusMeters)
            {
                _arrivalAnnounced = true;
                _screenReader.Announce(NavBearingComposer.ComposeArrival(target.Name), AnnouncementPriority.Normal);
            }
            else if (_arrivalAnnounced && distance >= ArrivalRearmRadiusMeters)
            {
                _arrivalAnnounced = false;
            }
        }

        private void Cycle(int step)
        {
            if (!TryGetContext(out NavPlayerState player, out List<NavTarget> targets))
            {
                return;
            }

            int index = IndexOfCurrent(targets);
            int next = index < 0 ? 0 : Modulo(index + step, targets.Count);
            Select(targets, next, player);
        }

        private void Select(List<NavTarget> targets, int index, NavPlayerState player)
        {
            NavTarget target = targets[index];
            SetCurrent(target);
            _screenReader.Announce(
                NavBearingComposer.ComposeTarget(
                    target.Name,
                    player.X, player.Y, player.Z,
                    player.FacingX, player.FacingY,
                    target.X, target.Y, target.Z,
                    index + 1, targets.Count),
                AnnouncementPriority.Interrupt);
        }

        private void SetCurrent(NavTarget target)
        {
            if (_currentId != target.Id)
            {
                _currentId = target.Id;
                _arrivalAnnounced = false;
            }
        }

        private bool TryGetContext(out NavPlayerState player, out List<NavTarget> targets)
        {
            targets = new List<NavTarget>();
            NavPlayerState? playerState = ReadPlayerSafely();
            if (playerState == null)
            {
                player = default;
                _screenReader.Announce("Navigation unavailable.", AnnouncementPriority.Interrupt);
                return false;
            }

            player = playerState.Value;
            targets = QueryTargets(player);
            if (targets.Count == 0)
            {
                _screenReader.Announce("No navigation targets.", AnnouncementPriority.Interrupt);
                return false;
            }

            return true;
        }

        private NavPlayerState? ReadPlayerSafely()
        {
            try
            {
                return _player();
            }
            catch (Exception exception)
            {
                _log.Error("Reading mission player state failed.", exception);
                return null;
            }
        }

        private List<NavTarget> QueryTargets(NavPlayerState player)
        {
            var collected = new List<NavTarget>();
            foreach (IMissionNavTargetSource source in _sources)
            {
                try
                {
                    source.Collect(collected);
                }
                catch (Exception exception)
                {
                    _log.Error($"Nav target source {source.GetType().Name} failed.", exception);
                }
            }

            return collected
                .OrderBy(t => DistanceSquared(player, t))
                .ThenBy(t => t.Id, StringComparer.Ordinal)
                .ToList();
        }

        private int IndexOfCurrent(List<NavTarget> targets)
        {
            return _currentId == null ? -1 : targets.FindIndex(t => t.Id == _currentId);
        }

        private static double DistanceSquared(NavPlayerState player, NavTarget target)
        {
            double dx = target.X - player.X;
            double dy = target.Y - player.Y;
            double dz = target.Z - player.Z;
            return dx * dx + dy * dy + dz * dz;
        }

        private static float Distance(NavPlayerState player, NavTarget target)
        {
            return (float)Math.Sqrt(DistanceSquared(player, target));
        }

        private static int Modulo(int value, int count) => ((value % count) + count) % count;
    }
}
