using System.Globalization;
using System.Threading;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The identity of a person or an animal of a scene (round 144): <see cref="AgentId"/>
    /// says what it is for. It is written in one place and read back in the same place,
    /// so that the two cannot come apart.
    /// </summary>
    public class AgentIdTests
    {
        [Theory]
        [InlineData(0, "agent:0")] // the game counts from zero
        [InlineData(12, "agent:12")]
        [InlineData(4096, "agent:4096")]
        public void It_is_the_games_own_number_for_the_agent(int index, string id)
        {
            Assert.Equal(id, AgentId.Of(index));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(7)]
        [InlineData(12)]
        [InlineData(4096)]
        [InlineData(int.MaxValue)]
        public void The_number_is_read_back_from_an_identity(int index)
        {
            Assert.True(AgentId.TryIndex(AgentId.Of(index), out int read));
            Assert.Equal(index, read);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("agent:")]
        [InlineData("agent:x")]
        [InlineData("agent:-1")]
        [InlineData("agent: 1")]
        [InlineData("agent:1 ")]
        [InlineData("agent:1.0")]
        [InlineData("agent:007")] // not as the mod writes a seven
        [InlineData("agent:2147483648")] // one more than a number can be
        [InlineData("agent:99999999999999999999")]
        [InlineData("Agent:1")]
        [InlineData("chair:scene 7")]
        [InlineData("quest:Someone:1")]
        [InlineData("12")]
        public void An_identity_that_is_no_agents_has_no_number(string? id)
        {
            Assert.False(AgentId.TryIndex(id, out int read));
            Assert.Equal(0, read);
        }

        [Theory]
        [InlineData("ar-SA")]
        [InlineData("fa-IR")]
        [InlineData("de-DE")]
        public void It_is_written_the_same_in_every_language_of_the_computer(string culture)
        {
            CultureInfo before = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo(culture);

                Assert.Equal("agent:1234", AgentId.Of(1234));
                Assert.True(AgentId.TryIndex("agent:1234", out int read));
                Assert.Equal(1234, read);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }
        }
    }
}
