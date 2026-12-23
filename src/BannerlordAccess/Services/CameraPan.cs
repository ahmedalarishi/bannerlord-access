using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The map's camera as the player pans it, frame by frame: when it moves over the ground, and
    /// when the pan has ended and the line about the point is due. By the owner's word that is at
    /// once, as the key is let go (round 162). A camera that follows the party moves with every
    /// step, so it is no pan. A key that answers before that line takes its place: the line had come
    /// 0.26 seconds into Period's answer and cut it off (found in round 146, mended in round 158).
    ///
    /// The game sends its camera to a place too, as with its click on a notice (round 162). That
    /// ends in the same line, and once a key has answered on the way, the rest of it is no new pan.
    /// </summary>
    public sealed class CameraPan
    {
        /// <summary>
        /// A camera slower than this, in map units a second, stands still. A pan by keys has 8.2 at
        /// the closest view and more farther away, and stops with its key; what eases to its rest
        /// has an eighth of a unit left to go (MapCameraView, read from the game's code, v1.5.7).
        /// </summary>
        public const float StillBelow = 1f;

        /// <summary>
        /// How far a moving camera goes by itself once nothing drives it any more, as seconds of the
        /// speed it has. A pan by keys stops with the key. A camera that was zoomed eases on, by an
        /// eighth of a second's worth (MapCameraView.GetMapCameraInput, read from the game's code,
        /// v1.5.7). It is not quite even over the ground, so twice that is allowed.
        /// </summary>
        public const float EasingSeconds = 0.25f;

        private MapCameraPoint? _last;
        private bool _stoodStill;
        private bool _isFlightAnswered;
        private float _speed;
        private float _easing;

        /// <summary>What a frame of the camera means for the player.</summary>
        public enum Step
        {
            /// <summary>It stands still, follows the party, or eases to its rest after a key has answered.</summary>
            Nothing,

            /// <summary>It is panned over the ground.</summary>
            Moves,

            /// <summary>It has come to rest: the line about the point is due, once.</summary>
            Rests,
        }

        /// <summary>The camera was panned, and the line about the point is still to come.</summary>
        public bool IsLineDue { get; private set; }

        /// <summary>The camera is not the player's now, or there is none: the next frame begins anew.</summary>
        public void Forget()
        {
            _last = null;
            Settle();
        }

        /// <summary>A key has answered: the line that was due goes, and what the camera still eases or flies is no new pan.</summary>
        public void Answered()
        {
            IsLineDue = false;
            _isFlightAnswered = _last?.Flight > MapCameraFlight.None;
            _easing = _isFlightAnswered ? 0f : _speed * EasingSeconds;
        }

        /// <summary>The game has just sent its camera to a place: the line about it is due, also where the camera is there already.</summary>
        public void IsSent()
        {
            Settle();
            _stoodStill = false;
            IsLineDue = true;
        }

        public Step Watch(MapCameraPoint point, float dt)
        {
            MapCameraPoint? last = _last;
            _last = point;
            if (point.IsLockedToParty)
            {
                Settle();
                return Step.Nothing;
            }

            if (last == null)
            {
                return Step.Nothing;
            }

            float dx = point.X - last.Value.X;
            float dy = point.Y - last.Value.Y;
            var moved = (float)Math.Sqrt((double)dx * dx + (double)dy * dy);
            return moved > StillBelow * dt ? Move(moved, dt, point.Flight) : Stand(point.Flight);
        }

        private Step Move(float moved, float dt, MapCameraFlight flight)
        {
            _stoodStill = false;
            _speed = dt > 0f ? moved / dt : 0f;
            if (_isFlightAnswered && flight != MapCameraFlight.None)
            {
                return Step.Nothing;
            }

            if (moved <= _easing)
            {
                _easing -= moved;
                return Step.Nothing;
            }

            _easing = 0f;
            IsLineDue = true;
            return Step.Moves;
        }

        /// <summary>
        /// The camera stands still. One such frame may be a stutter: the game moves the camera in a
        /// call of its own, so the way of a short frame can stand against the time of a long one.
        /// The second in a row is the end of the pan. A camera that the game has sent somewhere, and
        /// that is not there, is still to set off.
        /// </summary>
        private Step Stand(MapCameraFlight flight)
        {
            if (flight == MapCameraFlight.OnItsWay)
            {
                return Step.Nothing;
            }

            if (!_stoodStill)
            {
                _stoodStill = true;
                return Step.Nothing;
            }

            bool isDue = IsLineDue;
            Settle();
            return isDue ? Step.Rests : Step.Nothing;
        }

        private void Settle()
        {
            IsLineDue = false;
            _isFlightAnswered = false;
            _speed = 0f;
            _easing = 0f;
        }
    }
}
