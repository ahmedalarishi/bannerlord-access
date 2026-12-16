using System;
using System.Collections;
using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// What the actions of a key table do, in the order in which the table looks at them
    /// (round 146). One of them acts in a frame, the first that was pressed. So a table
    /// declares its keys in one list, and a new one is a line in it.
    /// </summary>
    internal sealed class FirstPressed : IEnumerable
    {
        private readonly KeyReader _keys;
        private readonly List<(KeyAction Action, Action<int> Act)> _list = new List<(KeyAction, Action<int>)>();

        internal FirstPressed(KeyReader keys)
        {
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
        }

        internal void Add(KeyAction action, Action act) => Add(action, _ => act());

        /// <param name="act">Told which of the action's keys it was, counted from 0: for an action whose keys count, such as the answers 1 to 9.</param>
        internal void Add(KeyAction action, Action<int> act) => _list.Add((action, act));

        /// <summary>Lets the first of the list that was pressed in this frame act, and says whether one was.</summary>
        internal bool Act()
        {
            for (int index = 0; index < _list.Count; index++)
            {
                int key = _keys.WhichWentDown(_list[index].Action);
                if (key >= 0)
                {
                    _list[index].Act(key);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Needed for a table to write its list in braces; nothing walks it.</summary>
        IEnumerator IEnumerable.GetEnumerator() => _list.GetEnumerator();
    }
}
