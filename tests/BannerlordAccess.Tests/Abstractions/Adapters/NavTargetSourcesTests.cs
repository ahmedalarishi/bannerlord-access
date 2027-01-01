using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Abstractions.Adapters
{
    /// <summary>
    /// Every source of a scene's targets is handed to the scene's navigator (round 179). The
    /// wiring needs the running game, so it is read from the source. One that is forgotten there
    /// leaves its targets out of the brackets, and no log says so.
    /// </summary>
    public class NavTargetSourcesTests
    {
        private static readonly Regex Source = new Regex(@"\bclass (\w+) : IMissionNavTargetSource\b");

        [Fact]
        public void Every_source_of_targets_is_handed_to_the_scenes_navigator()
        {
            string navigation = RepositoryTree.Text("src/BannerlordAccess/Hooks/SceneNavigation.cs");
            string[] sources = RepositoryTree.ModSourceFiles(RepositoryTree.Root)
                .SelectMany(name => Source.Matches(RepositoryTree.Text(name)).Cast<Match>())
                .Select(found => found.Groups[1].Value)
                .ToArray();

            Assert.True(sources.Length >= 8, $"Only {sources.Length} sources of targets were found.");
            Assert.All(sources, source => Assert.Contains("new " + source + "(", navigation));
        }
    }
}
