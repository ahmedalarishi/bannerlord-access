using System;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Turning a ridden horse onto a direction the way a rider does it (round 107, the
    /// user's ask: a natural turn of the horse in place of the
    /// instant one).
    ///
    /// A rider steers with two keys: while one is held, the game turns the horse, at the
    /// rate the horse and its speed allow. So the natural turn is that key, held for the
    /// rider until the horse faces where the path leads. This class decides, frame by
    /// frame, which way to hold; the game-facing side sets the rider's turn exactly as
    /// the key would (Hooks/RiderSteering). Nothing is set on the horse itself.
    ///
    /// It stays a turn and never becomes riding for the player: one press, one turn, and
    /// then it is over. The rider's own steering ends it at once, without a word. It
    /// gives up after a while, so that a horse that cannot finish the turn (a wall, a
    /// crowd) is not held in it.
    /// </summary>
    internal sealed class MountSteering
    {
        /// <summary>A horse facing within this of the direction is on course.</summary>
        public const float DoneWithinDegrees = 5f;

        /// <summary>How long a turn may take before it is given up.</summary>
        public static readonly TimeSpan GiveUpAfter = TimeSpan.FromSeconds(8);

        public enum Steer
        {
            None,
            Left,
            Right,
        }

        private float _towardX;
        private float _towardY;
        private DateTime _since;

        public bool Active { get; private set; }

        /// <summary>Asks for a turn toward a direction on the ground (east, north). A direction of no length is no turn.</summary>
        public void Begin(float towardX, float towardY, DateTime now)
        {
            double length = Math.Sqrt((double)towardX * towardX + (double)towardY * towardY);
            if (!(length > 0.001))
            {
                Active = false;
                return;
            }

            _towardX = (float)(towardX / length);
            _towardY = (float)(towardY / length);
            _since = now;
            Active = true;
        }

        public void Cancel() => Active = false;

        /// <summary>
        /// One frame of the game: which way to hold the turn for the rider, if any, and
        /// what to say when the turn has just ended (null: nothing).
        /// </summary>
        /// <param name="mounted">Whether the player sits on a mount right now.</param>
        /// <param name="riderSteers">Whether the player holds a turn key of their own this frame.</param>
        /// <param name="headingX">Where the mount is heading: east part.</param>
        /// <param name="headingY">Where the mount is heading: north part.</param>
        public Steer Tick(bool mounted, bool riderSteers, float headingX, float headingY, DateTime now, out string? say)
        {
            say = null;
            if (!Active)
            {
                return Steer.None;
            }

            if (!mounted || riderSteers)
            {
                Active = false;
                return Steer.None;
            }

            double degrees = NavBearingComposer.SignedAngleDegrees(headingX, headingY, _towardX, _towardY);
            if (Math.Abs(degrees) <= DoneWithinDegrees)
            {
                Active = false;
                say = "Horse on course.";
                return Steer.None;
            }

            if (now - _since > GiveUpAfter)
            {
                Active = false;
                say = "The horse has not finished the turn.";
                return Steer.None;
            }

            // Positive is to the right of the heading (the same measure the spoken
            // directions use); the short way around is its sign.
            return degrees > 0 ? Steer.Right : Steer.Left;
        }
    }
}
