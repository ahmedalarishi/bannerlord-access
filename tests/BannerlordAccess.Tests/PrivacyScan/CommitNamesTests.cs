using System.Linq;
using System.Text;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.PrivacyScan.Scrub;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// A rewrite gives every commit a new id. A text that names a commit has to name the same
    /// commit afterwards, and a word that names none stays as it is.
    /// </summary>
    public sealed class CommitNamesTests
    {
        private static readonly string First = "ab12cd3" + new string('4', 33);
        private static readonly string Second = "ab12cd9" + new string('5', 33);
        private static readonly string NewFirst = "0f1e2d3c4b5a6978" + new string('6', 24);
        private static readonly string NewSecond = "77c0ffe" + new string('7', 33);

        private static CommitNames Names()
        {
            var names = new CommitNames(new[] { Second, First });
            names.Add(First, NewFirst);
            names.Add(Second, NewSecond);
            return names;
        }

        private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);

        private static string Carried(string text) => Encoding.UTF8.GetString(Names().Carry(Bytes(text)));

        [Theory]
        [InlineData("ab12cd3", "0f1e2d3")]
        [InlineData("ab12cd34", "0f1e2d3c")]
        [InlineData("built from ab12cd3444, and ab12cd9.", "built from 0f1e2d3c4b, and 77c0ffe.")]
        [InlineData("- `ab12cd3`: the first\n- (ab12cd9)", "- `0f1e2d3`: the first\n- (77c0ffe)")]
        [InlineData("ab12cd3..ab12cd9", "0f1e2d3..77c0ffe")]
        [InlineData("log-ab12cd3_x é ab12cd9é", "log-0f1e2d3_x é 77c0ffeé")]
        public void A_name_gets_as_many_letters_of_the_new_id(string text, string expected)
        {
            Assert.Equal(expected, Carried(text));
        }

        [Fact]
        public void A_whole_id_is_carried_whole()
        {
            Assert.Equal("commit/" + NewFirst + "\r\n", Carried("commit/" + First + "\r\n"));
        }

        [Theory]
        [InlineData("ab12cd")] // six letters: too short to be a name
        [InlineData("ab12cd35")] // begins no commit's id
        [InlineData("AB12CD3")] // git writes small letters
        [InlineData("xab12cd3 ab12cd3x ab12cd3Z 1gab12cd3")] // a part of a longer word
        [InlineData("deadbeef and 20261226")]
        public void What_names_no_commit_stays(string text)
        {
            byte[] content = Bytes(text);

            Assert.Same(content, Names().Carry(content));
        }

        [Fact]
        public void A_word_longer_than_an_id_stays()
        {
            byte[] content = Bytes(First + "4 " + First + First);

            Assert.Same(content, Names().Carry(content));
        }

        [Fact]
        public void A_word_that_begins_two_ids_names_neither()
        {
            var names = new CommitNames(new[] { First, First.Substring(0, 39) + "5" });
            byte[] content = Bytes("ab12cd3 and " + First.Substring(0, 39));

            Assert.Same(content, names.Carry(content));
        }

        [Fact]
        public void A_commit_that_kept_its_id_changes_no_text()
        {
            var names = new CommitNames(new[] { First });
            names.Add(First, First);
            byte[] content = Bytes("since ab12cd3");

            Assert.Same(content, names.Carry(content));
        }

        [Fact]
        public void A_commit_whose_new_id_is_not_known_yet_is_said_and_never_passed_over()
        {
            var names = new CommitNames(new[] { First, Second });
            names.Add(First, NewFirst);

            GitException problem = Assert.Throws<GitException>(() => names.Carry(Bytes("ab12cd3, then ab12cd9")));

            Assert.Contains("ab12cd9", problem.Message);
        }

        [Fact]
        public void The_names_that_were_carried_are_counted()
        {
            CommitNames names = Names();

            names.Carry(Bytes("ab12cd3 ab12cd3 ab12cd99 nothing"));
            names.Carry(Bytes("ab12cd9"));

            Assert.Equal(3, names.Carried);
        }

        [Fact]
        public void A_new_name_that_fits_two_commits_is_told()
        {
            var names = new CommitNames(new[] { First, Second });
            names.Add(First, "0f1e2d3" + new string('6', 33));
            names.Add(Second, "0f1e2d3" + new string('7', 33));

            names.Carry(Bytes("ab12cd34 and " + Second));
            Assert.Empty(names.OfSeveral());

            names.Carry(Bytes("ab12cd3"));
            Assert.Equal(new[] { "0f1e2d3" }, names.OfSeveral().ToArray());
        }
    }
}
