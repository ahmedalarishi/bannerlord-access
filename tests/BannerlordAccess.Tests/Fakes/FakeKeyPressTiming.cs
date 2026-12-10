using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The timing of a frame's key work, recorded: each start, and each finish with the place it names.</summary>
    public sealed class FakeKeyPressTiming : IKeyPressTiming
    {
        /// <summary>What was asked, in order: "start", or the place a finish named.</summary>
        public readonly List<string> Calls = new List<string>();

        public long Start()
        {
            Calls.Add("start");
            return Calls.Count;
        }

        public void Finish(long started, string place) => Calls.Add(place);
    }
}
