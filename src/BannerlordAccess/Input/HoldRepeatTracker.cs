namespace BannerlordAccess.Input
{
    /// <summary>
    /// Tap-or-hold semantics for a repeatable key: a press fires one discrete step
    /// immediately; holding past the delay yields continuous time (for rate-based turning);
    /// releasing signals once (for a final readout announcement). Pure logic, no input APIs.
    /// </summary>
    public sealed class HoldRepeatTracker
    {
        private readonly float _holdDelaySeconds;
        private bool _wasDown;
        private float _heldSeconds;

        public HoldRepeatTracker(float holdDelaySeconds)
        {
            _holdDelaySeconds = holdDelaySeconds;
        }

        public readonly struct Result
        {
            public Result(bool pressedEdge, float continuousSeconds, bool released)
            {
                PressedEdge = pressedEdge;
                ContinuousSeconds = continuousSeconds;
                Released = released;
            }

            /// <summary>True exactly once, on the tick the key went down.</summary>
            public bool PressedEdge { get; }

            /// <summary>Seconds of this tick spent past the hold delay (0 until the delay elapses).</summary>
            public float ContinuousSeconds { get; }

            /// <summary>True exactly once, on the tick the key went up.</summary>
            public bool Released { get; }
        }

        public Result Update(bool isDown, float dt)
        {
            if (!isDown)
            {
                bool released = _wasDown;
                _wasDown = false;
                _heldSeconds = 0f;
                return new Result(pressedEdge: false, continuousSeconds: 0f, released: released);
            }

            if (!_wasDown)
            {
                _wasDown = true;
                _heldSeconds = 0f;
                return new Result(pressedEdge: true, continuousSeconds: 0f, released: false);
            }

            float previousHeld = _heldSeconds;
            _heldSeconds += dt;
            float continuous = _heldSeconds - _holdDelaySeconds;
            if (continuous <= 0f)
            {
                return new Result(pressedEdge: false, continuousSeconds: 0f, released: false);
            }

            float beforeDelay = previousHeld >= _holdDelaySeconds ? 0f : _holdDelaySeconds - previousHeld;
            return new Result(pressedEdge: false, continuousSeconds: dt - beforeDelay, released: false);
        }
    }
}
