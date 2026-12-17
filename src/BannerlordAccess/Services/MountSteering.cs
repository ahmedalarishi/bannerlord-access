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

        /// <summary>What a turn says when the horse faces where it was asked to.</summary>
        public const string OnCourse = "Horse on course.";

        public enum Steer
        {
            None,
            Left,
            Right,
        }

        private float _towardX;
        private float _towardY;
        private DateTime _since;
        private bool _viewWaits;

        public bool Active { get; private set; }

        /// <summary>
        /// Asks for a turn toward a direction on the ground (east, north). A direction of no length
        /// is no turn, and neither is one the horse heads in already.
        /// </summary>
        /// <param name="headingX">Where the mount is heading: east part.</param>
        /// <param name="headingY">Where the mount is heading: north part.</param>
        /// <returns>True when there is something to turn, and the turn has begun.</returns>
        public bool Begin(float towardX, float towardY, float headingX, float headingY, DateTime now)
        {
            _viewWaits = false;
            double length = Math.Sqrt((double)towardX * towardX + (double)towardY * towardY);
            if (!(length > 0.001))
            {
                Active = false;
                return false;
            }

            _towardX = (float)(towardX / length);
            _towardY = (float)(towardY / length);
            _since = now;
            Active = Math.Abs(DegreesToGo(headingX, headingY)) > DoneWithinDegrees;
            return Active;
        }

        /// <summary>How far the horse has still to turn: positive is to the right of its heading, the measure the spoken directions use.</summary>
        private double DegreesToGo(float headingX, float headingY) =>
            NavBearingComposer.SignedAngleDegrees(headingX, headingY, _towardX, _towardY);

        public void Cancel()
        {
            Active = false;
            _viewWaits = false;
        }

        /// <summary>
        /// After a turn that ended on course, once: the direction the turn led to, for the
        /// view to be put there (round 108). In first person the game carries the view
        /// along with a turning horse (MissionScreen adds the mount's turn to the camera's
        /// bearing while the option "turn camera with horse in first person" applies, its
        /// default with a melee weapon or empty hands; v1.5.7, decompiled). So the view
        /// the path key put on the path has left it again by the time the horse faces
        /// there, and the directions spoken afterwards would count from somewhere else.
        /// </summary>
        public bool TakeViewDirection(out float x, out float y)
        {
            x = _towardX;
            y = _towardY;
            bool waits = _viewWaits;
            _viewWaits = false;
            return waits;
        }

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

            double degrees = DegreesToGo(headingX, headingY);
            if (Math.Abs(degrees) <= DoneWithinDegrees)
            {
                Active = false;
                _viewWaits = true;
                say = OnCourse;
                return Steer.None;
            }

            if (now - _since > GiveUpAfter)
            {
                Active = false;
                say = "The horse has not finished the turn.";
                return Steer.None;
            }

            // The short way around is the sign.
            return degrees > 0 ? Steer.Right : Steer.Left;
        }
    }
}
