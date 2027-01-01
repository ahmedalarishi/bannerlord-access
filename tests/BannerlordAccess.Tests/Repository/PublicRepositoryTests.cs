using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// What the public repository promises a reader (round 173). Its address stands in the setup
    /// program, which looks there for the newest release, on the front page and in the guide to
    /// a release. They have to name one place: a release that is published anywhere else reaches
    /// no player. And whose ideas the mod uses is said on the front page.
    /// </summary>
    public class PublicRepositoryTests
    {
        private static readonly Regex Asked = new Regex(@"DefaultFeedUrl = ""https://api\.github\.com/repos/([^/""]+/[^/""]+)/releases/latest"";");
        private static readonly Regex Named = new Regex(@"github\.com/([^/\s)]+/bannerlord-access)\b(?!-)");
        private static readonly Regex Credited = new Regex(@"^- \[([^\]]+)\]", RegexOptions.Multiline);

        // The accessibility mods that this project has read. Another one joins the list when it is read.
        private static readonly string[] OtherMods = { "Civ V Access", "Terraria Access", "darkvision-wotr", "grimdark" };

        [Theory]
        [InlineData("README.md")]
        [InlineData("docs/BUILDING-RELEASE.md")]
        public void Every_address_of_the_project_is_the_one_that_the_setup_program_asks(string document)
        {
            string[] named = Named.Matches(Text(document)).Cast<Match>().Select(match => match.Groups[1].Value).Distinct().ToArray();

            Assert.Equal(TheSetupProgramAsks(), Assert.Single(named));
        }

        [Fact]
        public void The_command_that_publishes_a_release_says_where_to()
        {
            // The working folder knows two repositories, a private one and the public one.
            string command = Assert.Single(Text("docs/BUILDING-RELEASE.md").Split('\n'), line => line.StartsWith("gh release create "));

            Assert.Contains(" --repo " + TheSetupProgramAsks() + " ", command);
        }

        [Fact]
        public void A_mod_whose_idea_the_code_names_is_credited_on_the_front_page()
        {
            // THIRD-PARTY-NOTICES.md sends whoever asks about ideas to README.md.
            string source = string.Join("\n", RepositoryTree.ModSourceFiles(RepositoryTree.Root).Select(Text));
            string[] named = OtherMods.Where(mod => source.Contains(mod)).ToArray();
            string credits = Credits();

            Assert.NotEmpty(named);
            Assert.All(named, mod => Assert.Contains(mod, credits));
        }

        /// <summary>The owner's word in round 178: the mods for Civilization V, Civilization VI and Pathfinder first, and the one for Terraria at the very end.</summary>
        [Fact]
        public void The_credits_stand_in_the_order_that_was_asked_for()
        {
            string[] credited = Credited.Matches(Credits()).Cast<Match>().Select(match => match.Groups[1].Value).ToArray();

            Assert.Equal(new[] { "Civ V Access", "Civilization VI Accessibility Integration", "darkvision-wotr" }, credited.Take(3));
            Assert.Equal("Terraria Access", credited.Last());
        }

        /// <summary>What stands under the front page's heading "Credits", up to the next one.</summary>
        private static string Credits() =>
            Text("README.md").Split(new[] { "\n## Credits\n" }, StringSplitOptions.None).Last().Split(new[] { "\n## " }, StringSplitOptions.None).First();

        private static string TheSetupProgramAsks()
        {
            Match asked = Asked.Match(Text("src/BannerlordAccess.Setup/UpdateChecker.cs"));
            Assert.True(asked.Success, "UpdateChecker.cs no longer has the address in the form that this test reads.");
            return asked.Groups[1].Value;
        }

        private static string Text(string name) => File.ReadAllText(Path.Combine(RepositoryTree.Root, name));
    }
}
