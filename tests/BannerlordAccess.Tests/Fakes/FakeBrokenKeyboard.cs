using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A keyboard that fails whenever it is asked. It stands for the mod's own look at the
    /// keys, beneath the filter, and never for what the game asks.
    /// </summary>
    public sealed class FakeBrokenKeyboard : IInputSource
    {
        /// <summary>What the failure says, so that a test can look for it in the log.</summary>
        public const string Fault = "planted";

        public IReadOnlyList<Key> Keyboard { get; } = new[] { Key.A };

        public bool IsKeyPressed(Key key) => throw new InvalidOperationException(Fault);

        public bool IsKeyReleased(Key key) => throw new InvalidOperationException(Fault);

        public bool IsKeyDown(Key key) => throw new InvalidOperationException(Fault);
    }
}
