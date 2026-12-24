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
        private readonly Action<float, float, float> _applyFacing;
        private readonly Func<float, float, bool>? _steerMount;

        private string? _currentId;
        private string? _currentCategory;
        private bool _arrivalAnnounced;

        // Which source had the selected target the last time it was looked up: asked
        // first the next time, so that looking it up again costs one source and not
        // all of them. Where to look, never what was found.
        private int _courseSource;
        private readonly List<NavTarget> _courseScratch = new List<NavTarget>();

        // The tracked target (round 109, the user's design): the one the path beacon
        // leads to, made so by a key on the chosen target. Identity only, as for the
        // selection: where it is, is read live whenever it is asked for. It has its own
        // "Reached", because the brackets may be on something else by then.
        private string? _trackedId;
        private bool _trackedArrivalAnnounced;
        private int _trackedSource;

        // Which source had each thing of the last look around (round 111; for each thing
        // since round 121). A sweep finds its things again as their sounds are due, and a
        // door and a person come from different sources. Where to look, never what was found.
        private readonly Dictionary<string, int> _surroundingSources = new Dictionary<string, int>(StringComparer.Ordinal);

        // The same for the last look that pulses made (round 144), apart from the sweep's:
        // each of the two finds its own things again, whichever looked last. With it the
        // scratch lists of those reads, kept so that a read takes no memory.
        private readonly Dictionary<string, int> _spotSources = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<NavSpot> _spotScratch = new List<NavSpot>();
        private readonly List<string> _spotIds = new List<string>();

        /// <summary>Tracking asked for with nothing chosen: the player's keys for choosing (round 153).</summary>
        private static readonly KeySentence ChooseATargetFirst = KeySentence.OfEach(
            "Choose a target with the brackets first.", "Choose a target first.", SceneActions.NextTarget, SceneActions.PreviousTarget);

        private readonly KeyBindings _keys;

        /// <param name="keys">The keys the player has, which its words name. Left out, the keys as they come.</param>
        internal MissionNavigator(
            IScreenReaderService screenReader,
            Func<NavPlayerState?> player,
            IReadOnlyList<IMissionNavTargetSource> sources,
            LogService log,
            Action<float, float, float> applyFacing,
            IMissionPathSource? paths = null,
            Func<float, float, bool>? steerMount = null,
            Action<NavPlayerState, NavTarget>? measureWay = null,
            KeyBindings? keys = null)
        {
            _keys = keys ?? new KeyBindings(KeyActions.All);
            _steerMount = steerMount;
            _measureWay = measureWay;
            _screenReader = screenReader;
            _player = player;
            _sources = sources;
            _log = log;
            _applyFacing = applyFacing;
            _paths = paths;
        }

        private readonly IMissionPathSource? _paths;

        /// <summary>The path key's measurement (round 121, <see cref="PathWidthNote"/>): told of each press once its line is spoken.</summary>
        private readonly Action<NavPlayerState, NavTarget>? _measureWay;

        /// <summary>
        /// The corner the player was last pointed at; reaching it (within the corner
        /// radius) speaks the next leg on its own. Walking away stays silent — guidance
        /// points, it never handholds, and diverging is the player's right.
        /// </summary>
        private (float X, float Y)? _guidedCorner;

        /// <summary>
        /// Snap the player's facing onto the walkable path: face the next corner of the
        /// navmesh route (level view — this is walking guidance, not aiming) and speak
        /// the distances. Falls back to facing the target honestly when no path exists.
        /// </summary>
        public void TurnToPath()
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
            TurnToPath(player, target);
            _measureWay?.Invoke(player, target);
        }

        private void TurnToPath(NavPlayerState player, NavTarget target)
        {
            float distanceToTarget = Distance(player, target);

            if (!TryGetGuidance(player, target, out IReadOnlyList<(float X, float Y)>? corners))
            {
                // No path system available: a plain flat turn toward the target.
                string horse = FaceFlat(player, target.X, target.Y, alsoTheMount: true);
                _screenReader.Announce(
                    $"Facing {target.Name}, {NavBearingComposer.DescribeDistance(distanceToTarget)}.{horse}",
                    AnnouncementPriority.Interrupt);
                return;
            }

            if (corners == null)
            {
                _guidedCorner = null;
                string horse = FaceFlat(player, target.X, target.Y, alsoTheMount: true);
                _screenReader.Announce(
                    $"No walkable path. Facing {target.Name}, {NavBearingComposer.DescribeDistance(distanceToTarget)}.{horse}",
                    AnnouncementPriority.Interrupt);
                return;
            }

            int next = PathGuide.NextCornerIndex(player.X, player.Y, corners);
            if (next < 0)
            {
                // Start and destination share a spot: the target is right here.
                _guidedCorner = null;
                string horse = FaceFlat(player, target.X, target.Y, alsoTheMount: true);
                _screenReader.Announce(
                    PathGuide.ComposeAfterSnap(target.Name, distanceToTarget, distanceToTarget, isFinal: true) + horse,
                    AnnouncementPriority.Interrupt);
                return;
            }

            bool isFinal = next == corners.Count - 1;
            (float cornerX, float cornerY) = corners[next];
            float distanceToCorner = Distance2D(player.X, player.Y, cornerX, cornerY);
            float remaining = PathGuide.RemainingDistance(player.X, player.Y, corners, next);
            string turning = FaceFlat(player, cornerX, cornerY, alsoTheMount: true);
            _guidedCorner = isFinal ? ((float, float)?)null : (cornerX, cornerY);
            _screenReader.Announce(
                PathGuide.ComposeAfterSnap(target.Name, distanceToCorner, remaining, isFinal) + turning,
                AnnouncementPriority.Interrupt);
        }

        /// <summary>
        /// Consults the path system for a route to the target. False when there is no
        /// path system (classic straight-line behavior applies) or the query failed
        /// (logged; a failure is not knowledge that no path exists). When true,
        /// corners is null exactly when the mesh has no walkable route.
        /// </summary>
        private bool TryGetGuidance(
            NavPlayerState player, NavTarget target, out IReadOnlyList<(float X, float Y)>? corners)
        {
            corners = null;
            if (_paths == null)
            {
                return false;
            }

            try
            {
                corners = _paths.GetPathCorners(player.X, player.Y, player.Z, target.X, target.Y, target.Z);
                return true;
            }
            catch (Exception exception)
            {
                _log.Error("Path query failed during navigation.", exception);
                return false;
            }
        }

        /// <summary>
        /// Turns the view level toward a point on the ground. For the path key it also
        /// asks for the ridden horse to be turned there (round 107): the answer is the
        /// words to add to the announcement when a horse is being turned, else nothing.
        /// </summary>
        private string FaceFlat(NavPlayerState player, float x, float y, bool alsoTheMount = false)
        {
            float dx = x - player.X;
            float dy = y - player.Y;
            float length = (float)Math.Sqrt((double)dx * dx + (double)dy * dy);
            if (length <= 0.001f)
            {
                return string.Empty;
            }

            _applyFacing(dx / length, dy / length, 0f);
            if (!alsoTheMount || _steerMount == null)
            {
                return string.Empty;
            }

            try
            {
                return _steerMount(dx / length, dy / length) ? " Turning your horse." : string.Empty;
            }
            catch (Exception exception)
            {
                _log.Error("Turning the mount onto the path failed.", exception);
                return string.Empty;
            }
        }

        private static float Distance2D(float x0, float y0, float x1, float y1)
        {
            double dx = x1 - x0;
            double dy = y1 - y0;
            return (float)Math.Sqrt(dx * dx + dy * dy);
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

        /// <summary>True once a target has been chosen (no live read: SelectedTarget re-queries the scene).</summary>
        public bool HasSelection => _currentId != null;

        /// <summary>The chosen target's identity, or null. No live read: the target may have left the scene.</summary>
        public string? SelectedId => _currentId;

        /// <summary>The tracked target's identity, or null. No live read: the target may have left the scene.</summary>
        public string? TrackedId => _trackedId;

        /// <summary>
        /// The tracking key (round 109, the user's design after the beacon's first field
        /// test: the beacon sounded for whatever the brackets were on, so browsing the
        /// list moved it from target to target). On the chosen target it makes that one
        /// the tracked target, which the beacon leads to from then on, whatever the
        /// brackets choose afterwards. On the tracked target it stops the tracking.
        /// </summary>
        /// <param name="beaconOn">Whether the path beacon is on: with it off, the line says so.</param>
        public void ToggleTracking(bool beaconOn = true)
        {
            NavTarget? chosen = FindSelected();
            if (chosen == null)
            {
                _screenReader.Announce(ChooseATargetFirst.In(_keys), AnnouncementPriority.Interrupt);
                return;
            }

            if (_trackedId == chosen.Id)
            {
                _trackedId = null;
                _trackedArrivalAnnounced = false;
                _log.Debug($"Tracking stopped ({chosen.Name}).");
                _screenReader.Announce("Tracking stopped.", AnnouncementPriority.Interrupt);
                return;
            }

            // While the tracked target is also the chosen one, "Reached" is the
            // selection's; it is handed over when the selection leaves it
            // (KeepReachedForTheTrackedTarget), so nothing has to be copied here.
            _trackedId = chosen.Id;
            _trackedSource = _courseSource;
            _log.Debug(FormattableString.Invariant($"Tracking {chosen.Name} ({chosen.Id}) at {chosen.X:F0}, {chosen.Y:F0}, {chosen.Z:F0}."));
            _screenReader.Announce(
                beaconOn ? $"Tracking {chosen.Name}." : $"Tracking {chosen.Name}. The path beacon is off.",
                AnnouncementPriority.Interrupt);
        }

        /// <summary>
        /// Chooses the tracked target again and reads its line, as if the brackets had
        /// landed on it: the way back to the destination after browsing other things,
        /// so that the path key, the facing key and the repeat key act on it again.
        /// </summary>
        public void SelectTracked()
        {
            if (_trackedId == null)
            {
                _screenReader.Announce("Nothing is tracked.", AnnouncementPriority.Interrupt);
                return;
            }

            NavTarget? tracked = Find(_trackedId, ref _trackedSource);
            if (tracked == null)
            {
                _screenReader.Announce("The tracked target is out of range.", AnnouncementPriority.Interrupt);
                return;
            }

            string? categoryBefore = _currentCategory;
            _currentCategory = tracked.Category;
            if (!TryGetContext(out NavPlayerState player, out List<NavTarget> targets))
            {
                _currentCategory = categoryBefore;
                return;
            }

            int index = targets.FindIndex(target => target.Id == _trackedId);
            if (index < 0)
            {
                _currentCategory = categoryBefore;
                _screenReader.Announce("The tracked target is out of range.", AnnouncementPriority.Interrupt);
                return;
            }

            Select(targets, index, player);
        }

        /// <summary>
        /// Where the next stretch of the way to the tracked target leads right now (round
        /// 108, for the path beacon; to the tracked target since round 109): the point
        /// <see cref="TurnToPath"/> would turn to on this tick with that target chosen, so
        /// the beacon's sound and the spoken directions are one answer. Everything is
        /// read live. False when nothing is tracked, the tracked target is out of the
        /// list's range, or the player cannot be read. It says nothing and changes nothing.
        /// </summary>
        public bool TryReadCourse(out NavCourse course)
        {
            course = default;
            if (_trackedId == null)
            {
                return false;
            }

            NavPlayerState? playerState = ReadPlayerSafely();
            if (playerState == null)
            {
                return false;
            }

            NavPlayerState player = playerState.Value;
            NavTarget? target = Find(_trackedId, ref _trackedSource);
            if (target == null)
            {
                return false;
            }

            // Arrived is the navigator's own "Reached", with its own way back: true from
            // the moment the target is reached until "Reached" is armed again.
            bool reachedSaid = _trackedId == _currentId ? _arrivalAnnounced : _trackedArrivalAnnounced;
            bool arrived = reachedSaid || (target.InReach ?? Distance(player, target) <= ArrivalRadiusMeters);

            float x = target.X;
            float y = target.Y;
            bool isLastStretch = true;
            if (!arrived
                && TryGetGuidance(player, target, out IReadOnlyList<(float X, float Y)>? corners)
                && corners != null)
            {
                int next = PathGuide.NextCornerIndex(player.X, player.Y, corners);
                if (next >= 0)
                {
                    (x, y) = corners[next];
                    isLastStretch = next == corners.Count - 1;
                }
            }

            course = new NavCourse(player, target.Id, target.Name, x, y, isLastStretch ? target.Z : player.Z, isLastStretch, arrived);
            return true;
        }

        /// <summary>
        /// What is around the player, for the sweep (round 111, step 3 of the sound
        /// engine), as it stands now, nearest first, with the pose it was read with. Until
        /// round 121 this was the category the brackets step through; by the owner's word
        /// it is everything, or one kind that the key names. The brackets' own
        /// category and choice are left alone. With nothing at all to offer it says why, as
        /// a bracket key does ("No navigation targets.", "Navigation unavailable."), and
        /// answers false. A named kind with nothing of it around is an answer, for the sweep
        /// to say.
        /// </summary>
        /// <param name="kind">The one kind to look for (<see cref="NavTarget.Kind"/>), or null for everything.</param>
        public bool TryReadSurroundings(string? kind, out NavSurroundings surroundings)
        {
            surroundings = default;
            NavPlayerState? player = ReadPlayerSafely();
            if (player == null)
            {
                _screenReader.Announce("Navigation unavailable.", AnnouncementPriority.Interrupt);
                return false;
            }

            _surroundingSources.Clear();
            List<NavTarget> targets = QueryTargets(player.Value, _surroundingSources);
            if (kind != null)
            {
                targets = targets.Where(target => target.Kind == kind).ToList();
            }
            else if (targets.Count == 0)
            {
                _screenReader.Announce("No navigation targets.", AnnouncementPriority.Interrupt);
                return false;
            }

            surroundings = new NavSurroundings(player.Value, targets);
            return true;
        }

        /// <summary>
        /// One thing of the last look around as it stands now, found by its identity, with
        /// the pose now: what a sweep asks at the moment a thing's sound is due. One source
        /// is asked, the one that had it in that look. False when it has left the scene or
        /// the player cannot be read. It says nothing and changes nothing.
        /// </summary>
        public bool TryReadThing(string id, out NavPlayerState player, out NavTarget thing)
        {
            thing = null!;
            NavPlayerState? playerState = ReadPlayerSafely();
            if (playerState == null)
            {
                player = default;
                return false;
            }

            player = playerState.Value;
            NavTarget? found = _surroundingSources.TryGetValue(id, out int source) ? FindIn(source, id) : null;
            if (found == null)
            {
                return false;
            }

            thing = found;
            return true;
        }

        /// <summary>
        /// A look around that says nothing (round 144, for pulses): the things of the
        /// wanted kinds as bare places, as they stand now, in no order, with the pose
        /// they were read with. It is made a few times a second for as long as pulses are
        /// on, so it asks as little of the game as it can: a source that can have nothing
        /// of what is wanted is passed by (<see cref="INavTargetKinds"/>), and a
        /// source of bare places is asked for those (<see cref="IMissionNavSpotSource"/>).
        /// False when the player cannot be read. With nothing around it is an answer with
        /// nothing in it. It chooses nothing and changes nothing the brackets or a sweep
        /// go by.
        /// </summary>
        /// <param name="wanted">Whether things of a kind are wanted (<see cref="NavTarget.Kind"/>).</param>
        /// <param name="into">The places are added here.</param>
        public bool TryReadSpots(Func<string, bool> wanted, List<NavSpot> into, out NavPlayerState player)
        {
            if (wanted == null)
            {
                throw new ArgumentNullException(nameof(wanted));
            }

            if (into == null)
            {
                throw new ArgumentNullException(nameof(into));
            }

            NavPlayerState? playerState = ReadPlayerSafely();
            if (playerState == null)
            {
                player = default;
                return false;
            }

            player = playerState.Value;
            _spotSources.Clear();
            for (int source = 0; source < _sources.Count; source++)
            {
                IMissionNavTargetSource asked = _sources[source];
                if (asked is INavTargetKinds declared && !AnyWanted(declared.Kinds, wanted))
                {
                    continue;
                }

                int before = into.Count;
                try
                {
                    if (asked is IMissionNavSpotSource bare)
                    {
                        _spotScratch.Clear();
                        bare.CollectSpots(_spotScratch);
                        foreach (NavSpot spot in _spotScratch)
                        {
                            if (wanted(spot.Kind))
                            {
                                into.Add(spot);
                            }
                        }
                    }
                    else
                    {
                        _courseScratch.Clear();
                        asked.Collect(_courseScratch);
                        foreach (NavTarget target in _courseScratch)
                        {
                            if (wanted(target.Kind))
                            {
                                into.Add(Bare(target));
                            }
                        }
                    }
                }
                catch (Exception exception)
                {
                    // Asked a few times a second: once, or the log is full in a minute.
                    _log.ErrorOnce($"Nav target source {asked.GetType().Name} failed in a look for pulses.", exception);
                }
                finally
                {
                    _spotScratch.Clear();
                    _courseScratch.Clear();
                }

                for (int index = before; index < into.Count; index++)
                {
                    _spotSources[into[index].Id] = source;
                }
            }

            return true;
        }

        /// <summary>
        /// The things of the last such look that have these identities, as bare places as
        /// they stand now, with the pose now: what pulses ask in a frame in which sounds
        /// are due. Each source that had one of them is asked once, for all of its
        /// things together; no other source is asked. A thing that has left is not among
        /// them, and neither is one the last look did not have. A thing comes with the
        /// kind it is of now, wanted or not: a person may have changed sides. False
        /// when the player cannot be read. It says nothing and changes nothing.
        /// </summary>
        /// <param name="into">The places are added here.</param>
        public bool TryFindSpots(IReadOnlyList<string> ids, List<NavSpot> into, out NavPlayerState player)
        {
            if (ids == null)
            {
                throw new ArgumentNullException(nameof(ids));
            }

            if (into == null)
            {
                throw new ArgumentNullException(nameof(into));
            }

            NavPlayerState? playerState = ReadPlayerSafely();
            if (playerState == null)
            {
                player = default;
                return false;
            }

            player = playerState.Value;
            for (int source = 0; source < _sources.Count; source++)
            {
                _spotIds.Clear();
                for (int index = 0; index < ids.Count; index++)
                {
                    string id = ids[index];
                    if (id != null && _spotSources.TryGetValue(id, out int had) && had == source)
                    {
                        _spotIds.Add(id);
                    }
                }

                if (_spotIds.Count == 0)
                {
                    continue;
                }

                IMissionNavTargetSource asked = _sources[source];
                try
                {
                    if (asked is IMissionNavSpotSource bare)
                    {
                        bare.FindSpots(_spotIds, into);
                    }
                    else
                    {
                        _courseScratch.Clear();
                        asked.Collect(_courseScratch);
                        foreach (NavTarget target in _courseScratch)
                        {
                            if (_spotIds.Contains(target.Id))
                            {
                                into.Add(Bare(target));
                            }
                        }
                    }
                }
                catch (Exception exception)
                {
                    _log.ErrorOnce($"Nav target source {asked.GetType().Name} failed in a read for pulses.", exception);
                }
                finally
                {
                    _courseScratch.Clear();
                }
            }

            return true;
        }

        private static bool AnyWanted(IReadOnlyList<string> kinds, Func<string, bool> wanted)
        {
            for (int index = 0; index < kinds.Count; index++)
            {
                if (wanted(kinds[index]))
                {
                    return true;
                }
            }

            return false;
        }

        private static NavSpot Bare(NavTarget target)
        {
            return new NavSpot(target.Id, target.Kind, target.X, target.Y, target.Z);
        }

        /// <summary>The selected target as it stands now, or null: nothing is selected, or it has left the scene.</summary>
        private NavTarget? FindSelected()
        {
            return _currentId == null ? null : Find(_currentId, ref _courseSource);
        }

        /// <summary>
        /// A target as it stands now, found by asking one source after the other, the
        /// one that had it last first, and stopping at the first that has it.
        /// </summary>
        private NavTarget? Find(string id, ref int sourceThatHadIt)
        {
            int count = _sources.Count;
            for (int offset = 0; offset < count; offset++)
            {
                int index = (sourceThatHadIt + offset) % count;
                NavTarget? found = FindIn(index, id);
                if (found != null)
                {
                    sourceThatHadIt = index;
                    return found;
                }
            }

            return null;
        }

        /// <summary>A target as it stands now, if this one source has it.</summary>
        private NavTarget? FindIn(int source, string id)
        {
            _courseScratch.Clear();
            try
            {
                _sources[source].Collect(_courseScratch);
                return _courseScratch.FirstOrDefault(candidate => candidate.Id == id);
            }
            catch (Exception exception)
            {
                _log.Error($"Nav target source {_sources[source].GetType().Name} failed.", exception);
                return null;
            }
            finally
            {
                _courseScratch.Clear();
            }
        }

        /// <summary>
        /// The selected target as it stands right now (re-queried live), or null when
        /// nothing is selected or the selection has vanished. Lets a key act on "the
        /// seat I navigated to" (round 79: F sits on the selected seat first).
        /// </summary>
        public NavTarget? SelectedTarget
        {
            get
            {
                if (_currentId == null)
                {
                    return null;
                }

                return ReadPlayerSafely() == null ? null : FindSelected();
            }
        }

        public void CycleNext() => Cycle(+1);

        public void CyclePrevious() => Cycle(-1);

        public void CycleCategoryNext() => CycleCategory(+1);

        public void CycleCategoryPrevious() => CycleCategory(-1);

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

            // The thing itself, where the place to walk to is beside it (a horse's body,
            // from the mounting spot at its side; round 97).
            (float faceX, float faceY, float faceZ) = target.FacePoint ?? (target.X, target.Y, target.Z);
            float dx = faceX - player.X;
            float dy = faceY - player.Y;
            float length = (float)Math.Sqrt((double)dx * dx + (double)dy * dy);
            if (length > 0.001f)
            {
                // Pitch from the eyes to the target, so aiming at items on the ground or
                // elevated marks lands close enough for the game's focus raycast.
                float pitch = (float)Math.Atan2(faceZ - player.EyeZ, length);
                _applyFacing(dx / length, dy / length, pitch);
            }

            float distance = target.FacePoint == null ? Distance(player, target) : length;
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
            if (_currentId == null && _trackedId == null)
            {
                return;
            }

            NavPlayerState? playerState = ReadPlayerSafely();
            if (playerState == null)
            {
                return;
            }

            // One source is asked, the one that had the target last (round 109): this runs
            // twice a second, and it used to ask every source for everything.
            NavPlayerState player = playerState.Value;
            NavTarget? target = FindSelected();
            if (target != null)
            {
                AnnounceCornerProgress(player, target);
                _arrivalAnnounced = CheckArrival(player, target, _arrivalAnnounced);
            }

            if (_trackedId == null)
            {
                return;
            }

            if (_trackedId == _currentId)
            {
                return; // one target: "Reached" was said above, once
            }

            // The destination is reached while the brackets are on something else: it is said all the same.
            NavTarget? tracked = Find(_trackedId, ref _trackedSource);
            if (tracked != null)
            {
                _trackedArrivalAnnounced = CheckArrival(player, tracked, _trackedArrivalAnnounced);
            }
        }

        /// <summary>
        /// "Reached" for one target: said once inside the arrival radius, armed again
        /// only beyond the wider one. The answer is whether it stands as said.
        /// </summary>
        private bool CheckArrival(NavPlayerState player, NavTarget target, bool said)
        {
            // Where the game has its own rule for acting on the target, "Reached" is that
            // rule and nothing shorter: a promise F can keep (round 97).
            float distance = Distance(player, target);
            bool arrived = target.InReach ?? distance <= ArrivalRadiusMeters;
            if (!said && arrived)
            {
                _screenReader.Announce(NavBearingComposer.ComposeArrival(target.Name), AnnouncementPriority.Normal);
                return true;
            }

            return said && (arrived || distance < ArrivalRearmRadiusMeters);
        }

        /// <summary>
        /// Walk-along guidance: reaching the corner the player was pointed at speaks the
        /// next leg (Normal priority — it never cuts anything off) from a fresh path.
        /// Nothing fires while the player is away from the corner, so diverging from the
        /// route stays silent by design.
        /// </summary>
        private void AnnounceCornerProgress(NavPlayerState player, NavTarget target)
        {
            if (_guidedCorner == null)
            {
                return;
            }

            (float cornerX, float cornerY) = _guidedCorner.Value;
            if (Distance2D(player.X, player.Y, cornerX, cornerY) > PathGuide.CornerReachedRadiusMeters)
            {
                return;
            }

            _guidedCorner = null; // consumed; re-armed below while turns remain
            if (!TryGetGuidance(player, target, out IReadOnlyList<(float X, float Y)>? corners)
                || corners == null)
            {
                return;
            }

            int next = PathGuide.NextCornerIndex(player.X, player.Y, corners);
            if (next < 0)
            {
                return;
            }

            bool isFinal = next == corners.Count - 1;
            (float nextX, float nextY) = corners[next];
            float remaining = PathGuide.RemainingDistance(player.X, player.Y, corners, next);
            if (!isFinal)
            {
                _guidedCorner = (nextX, nextY);
            }

            _screenReader.Announce(
                PathGuide.ComposeNextLeg(
                    target.Name,
                    player.X, player.Y, player.HeadingX, player.HeadingY,
                    nextX, nextY, remaining, isFinal),
                AnnouncementPriority.Normal);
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
                ComposeSelection(target, player, index + 1, targets.Count), AnnouncementPriority.Interrupt);
        }

        /// <summary>
        /// The selection line is path-aware: when the walkable route bends, speak the
        /// turn and the walking total; a straight route sounds exactly like the classic
        /// line (elevation and aim included); no route keeps the straight line honest.
        ///
        /// Every direction counts from where the player's movement goes (round 109): on
        /// foot that is where they look, as before; on a horse it is where the horse
        /// heads, which is what a rider steers and what the path beacon counts from. Until
        /// then a rider's words counted from their look, and the first field log of the
        /// beacon had the two disagree outright ("left, 64 degrees" spoken, the path
        /// behind on the right by the beacon). The aim readout stays with the look.
        /// </summary>
        private string ComposeSelection(NavTarget target, NavPlayerState player, int position, int total)
        {
            string classic = NavBearingComposer.ComposeTarget(
                target.DisplayName,
                player.X, player.Y, player.Z,
                player.HeadingX, player.HeadingY,
                target.X, target.Y, target.Z,
                position, total,
                player.EyeZ, player.AimPitch,
                target.FacePoint);
            if (!TryGetGuidance(player, target, out IReadOnlyList<(float X, float Y)>? corners))
            {
                return classic;
            }

            if (corners == null)
            {
                _guidedCorner = null;
                return classic + " No walkable path found.";
            }

            int next = PathGuide.NextCornerIndex(player.X, player.Y, corners);
            if (next < 0 || next == corners.Count - 1)
            {
                _guidedCorner = null; // direct route (or already there): classic behavior
                return classic;
            }

            (float cornerX, float cornerY) = corners[next];
            _guidedCorner = (cornerX, cornerY);
            float remaining = PathGuide.RemainingDistance(player.X, player.Y, corners, next);
            return PathGuide.ComposePathTarget(
                target.DisplayName,
                player.X, player.Y, player.HeadingX, player.HeadingY,
                cornerX, cornerY, remaining, position, total);
        }

        private void SetCurrent(NavTarget target)
        {
            if (_currentId != target.Id)
            {
                // "Reached" travels with the tracked target: leaving it keeps what was
                // said for it, and coming back to it does not say it a second time.
                KeepReachedForTheTrackedTarget();
                _currentId = target.Id;
                _arrivalAnnounced = target.Id == _trackedId && _trackedArrivalAnnounced;
            }
        }

        /// <summary>
        /// The selection is about to leave its target. If that is the tracked one, what
        /// "Reached" stands at for it goes with the tracking; from here on the tracked
        /// target's own check keeps it.
        /// </summary>
        private void KeepReachedForTheTrackedTarget()
        {
            if (_currentId != null && _currentId == _trackedId)
            {
                _trackedArrivalAnnounced = _arrivalAnnounced;
            }
        }

        private void CycleCategory(int step)
        {
            NavPlayerState? playerState = ReadPlayerSafely();
            if (playerState == null)
            {
                _screenReader.Announce("Navigation unavailable.", AnnouncementPriority.Interrupt);
                return;
            }

            List<NavTarget> all = QueryTargets(playerState.Value);
            if (all.Count == 0)
            {
                _screenReader.Announce("No navigation targets.", AnnouncementPriority.Interrupt);
                return;
            }

            List<string> categories = CategoriesInFirstAppearanceOrder(all);
            int index = _currentCategory == null ? 0 : Math.Max(0, categories.IndexOf(_currentCategory));
            _currentCategory = categories[Modulo(index + step, categories.Count)];

            // Selection belongs to the previous category; the next cycle starts at the nearest.
            NavTarget? selected = all.FirstOrDefault(t => t.Id == _currentId);
            if (selected == null || selected.Category != _currentCategory)
            {
                KeepReachedForTheTrackedTarget();
                _currentId = null;
            }

            int count = all.Count(t => t.Category == _currentCategory);
            string noun = count == 1 ? "target" : "targets";
            _screenReader.Announce($"{_currentCategory}: {count} {noun}.", AnnouncementPriority.Interrupt);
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
            List<NavTarget> all = QueryTargets(player);
            if (all.Count == 0)
            {
                _screenReader.Announce("No navigation targets.", AnnouncementPriority.Interrupt);
                return false;
            }

            List<string> categories = CategoriesInFirstAppearanceOrder(all);
            if (_currentCategory == null || !categories.Contains(_currentCategory))
            {
                _currentCategory = categories[0];
            }

            string category = _currentCategory;
            targets = all.Where(t => t.Category == category).ToList();
            return true;
        }

        /// <summary>
        /// Stable category order regardless of player movement (the target list itself is
        /// distance-sorted): known categories by rank, anything else alphabetical after.
        /// </summary>
        private static List<string> CategoriesInFirstAppearanceOrder(List<NavTarget> targets)
        {
            return targets
                .Select(t => t.Category)
                .Distinct()
                .OrderBy(CategoryRank)
                .ThenBy(c => c, StringComparer.Ordinal)
                .ToList();
        }

        private static int CategoryRank(string category)
        {
            int place = Array.IndexOf(OrderOfTheLists, category);
            return place < 0 ? OrderOfTheLists.Length : place;
        }

        private static readonly string[] OrderOfTheLists =
        {
            // Enemies lead everything (round 105): with anyone hostile near, the first
            // bracket press of a fight lands on the nearest of them.
            NavTargetCategories.Hostile,

            // Quest markers lead the rest: when a quest points somewhere in this scene,
            // that is the first thing a player wants to find (a fixed place, never the
            // first to appear: the target list is sorted by distance).
            NavTargetCategories.Quests,

            // A list for people of one trade is there in few scenes, and is what those
            // scenes are about: before the lists that every scene has (round 167).
            NavTargetCategories.Trainers,
            NavTargetCategories.PointsOfInterest,
            NavTargetCategories.Objects,
            NavTargetCategories.Items,
            NavTargetCategories.Friendly,
            NavTargetCategories.Neutral,
            NavTargetCategories.Mounts,
        };

        private NavPlayerState? ReadPlayerSafely()
        {
            try
            {
                return _player();
            }
            catch (Exception exception)
            {
                // Asked at every look of pulses, at every sound of the beacon and twice a
                // second while something is tracked: once, or the log is full in a minute.
                // A key that finds no player says so each time, which the log has as a line.
                _log.ErrorOnce("Reading mission player state failed.", exception);
                return null;
            }
        }

        /// <summary>Every target as it stands now, nearest first.</summary>
        /// <param name="sourceOf">Where to note which source had each target, for a look whose things are found again.</param>
        private List<NavTarget> QueryTargets(NavPlayerState player, Dictionary<string, int>? sourceOf = null)
        {
            var collected = new List<NavTarget>();
            for (int source = 0; source < _sources.Count; source++)
            {
                int before = collected.Count;
                try
                {
                    _sources[source].Collect(collected);
                }
                catch (Exception exception)
                {
                    _log.Error($"Nav target source {_sources[source].GetType().Name} failed.", exception);
                }

                for (int target = before; sourceOf != null && target < collected.Count; target++)
                {
                    sourceOf[collected[target].Id] = source;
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
