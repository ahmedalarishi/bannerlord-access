using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A member the game no longer has is warned about once (round 115). A screen reads its
    /// rows many times a second; one missing name was a warning on every read, and a flood of
    /// them pushes the session before out of the log. The warning still comes, once for each
    /// type and member.
    /// </summary>
    public class ReflectionAccessMissingMemberTests
    {
        private sealed class Row
        {
            public string Name => "a row";
        }

        private sealed class OtherRow
        {
            public string Name => "another row";
        }

        [Fact]
        public void A_missing_member_is_warned_about_once_however_often_it_is_read()
        {
            var sink = new FakeLogSink();
            var log = new LogService(sink);

            for (int read = 0; read < 50; read++)
            {
                Assert.Null(ReflectionAccess.ReadProperty<string>(new Row(), "Vanished", log));
            }

            Assert.Single(sink.Entries, entry => entry.Level == LogLevel.Warning && entry.Message.Contains("'Vanished'"));
        }

        [Fact]
        public void Each_type_and_member_that_is_missing_is_warned_about_once()
        {
            var sink = new FakeLogSink();
            var log = new LogService(sink);

            for (int read = 0; read < 3; read++)
            {
                ReflectionAccess.ReadProperty<string>(new Row(), "Vanished", log);
                ReflectionAccess.ReadProperty<string>(new Row(), "AlsoGone", log);
                ReflectionAccess.ReadProperty<string>(new OtherRow(), "Vanished", log);
            }

            Assert.Equal(3, sink.Entries.Count(entry => entry.Level == LogLevel.Warning));
        }

        [Fact]
        public void A_log_says_a_text_once_and_a_different_text_again()
        {
            var sink = new FakeLogSink();
            var log = new LogService(sink);

            log.WarnOnce("first");
            log.WarnOnce("first");
            log.WarnOnce("second");

            Assert.Equal(new[] { "first", "second" }, sink.Entries.Select(entry => entry.Message).ToArray());
        }

        [Fact]
        public void Past_a_thousand_different_texts_one_line_says_so_and_the_rest_are_left_out()
        {
            var sink = new FakeLogSink();
            var log = new LogService(sink);

            for (int text = 0; text < 1005; text++)
            {
                log.WarnOnce("warning " + text);
            }

            Assert.Equal(1001, sink.Entries.Count);
            Assert.Equal("warning 999", sink.Entries[999].Message);
            Assert.StartsWith("More than 1000 different warnings", sink.Entries[1000].Message);
        }
    }
}
