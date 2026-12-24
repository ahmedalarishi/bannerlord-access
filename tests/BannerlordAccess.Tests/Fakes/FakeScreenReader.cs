using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    public sealed class FakeScreenReader : IScreenReaderService
    {
        public int StopCalls;

        private readonly List<(string Text, AnnouncementPriority Priority)> _announced =
            new List<(string, AnnouncementPriority)>();

        private readonly SpeechRecord.Page? _page;

        /// <summary>As every test makes it: what it is handed also goes into the record of this run, where it has one.</summary>
        public FakeScreenReader()
            : this(SpeechRecord.OfThisRun)
        {
        }

        internal FakeScreenReader(SpeechRecord? record)
        {
            _page = record?.PageFor(typeof(FakeScreenReader));
        }

        /// <summary>What was announced since a test last cleared the list. Each look at it goes into the record too.</summary>
        public List<(string Text, AnnouncementPriority Priority)> Announced
        {
            get
            {
                _page?.Write(SpeechRecord.Look);
                return _announced;
            }
        }

        /// <summary>Counted as the service counts them, and kept where a test clears its list.</summary>
        public int Answers { get; private set; }

        public void Announce(string text, AnnouncementPriority priority = AnnouncementPriority.Normal)
        {
            _page?.Write("announce, " + priority, text);
            _announced.Add((text, priority));
            if (priority == AnnouncementPriority.Interrupt)
            {
                Answers++;
            }
        }

        public void Stop()
        {
            _page?.Write("stop");
            StopCalls++;
        }
    }
}
