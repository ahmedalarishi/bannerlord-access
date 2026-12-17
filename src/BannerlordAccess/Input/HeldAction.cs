using System;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// An action that goes on while its key is held (round 149). The press is its first step.
    /// Half a second later comes the next, and then one every tenth of a second, until the key
    /// is let go, another key takes its place, or a step says that there is nothing further.
    /// One step a frame at the most: a frame that took long is no burst of them.
    /// </summary>
    internal sealed class HeldAction
    {
        /// <summary>How long a key is held before the first step further. A press that takes its time is still one step.</summary>
        internal const float FirstWaitSeconds = 0.5f;

        internal const float StepSeconds = 0.1f;

        private readonly KeyReader _keys;
        private readonly Action<bool>? _whenOver;
        private KeyAction? _action;

        /// <summary>One more step; null once there was nothing further.</summary>
        private Func<bool>? _step;

        private float _untilTheNext;
        private bool _wentOn;

        /// <param name="keys">How the mod asks for a key.</param>
        /// <param name="whenOver">
        /// Told once when it is over. True: the key came up after it had gone on, and what it came
        /// to can be read. False: there is nothing to read, since it was a press and no more, or
        /// another key has taken its place.
        /// </param>
        internal HeldAction(KeyReader keys, Action<bool>? whenOver)
        {
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _whenOver = whenOver;
        }

        /// <summary>The action's key went down, and its first step is done with the press.</summary>
        internal void Begin(KeyAction action, Func<bool> step)
        {
            _action = action;
            _step = step;
            _untilTheNext = FirstWaitSeconds;
            _wentOn = false;
        }

        /// <summary>Another key takes its place, as the last key that went down is the one that Windows repeats.</summary>
        internal void GiveWay() => End(toRead: false);

        internal void Tick(float dt)
        {
            if (_action == null)
            {
                return;
            }

            if (!_keys.IsHeld(_action))
            {
                End(toRead: _wentOn);
                return;
            }

            _untilTheNext -= dt;
            if (_step == null || _untilTheNext > 0f)
            {
                return;
            }

            _untilTheNext += StepSeconds;
            if (_untilTheNext <= 0f)
            {
                _untilTheNext = StepSeconds;
            }

            if (_step())
            {
                _wentOn = true;
            }
            else
            {
                _step = null;
            }
        }

        private void End(bool toRead)
        {
            if (_action != null)
            {
                _action = null;
                _step = null;
                _whenOver?.Invoke(toRead);
            }
        }
    }
}
