using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    public sealed class FakeScreenReader : IScreenReaderService
    {
        public readonly List<(string Text, AnnouncementPriority Priority)> Announced =
            new List<(string, AnnouncementPriority)>();

        public int StopCalls;
        public int RepeatCalls;

        /// <summary>Counted as the service counts them, and kept where a test clears its list.</summary>
        public int Answers { get; private set; }

        public void Announce(string text, AnnouncementPriority priority = AnnouncementPriority.Normal)
        {
            Announced.Add((text, priority));
            if (priority == AnnouncementPriority.Interrupt)
            {
                Answers++;
            }
        }

        public void RepeatLast()
        {
            RepeatCalls++;
            Answers++;
        }

        public void Stop() => StopCalls++;
    }
}
