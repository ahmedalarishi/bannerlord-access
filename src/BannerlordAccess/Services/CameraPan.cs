using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The map's camera, frame by frame: when the player looks at the ground under it, and when the
    /// line about that point is due. A camera that follows the party moves with every step, so it is
    /// no pan.
    ///
    /// A pan is the key that is held, not the camera's way. By the owner's word nothing is said while
    /// it is held, and the line comes at once as it is let go (round 162). The way cannot tell that:
    /// at the map's edge the camera trembles or stands while the key is down, and in the middle of a
    /// pan it stands while the game saves.
    ///
    /// What moves with no such key, as a camera that was zoomed, is read once it has come to rest.
    /// Where the game sends its camera to a point, that point is read at once.
    ///
    /// A key that answers before a line that is due takes its place: the line had come 0.26 seconds
    /// into Period's answer and cut it off (found in round 146, mended in round 158). That holds for
    /// the keys that say where something is. Any other, such as the one for the date, says nothing of
    /// the point: the line comes all the same, and waits for an answer that has hardly begun.
    /// </summary>
    public sealed class CameraPan
    {
        /// <summary>How long a camera that moved with no key of the pan's must stand still before the point is read.</summary>
        public const float RestSecondsBeforeReading = 0.35f;

        /// <summary>
        /// A camera slower than this, in map units a second, stands still. What eases to its rest has
        /// an eighth of a unit left to go then (MapCameraView, read from the game's code, v1.5.7).
        /// </summary>
        public const float StillBelow = 1f;

        /// <summary>
        /// How long the old move goes on after an answer: in seconds of the key that is still held, and
        /// for a camera that moves by itself in seconds of the speed it has. One that was zoomed eases
        /// on by an eighth of a second's worth (MapCameraView.GetMapCameraInput, read from the game's
        /// code, v1.5.7). It is not quite even over the ground, so twice that is allowed.
        /// </summary>
        public const float EasingSeconds = 0.25f;

        /// <summary>
        /// An answer to another key that is younger than this has hardly begun: the line that comes as
        /// the pan's key is let go waits for it. It is as long as an answer about a place keeps that
        /// line away, so that "just before you let go" is one and the same for the player.
        /// </summary>
        private const float HardlyBegunSeconds = EasingSeconds;

        /// <summary>The game sends its camera to one point and leaves it there, so what is nearer than this is the same point.</summary>
        private const float SamePointWithin = 0.1f;

        private MapCameraPoint? _last;
        private MapCameraPoint? _goal;
        private bool _wasHeld;
        private bool _isLineDue;
        private float _heldOn;
        private float _restSeconds;
        private float _speed;
        private float _easing;

        /// <summary>Since another key was answered while the pan's was held, in seconds; endless where none was.</summary>
        private float _sinceAnotherAnswer;

        /// <summary>What a frame of the camera means for the player.</summary>
        public enum Step
        {
            /// <summary>It stands still, follows the party, or goes on for a moment after a key has answered.</summary>
            Nothing,

            /// <summary>It is moved over the ground: that is what the player looks at.</summary>
            Moves,

            /// <summary>The pan's key was let go: the line about the point is due, as the answer to that.</summary>
            LetGo,

            /// <summary>The same, a moment after another key was answered: the line is due behind that answer.</summary>
            LetGoBehindAnAnswer,

            /// <summary>It has come to rest after a move with no key of the pan's: the line is due, and answers no key.</summary>
            Rests,

            /// <summary>The game has just sent it to another point: that one is what the player looks at, and its line is due.</summary>
            Sent,
        }

        /// <summary>
        /// The camera is not the player's now: the next frame begins anew. Where the game had sent it
        /// stays known. It is there still when a menu or a list over the map is gone again, and was read
        /// before.
        /// </summary>
        public void Forget()
        {
            _last = null;
            _wasHeld = false;
            Settle();
        }

        /// <summary>
        /// The map is gone, with a screen in its place. As it comes back the game turns its camera to
        /// the party (MapScreen.OnActivate, read from the game's code, v1.5.7), so one that is sent
        /// then was sent anew, be it to the same point.
        /// </summary>
        public void TheMapIsGone()
        {
            Forget();
            _goal = null;
        }

        /// <summary>A key has answered: the line that was due goes, and for a moment what goes on is the old move and no new one.</summary>
        public void Answered()
        {
            _isLineDue = false;
            _heldOn = EasingSeconds;
            _easing = _speed * EasingSeconds;
        }

        /// <summary>The player has just been told of the point that the game sends its camera to.</summary>
        public void IsTold(MapCameraPoint goal)
        {
            Settle();
            _goal = goal;
        }

        /// <param name="isHeld">Whether a key is down that the game pans with.</param>
        /// <param name="anotherKeyAnswered">Whether a key that says nothing of the point was answered since the last frame.</param>
        public Step Watch(MapCameraPoint point, bool isHeld, bool anotherKeyAnswered, float dt)
        {
            float moved = _last is MapCameraPoint last ? Distance(last, point) : 0f;
            bool wasHeld = _wasHeld;
            _wasHeld = isHeld;

            // What was said before the key went down is over for the player, who pressed on.
            _sinceAnotherAnswer = anotherKeyAnswered ? 0f : isHeld && !wasHeld ? float.MaxValue : _sinceAnotherAnswer + dt;
            if (point.IsSent)
            {
                // Where it goes, and not where it is: no way of the camera's is measured from there.
                _last = null;
                return GoTo(point);
            }

            _last = point;
            _goal = null;
            if (point.IsLockedToParty)
            {
                Settle();
                return Step.Nothing;
            }

            _speed = dt > 0f ? moved / dt : 0f;
            if (isHeld)
            {
                return Hold(isNew: !wasHeld, dt);
            }

            return wasHeld ? LetGo() : moved > StillBelow * dt ? Drift(moved) : Rest(dt);
        }

        private Step GoTo(MapCameraPoint goal)
        {
            bool isKnown = _goal is MapCameraPoint known && Distance(known, goal) < SamePointWithin;
            IsTold(goal);
            return isKnown ? Step.Nothing : Step.Sent;
        }

        private Step Hold(bool isNew, float dt)
        {
            if (!isNew && _heldOn > 0f)
            {
                _heldOn -= dt;
                return Step.Nothing;
            }

            _heldOn = 0f;
            _isLineDue = true;
            return Step.Moves;
        }

        private Step LetGo()
        {
            bool isDue = _isLineDue;
            Answered();
            return !isDue ? Step.Nothing
                : _sinceAnotherAnswer < HardlyBegunSeconds ? Step.LetGoBehindAnAnswer : Step.LetGo;
        }

        private Step Drift(float moved)
        {
            _restSeconds = 0f;
            if (moved <= _easing)
            {
                _easing -= moved;
                return Step.Nothing;
            }

            _easing = 0f;
            _isLineDue = true;
            return Step.Moves;
        }

        private Step Rest(float dt)
        {
            _easing = 0f;
            _restSeconds += dt;
            if (!_isLineDue || _restSeconds < RestSecondsBeforeReading)
            {
                return Step.Nothing;
            }

            _isLineDue = false;
            return Step.Rests;
        }

        private void Settle()
        {
            _isLineDue = false;
            _heldOn = 0f;
            _speed = 0f;
            _easing = 0f;
        }

        private static float Distance(MapCameraPoint from, MapCameraPoint to)
        {
            float dx = to.X - from.X;
            float dy = to.Y - from.Y;
            return (float)Math.Sqrt((double)dx * dx + (double)dy * dy);
        }
    }
}
