using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The public repository's address stands in the setup program, which looks there for the
    /// newest release, on the front page and in the guide to a release (round 173). They have to
    /// name one place: a release that is published anywhere else reaches no player.
    /// </summary>
    public class PublicRepositoryTests
    {
        private static readonly Regex Asked = new Regex(@"DefaultFeedUrl = ""https://api\.github\.com/repos/([^/""]+/[^/""]+)/releases/latest"";");
        private static readonly Regex Named = new Regex(@"github\.com/([^/\s)]+/bannerlord-access)\b(?!-)");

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

        private static string TheSetupProgramAsks()
        {
            Match asked = Asked.Match(Text("src/BannerlordAccess.Setup/UpdateChecker.cs"));
            Assert.True(asked.Success, "UpdateChecker.cs no longer has the address in the form that this test reads.");
            return asked.Groups[1].Value;
        }

        private static string Text(string name) => File.ReadAllText(Path.Combine(RepositoryTree.Root, name));
    }
}
