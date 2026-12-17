using System;
using System.Collections;
using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// What the actions of a key table do, in the order in which the table looks at them
    /// (round 146). One of them acts in a frame, the first that was pressed. So a table
    /// declares its keys in one list, and a new one is a line in it. An action can go on
    /// while its key is held (round 149, <see cref="HeldAction"/>): its line then says what one
    /// step further is.
    /// </summary>
    internal sealed class FirstPressed : IEnumerable
    {
        private readonly KeyReader _keys;
        private readonly HeldAction _held;
        private readonly List<(KeyAction Action, Action<int> Act, Func<bool>? GoOn)> _list =
            new List<(KeyAction, Action<int>, Func<bool>?)>();

        /// <param name="keys">How the mod asks for a key.</param>
        /// <param name="whenHeldIsOver">Told when a key that goes on is let go or gives way (<see cref="HeldAction"/>).</param>
        internal FirstPressed(KeyReader keys, Action<bool>? whenHeldIsOver = null)
        {
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _held = new HeldAction(keys, whenHeldIsOver);
        }

        internal void Add(KeyAction action, Action act) => Add(action, _ => act());

        /// <param name="act">Told which of the action's keys it was, counted from 0: for an action whose keys count, such as the answers 1 to 9.</param>
        internal void Add(KeyAction action, Action<int> act) => _list.Add((action, act, null));

        /// <param name="goOn">One more step while the key is held; false where there is nothing further.</param>
        internal void Add(KeyAction action, Action act, Func<bool> goOn) => _list.Add((action, _ => act(), goOn));

        /// <summary>Lets the first of the list that was pressed in this frame act, and says whether one was. Where none was, a key that is held goes on.</summary>
        /// <param name="dt">How long the frame took, in seconds: for a list in which an action goes on.</param>
        internal bool Act(float dt = 0f)
        {
            for (int index = 0; index < _list.Count; index++)
            {
                (KeyAction action, Action<int> act, Func<bool>? goOn) = _list[index];
                int key = _keys.WhichWentDown(action);
                if (key >= 0)
                {
                    _held.GiveWay();
                    if (goOn != null)
                    {
                        _held.Begin(action, goOn);
                    }

                    act(key);
                    return true;
                }
            }

            _held.Tick(dt);
            return false;
        }

        /// <summary>A key that the table reads outside of this list went down: what is held goes on no more.</summary>
        internal void GiveWay() => _held.GiveWay();

        /// <summary>Needed for a table to write its list in braces; nothing walks it.</summary>
        IEnumerator IEnumerable.GetEnumerator() => _list.GetEnumerator();
    }
}
