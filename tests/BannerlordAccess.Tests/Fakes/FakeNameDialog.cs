using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The game's dialog for a name as the tests have it (round 150): it keeps what it was asked, and the test answers it.</summary>
    public sealed class FakeNameDialog : INameDialog
    {
        /// <summary>The rule the last dialog held the name to; null while none was asked for.</summary>
        public NameKind? AskedKind { get; private set; }

        /// <summary>The title of the last dialog; null while none was asked for.</summary>
        public string? AskedTitle { get; private set; }

        /// <summary>What stood in the last dialog's box as it opened; null while none was asked for.</summary>
        public string? AskedStart { get; private set; }

        /// <summary>Where the last dialog hands its answer, as Enter does; null while none was asked for.</summary>
        public Action<string>? Answer { get; private set; }

        public void Ask(NameKind kind, string title, string startsWith, Action<string> named)
        {
            AskedKind = kind;
            AskedTitle = title;
            AskedStart = startsWith;
            Answer = named;
        }
    }
}
