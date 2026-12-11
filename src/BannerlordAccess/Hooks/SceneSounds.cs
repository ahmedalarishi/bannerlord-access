using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// The two sound systems of a scene, fed from the game each frame: the path beacon,
    /// which leads to the tracked target, and the sweep, which plays what is around the
    /// player. What they sound and when is decided under Audio; this part reads the scene
    /// for them through the navigator. A part of the scene's behavior, which hands it the
    /// keys and the frame; cut from it whole in round 135.
    /// </summary>
    internal sealed class SceneSounds
    {
        private readonly Func<Mission> _mission;
        private readonly LogService _log;
        private readonly IClock _clock;
        private readonly Func<bool> _narrationContextActive;
        private readonly SceneNavigation _navigation;

        // The path beacon (round 108): one for the whole game, handed to each mission.
        private readonly PathBeacon? _beacon;
        private readonly Func<BeaconPoint?> _readBeaconCourse;
        private readonly CostMeter _courseCost = new CostMeter();
        private DateTime _courseCostLoggedAt;
        private static readonly TimeSpan CourseCostLogEvery = TimeSpan.FromMinutes(1);

        // The sweep (round 111): one for the whole game, handed to each mission.
        private readonly SurroundSweep? _sweep;
        private readonly Func<SweepScene?> _readEverythingAround;
        private readonly Func<SweepScene?> _readEnemiesAround;
        private readonly Func<string, SweepSighting?> _readSweepThing;

        /// <param name="mission">The scene's mission, as the behavior has it at the moment of asking.</param>
        /// <param name="log">The mod's log.</param>
        /// <param name="clock">The mod's one clock.</param>
        /// <param name="narrationContextActive">True while one of the game's screens has the keys.</param>
        /// <param name="navigation">The scene's navigation, whose navigator reads the scene for both systems.</param>
        /// <param name="beacon">The path beacon, or none.</param>
        /// <param name="sweep">The sweep of what is around the player, or none.</param>
        internal SceneSounds(
            Func<Mission> mission, LogService log, IClock clock, Func<bool> narrationContextActive, SceneNavigation navigation,
            PathBeacon? beacon, SurroundSweep? sweep)
        {
            _mission = mission ?? throw new ArgumentNullException(nameof(mission));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _narrationContextActive = narrationContextActive ?? throw new ArgumentNullException(nameof(narrationContextActive));
            _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
            _courseCostLoggedAt = clock.UtcNow;
            _sweep = sweep;
            _readEverythingAround = () => ReadSweepScene(null);
            _readEnemiesAround = () => ReadSweepScene(NavTargetCategories.Hostile);
            _readSweepThing = ReadSweepThing;
            _beacon = beacon;
            _readBeaconCourse = ReadBeaconCourse;
        }

        /// <summary>Whether the path beacon sounds: the tracking key's answer depends on it.</summary>
        internal bool BeaconIsOn => _beacon?.IsOn == true;

        private Mission Mission => _mission();

        /// <summary>One frame of the scene, with the player alive: both systems' frames.</summary>
        internal void Tick(MissionNavigator navigator)
        {
            // The sweep before the beacon: on the frame a sweep begins, it has the
            // stage already when the beacon asks whether it may sound.
            TickSweep();
            TickBeacon(navigator);
        }

        /// <summary>The player is down: both systems fall silent.</summary>
        internal void Silence()
        {
            _beacon?.Silence();
            _sweep?.Stop();
        }

        /// <summary>The scene ends: both systems fall silent, and what the course reads cost goes into the log.</summary>
        internal void End()
        {
            Silence();
            LogCourseCost();
        }

        internal void ToggleBeacon()
        {
            _beacon?.Toggle(tracking: _navigation.Navigator?.TrackedId != null);
        }

        internal void Sweep(bool enemiesOnly)
        {
            _sweep?.Start(enemiesOnly ? _readEnemiesAround : _readEverythingAround, _readSweepThing);
        }

        /// <summary>
        /// The path beacon's frame (round 108). It sounds only with a target chosen, the
        /// keys in the scene's hands and no conversation under way; a paused game does not
        /// come here at all (the mission does not tick while the engine is paused), so it
        /// is silent then by itself. The pose is read every frame; the course is read
        /// when the beacon asks for it.
        /// </summary>
        private void TickBeacon(MissionNavigator navigator)
        {
            PathBeacon? beacon = _beacon;
            if (beacon == null || !beacon.IsOn)
            {
                return;
            }

            // On from the settings: the sound output is opened here, where it is first needed.
            beacon.EnsureOutput();

            // It leads to the tracked target and to nothing else (round 109).
            string? target = navigator.TrackedId;
            NavPlayerState? pose = target == null ? null : SceneNavigation.ReadPlayerState();
            if (pose == null || _narrationContextActive() || Mission?.Mode == MissionMode.Conversation)
            {
                beacon.Silence();
                return;
            }

            NavPlayerState player = pose.Value;
            beacon.Tick(target!, player.X, player.Y, player.Z, player.HeadingX, player.HeadingY, _readBeaconCourse);

            if (_clock.UtcNow - _courseCostLoggedAt >= CourseCostLogEvery)
            {
                LogCourseCost();
            }
        }

        /// <summary>
        /// The sweep's frame (round 111, step 3 of the sound engine). A sweep plays with
        /// the keys in the scene's hands and no conversation under way; anything else
        /// ends it without a word. A paused game does not come here at all, and a sweep
        /// that was under way then drops itself when the game comes back.
        /// </summary>
        private void TickSweep()
        {
            SurroundSweep? sweep = _sweep;
            if (sweep == null || !sweep.IsRunning)
            {
                return;
            }

            if (_narrationContextActive() || Mission?.Mode == MissionMode.Conversation)
            {
                sweep.Stop();
                return;
            }

            sweep.Tick();
        }

        /// <summary>
        /// What is around the player, for a sweep that begins, as the navigator reads it
        /// now: everything, or the things of one category. With nothing to offer the
        /// navigator has said why.
        /// </summary>
        private SweepScene? ReadSweepScene(string? category)
        {
            MissionNavigator? navigator = _navigation.Navigator;
            if (navigator == null || !navigator.TryReadSurroundings(category, out NavSurroundings around))
            {
                return null;
            }

            var things = new List<SweepThing>(around.Things.Count);
            foreach (NavTarget thing in around.Things)
            {
                things.Add(ForTheSweep(thing));
            }

            return new SweepScene(category, ListenerOf(around.Player), things);
        }

        /// <summary>A target as the sweep takes it: which one it is, what kind, and where.</summary>
        private static SweepThing ForTheSweep(NavTarget target)
        {
            return new SweepThing(target.Id, SweepKind.Of(target.Category), target.X, target.Y, target.Z);
        }

        /// <summary>One thing of a sweep as it stands at the moment its sound is due, or null when it has left.</summary>
        private SweepSighting? ReadSweepThing(string id)
        {
            MissionNavigator? navigator = _navigation.Navigator;
            if (navigator == null || !navigator.TryReadThing(id, out NavPlayerState player, out NavTarget thing))
            {
                return null;
            }

            return new SweepSighting(ListenerOf(player), ForTheSweep(thing));
        }

        /// <summary>The player as the mod's sounds hear for them: where they stand, and where their movement goes (a rider's horse).</summary>
        private static ListenerPose ListenerOf(in NavPlayerState player)
        {
            return new ListenerPose(player.X, player.Y, player.Z, player.HeadingX, player.HeadingY);
        }

        /// <summary>
        /// Where the next stretch of the path leads, for the beacon: the navigator's
        /// course, read live. Nothing to point at once the target is reached, or gone.
        /// What the read costs is measured, for the log.
        /// </summary>
        private BeaconPoint? ReadBeaconCourse()
        {
            long started = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                MissionNavigator? navigator = _navigation.Navigator;
                if (navigator == null || !navigator.TryReadCourse(out NavCourse course) || course.Arrived)
                {
                    return null;
                }

                return new BeaconPoint(course.X, course.Y, course.Z, course.IsLastStretch);
            }
            finally
            {
                _courseCost.Add(System.Diagnostics.Stopwatch.GetTimestamp() - started);
            }
        }

        /// <summary>What the beacon's reads of the course cost since the last line: the numbers the plan asks for.</summary>
        private void LogCourseCost()
        {
            _courseCostLoggedAt = _clock.UtcNow;
            string? summary = _courseCost.TakeSummary("Path beacon course reads in the last minute or less");
            if (summary != null)
            {
                _log.Debug(summary);
            }
        }
    }
}
