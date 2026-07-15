using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Tests.Fakes
{
    public sealed class FakeScreenReader : IScreenReaderService
    {
        public readonly List<(string Text, AnnouncementPriority Priority)> Announced =
            new List<(string, AnnouncementPriority)>();

        public int StopCalls;
        public int RepeatCalls;

        public void Announce(string text, AnnouncementPriority priority = AnnouncementPriority.Normal)
        {
            Announced.Add((text, priority));
        }

        public void RepeatLast() => RepeatCalls++;

        public void Stop() => StopCalls++;
    }
}
