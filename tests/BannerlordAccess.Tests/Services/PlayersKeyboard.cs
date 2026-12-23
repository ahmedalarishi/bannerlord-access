using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The keyboard the player has, for one test (round 164): every key is said as it has the key,
    /// and at the test's end as a US keyboard does. A test class that uses it joins
    /// PlayersKeyboardCollection; a guard holds that.
    /// </summary>
    internal sealed class PlayersKeyboard : IKeyboardLayout, IDisposable
    {
        internal PlayersKeyboard(FakeKeyboardLayout layout)
        {
            Layout = layout;
            KeyNames.Use(this);
        }

        /// <summary>The layout in use, which the player may change while the game runs.</summary>
        internal FakeKeyboardLayout Layout { get; set; }

        public bool TryRead(Key key, out KeyWriting writing) => Layout.TryRead(key, out writing);

        public void Dispose() => KeyNames.Use(null);
    }
}
