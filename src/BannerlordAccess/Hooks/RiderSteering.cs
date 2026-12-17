using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// The game-facing half of turning a ridden horse onto the path (round 107). The
    /// decision is Services/MountSteering; this sets the rider's turn exactly as the turn
    /// key does.
    ///
    /// What the key does (MissionMainAgentController, v1.5.7, decompiled): for a mounted
    /// player it raises the turn flag on the rider (MovementControlFlag.TurnRight or
    /// TurnLeft) and writes the key's value into the rider's movement input vector; the
    /// engine turns the horse from there, at the horse's own rate. The controller builds
    /// both afresh on every tick, so they are set here after it has run, from the same
    /// postfix the combat keys use, and only for the frames the turn lasts. Nothing is
    /// written to the horse: no heading is set, no position, no speed.
    ///
    /// One belongs to each scene, made by the mod's behavior in it (round 132; static before,
    /// because the patch is). The behavior starts a turn on the path key and speaks what the
    /// turn says; the patch finds it through the game's scene.
    /// </summary>
    internal sealed class RiderSteering
    {
        private const Agent.MovementControlFlag TurnFlags =
            Agent.MovementControlFlag.TurnLeft | Agent.MovementControlFlag.TurnRight;

        private readonly MountSteering _session = new MountSteering();
        private readonly LogService _log;
        private readonly IClock _clock;
        private string? _say;

        public RiderSteering(LogService log, IClock clock)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        /// <summary>Asks for the ridden horse to be turned toward a direction on the ground. False when it heads there already, and when the player is on foot.</summary>
        public bool Begin(float towardX, float towardY)
        {
            Agent? rider = Agent.Main;
            if (rider == null || !rider.IsActive() || rider.MountAgent == null)
            {
                _session.Cancel();
                return false;
            }

            Vec2 heading = rider.MountAgent.GetMovementDirection();
            bool turning = _session.Begin(towardX, towardY, heading.x, heading.y, _clock.UtcNow);
            _log.Debug($"{(turning ? "Turning the horse toward" : "The horse heads already toward")} ({towardX:F2}, {towardY:F2}).");
            return turning;
        }

        /// <summary>Every frame, after the game has built the rider's input: holds the turn while one is under way.</summary>
        public void Apply(Agent rider)
        {
            if (!_session.Active)
            {
                return;
            }

            Agent? mount = rider.MountAgent;
            Vec2 heading = mount != null ? mount.GetMovementDirection() : Vec2.Zero;
            bool riderSteers = (rider.MovementFlags & TurnFlags) != Agent.MovementControlFlag.None;
            MountSteering.Steer steer = _session.Tick(mount != null, riderSteers, heading.x, heading.y, _clock.UtcNow, out string? say);
            if (say != null)
            {
                _say = say;
                _log.Debug("Horse turn ended: " + say);
            }
            else if (!_session.Active)
            {
                _log.Debug(riderSteers ? "Horse turn ended: the rider steers." : "Horse turn ended: off the horse.");
            }

            if (steer == MountSteering.Steer.None)
            {
                return;
            }

            bool right = steer == MountSteering.Steer.Right;
            rider.MovementFlags |= right ? Agent.MovementControlFlag.TurnRight : Agent.MovementControlFlag.TurnLeft;
            Vec2 input = rider.MovementInputVector;
            rider.MovementInputVector = new Vec2(right ? 1f : -1f, input.y);
        }

        /// <summary>
        /// After a turn that ended on course, once: where the turn led, for the view to be
        /// put there (round 108; the reason is on <see cref="MountSteering.TakeViewDirection"/>).
        /// </summary>
        public bool TakeViewDirection(out float x, out float y) => _session.TakeViewDirection(out x, out y);

        /// <summary>What the turn has to say since the last call, once.</summary>
        public string? TakeSpeech()
        {
            string? say = _say;
            _say = null;
            return say;
        }

        /// <summary>Ends whatever is under way, without a word: a screen took the keys, or the mission is over.</summary>
        public void Reset()
        {
            _session.Cancel();
            _say = null;
        }
    }
}
