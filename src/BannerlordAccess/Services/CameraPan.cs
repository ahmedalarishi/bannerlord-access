using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The map's camera as the player pans it, frame by frame: when it moves over the ground, and
    /// when it has come to rest and the line about the point is due. A camera that follows the
    /// party moves with every step, so it is no pan. A key that answers before that line takes its
    /// place: the line had come 0.26 seconds into Period's answer and cut it off (found in round
    /// 146, mended in round 158).
    /// </summary>
    public sealed class CameraPan
    {
        /// <summary>How long the camera must stand still after a pan before the point is read.</summary>
        public const float RestSecondsBeforeReading = 0.35f;

        /// <summary>Camera movement smaller than this, in map units, counts as standing still.</summary>
        public const float StillEpsilon = 0.05f;

        /// <summary>
        /// How far a moving camera goes by itself once nothing drives it any more, as seconds of the
        /// speed it has. A pan by keys stops with the key. A camera that was zoomed eases on, by an
        /// eighth of a second's worth (MapCameraView.GetMapCameraInput, read from the game's code,
        /// v1.5.7). It is not quite even over the ground, so twice that is allowed.
        /// </summary>
        public const float EasingSeconds = 0.25f;

        private MapCameraPoint? _last;
        private float _restSeconds;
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

        /// <summary>A key has answered: the line that was due goes, and what the camera still eases is no new pan.</summary>
        public void Answered()
        {
            IsLineDue = false;
            _easing = _speed * EasingSeconds;
        }

        public Step Watch(MapCameraPoint point, float dt)
        {
            MapCameraPoint? last = _last;
            _last = point;
            if (last == null || point.IsLockedToParty)
            {
                Settle();
                return Step.Nothing;
            }

            float dx = point.X - last.Value.X;
            float dy = point.Y - last.Value.Y;
            var moved = (float)Math.Sqrt((double)dx * dx + (double)dy * dy);
            return moved > StillEpsilon ? Move(moved, dt) : Rest(dt);
        }

        private Step Move(float moved, float dt)
        {
            _speed = dt > 0f ? moved / dt : 0f;
            if (moved <= _easing)
            {
                _easing -= moved;
                return Step.Nothing;
            }

            _easing = 0f;
            _restSeconds = 0f;
            IsLineDue = true;
            return Step.Moves;
        }

        private Step Rest(float dt)
        {
            _speed = 0f;
            _easing = 0f;
            if (!IsLineDue)
            {
                return Step.Nothing;
            }

            _restSeconds += dt;
            if (_restSeconds < RestSecondsBeforeReading)
            {
                return Step.Nothing;
            }

            IsLineDue = false;
            return Step.Rests;
        }

        private void Settle()
        {
            IsLineDue = false;
            _speed = 0f;
            _easing = 0f;
        }
    }
}
