using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// The navigation of a scene: the navigator and the sources of its targets, the check
    /// for arrival, the hint of its keys once, the player's pose as it reads it, and the
    /// path key's turn of a ridden horse. A part of the scene's behavior, which hands it
    /// the keys and the frame; cut from it whole in round 135.
    /// </summary>
    internal sealed class SceneNavigation
    {
        private const float ArrivalCheckIntervalSeconds = 0.5f;
        private const float HintWindowSeconds = 5f;

        private readonly Func<Mission> _mission;
        private readonly IScreenReaderService _screenReader;
        private readonly LogService _log;
        private readonly NarrationCoordinator? _coordinator;
        private readonly SceneCamera _camera;
        private readonly Func<bool> _narrationContextActive;

        private MissionNavigator? _navigator;
        private float _arrivalTimer;
        private float _hintElapsed;
        private bool _hintDone;

        /// <param name="mission">The scene's mission, as the behavior has it at the moment of asking.</param>
        /// <param name="screenReader">The one way to speech.</param>
        /// <param name="log">The mod's log.</param>
        /// <param name="clock">The mod's one clock.</param>
        /// <param name="coordinator">The narration of the game's screens: the quest markers are read from one of them.</param>
        /// <param name="camera">The scene's camera, which turns the player to where the navigator says.</param>
        /// <param name="narrationContextActive">True while one of the game's screens has the keys.</param>
        /// <param name="forOneTalk">The scene is there for one talk only (TalkScene): nobody walks in it, and the hint of its keys is not said.</param>
        internal SceneNavigation(
            Func<Mission> mission, IScreenReaderService screenReader, LogService log, IClock clock,
            NarrationCoordinator? coordinator, SceneCamera camera, Func<bool> narrationContextActive, bool forOneTalk)
        {
            _hintDone = forOneTalk;
            _mission = mission ?? throw new ArgumentNullException(nameof(mission));
            _screenReader = screenReader ?? throw new ArgumentNullException(nameof(screenReader));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _coordinator = coordinator;
            _camera = camera ?? throw new ArgumentNullException(nameof(camera));
            _narrationContextActive = narrationContextActive ?? throw new ArgumentNullException(nameof(narrationContextActive));
            Steering = new RiderSteering(log, clock);
        }

        /// <summary>The path key's turn of a ridden horse in this scene; the combat patch holds it on every frame.</summary>
        internal RiderSteering Steering { get; }

        /// <summary>The navigator, once it is made; none before.</summary>
        internal MissionNavigator? Navigator => _navigator;

        private Mission Mission => _mission();

        /// <summary>One frame of the scene, with the player alive: every half second, whether the player has arrived.</summary>
        internal void CheckArrival(float dt, MissionNavigator navigator)
        {
            _arrivalTimer += dt;
            if (_arrivalTimer >= ArrivalCheckIntervalSeconds)
            {
                _arrivalTimer = 0f;
                navigator.Tick();
            }
        }

        /// <summary>
        /// Half the width of the body that walks, the horse's for a rider, as the game
        /// passes it when it asks for a person's path (StandingPoint, UsableMachine; v1.5.7).
        /// </summary>
        private static float WalkingBodyRadius()
        {
            Agent? player = Agent.Main;
            return (player?.MountAgent ?? player)?.Monster.BodyCapsuleRadius ?? 0f;
        }

        /// <summary>
        /// Where the body that walks is, as the game keeps it for its own questions for a
        /// way (Agent.GetWorldPosition, v1.5.7). Only the log's line about a way that was
        /// not found asks it.
        /// </summary>
        private static WorldPosition? WalkingBodysOwnPlace()
        {
            Agent? player = Agent.Main;
            if (player == null || !player.IsActive())
            {
                return null;
            }

            return (player.MountAgent ?? player).GetWorldPosition();
        }

        internal MissionNavigator EnsureNavigator(bool lateInitialization)
        {
            if (_navigator != null)
            {
                return _navigator;
            }

            var paths = new ScenePathSource(() => Mission?.Scene, WalkingBodysOwnPlace);
            _navigator = new MissionNavigator(
                _screenReader,
                ReadPlayerState,
                new IMissionNavTargetSource[]
                {
                    new TrainingFieldNavTargetSource(_log),
                    new PassageNavTargetSource(_log),
                    new ChairNavTargetSource(_log),
                    new ItemNavTargetSource(_log),
                    new CharacterNavTargetSource(_log),
                    new MountNavTargetSource(),
                    new QuestMarkerNavTargetSource(
                        () => _coordinator?.TryGetCompanionViewModel(
                            BannerlordAccess.Narration.KnownScreens.NameMarkerCompanion),
                        _log),
                },
                _log,
                _camera.ApplyFacing,
                paths,
                steerMount: Steering.Begin,
                measureWay: new PathWidthNote(paths, WalkingBodyRadius, _log).Write);
            if (lateInitialization)
            {
                _log.Warn("Mission navigator initialized late: OnBehaviorInitialize was skipped "
                    + "(behavior added outside the init phase).");
            }
            else
            {
                _log.Info("Mission navigator ready.");
            }

            return _navigator;
        }

        internal void AnnounceKeyHintOnce(float dt, MissionNavigator navigator)
        {
            if (_hintDone)
            {
                return;
            }

            // Scene objects can finish initializing slightly after the player spawns;
            // probe for a short window, then stay silent in missions without targets.
            _hintElapsed += dt;
            if (_hintElapsed > HintWindowSeconds)
            {
                _hintDone = true;
                _log.Debug("Nav probe: no targets found within the hint window "
                    + $"(context gate {(_narrationContextActive() ? "closed" : "open")}).");
                return;
            }

            if (navigator.HasTargets)
            {
                _hintDone = true;
                _screenReader.Announce(SceneKeyHint.Line, AnnouncementPriority.High);
            }
        }

        internal static NavPlayerState? ReadPlayerState()
        {
            Agent? agent = Agent.Main;
            if (agent == null || !agent.IsActive())
            {
                return null;
            }

            Vec3 position = agent.Position;
            Vec3 look = agent.LookDirection;
            Vec3 eye = agent.GetEyeGlobalPosition();
            // LookDirection is unit-length; its z is the sine of the aim pitch.
            float clampedZ = SceneCamera.MathClamp(look.z, -1f, 1f);
            float aimPitch = (float)Math.Asin(clampedZ);

            // Where the movement goes (round 108): on a horse, where the horse heads. The
            // view does not have to follow a horse; on foot the look is the heading.
            float headingX = float.NaN;
            float headingY = float.NaN;
            Agent? mount = agent.MountAgent;
            if (mount != null)
            {
                Vec2 heading = mount.GetMovementDirection();
                headingX = heading.x;
                headingY = heading.y;
            }

            return new NavPlayerState(position.x, position.y, position.z, look.x, look.y, eye.z, aimPitch, headingX, headingY);
        }

        /// <summary>What the path key's turn of the ridden horse has to say when it ends ("Horse on course."): round 107.</summary>
        internal void AnnounceHorseTurn()
        {
            // The horse faces where the path leads: the view is put there too (round 108).
            // In first person the game carries the view along with a turning horse, so the
            // view the path key had put on the path has left it by now.
            if (Steering.TakeViewDirection(out float towardX, out float towardY))
            {
                Agent? rider = Agent.Main;
                if (rider != null)
                {
                    Vec3 look = rider.LookDirection;
                    double off = NavBearingComposer.SignedAngleDegrees(look.x, look.y, towardX, towardY);
                    _log.Debug($"After the horse's turn the view was {off:F0} degrees off the path; it is put on it.");
                }

                _camera.ApplyFacing(towardX, towardY, 0f);
            }

            string? say = Steering.TakeSpeech();
            if (say != null)
            {
                _screenReader.Announce(say, AnnouncementPriority.Normal);
            }
        }
    }
}
