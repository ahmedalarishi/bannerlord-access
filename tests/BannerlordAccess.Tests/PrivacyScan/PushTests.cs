using System;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// What git tells the hook before a push, read into a <see cref="Push"/>: where it goes, and
    /// for every branch and tag what is sent and what the remote has there.
    /// </summary>
    public class PushTests
    {
        private static readonly string None = new string('0', 40);
        private static readonly string One = new string('1', 40);
        private static readonly string Two = new string('2', 40);

        [Fact]
        public void A_push_says_where_it_goes_and_what_is_sent_and_what_is_there()
        {
            Push push = Push.Parse(
                "origin\nhttps://example.com/project.git\n"
                + "refs/heads/main " + Two + " refs/heads/main " + One + "\n"
                + "refs/tags/v1 " + One + " refs/tags/v1 " + None + "\n"
                + "(delete) " + None + " refs/heads/old " + One + "\n");

            Assert.Equal("https://example.com/project.git", push.Address);
            Assert.Equal("origin", push.Where);
            Assert.Equal(
                new (string?, string?)[] { (Two, One), (One, null), (null, One) },
                push.Refs.Select(one => (one.Sent, one.There)));
        }

        /// <summary>Git writes the name of what is pushed as it was typed, and that can hold spaces.</summary>
        [Fact]
        public void A_name_with_spaces_does_not_move_what_stands_behind_it()
        {
            Push push = Push.Parse("origin\nproject.git\nmain@{2 days ago} " + Two + " refs/heads/main " + One + "\n");

            PushedRef only = Assert.Single(push.Refs);
            Assert.Equal((Two, One), (only.Sent, only.There));
        }

        /// <summary>An address can hold an account's name or a password, and a report is pasted and saved.</summary>
        [Fact]
        public void A_remote_that_has_no_name_here_is_not_called_by_its_address()
        {
            Push push = Push.Parse("https://example.com/project.git\nhttps://example.com/project.git\n");

            Assert.Equal("an address that has no name here", push.Where);
            Assert.Empty(push.Refs);
        }

        [Theory]
        [InlineData("", "where the push goes")]
        [InlineData("origin\n", "where the push goes")]
        [InlineData("\nproject.git\n", "where the push goes")]
        [InlineData("origin\nproject.git\nrefs/heads/main\n", "line 3")]
        [InlineData("origin\nproject.git\n\nrefs/heads/main 1234 refs/heads/main 5678\n", "line 4")]
        public void What_git_does_not_write_is_refused(string text, string named)
        {
            Assert.Contains(named, Assert.Throws<FormatException>(() => Push.Parse(text)).Message);
        }

        [Fact]
        public void An_id_with_a_letter_that_no_id_has_is_refused()
        {
            string line = "refs/heads/main " + Two + " refs/heads/main " + One.Substring(1);

            Assert.Contains("line 3", Assert.Throws<FormatException>(() => Push.Parse("origin\nproject.git\n" + line + "x\n")).Message);
            Assert.Contains("line 3", Assert.Throws<FormatException>(() => Push.Parse("origin\nproject.git\n" + line + "\n")).Message);
        }
    }
}
