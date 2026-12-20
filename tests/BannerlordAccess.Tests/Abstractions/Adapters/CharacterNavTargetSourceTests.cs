using System;
using System.IO;
using System.Linq;
using System.Reflection;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Abstractions.Adapters
{
    /// <summary>
    /// The people's source, held to the game where it reads by name (round 156). It cannot run
    /// offline: it reads the scene's agents. Whoever the game names is read from the game's
    /// name markers by two names, their list and a marker's target. Were a person's marker to
    /// name something else than the agent, nobody would be named, and the people beyond 75
    /// meters would be gone without a word: the reader's tests run over fakes, and only this
    /// test holds the type.
    /// </summary>
    public sealed class CharacterNavTargetSourceTests : IDisposable
    {
        private const string Markers = "SandBox.ViewModelCollection.Missions.NameMarker.MissionNameMarkerVM";
        private const string PersonsMarker = "SandBox.ViewModelCollection.Missions.NameMarker.Targets.MissionAgentMarkerTargetVM";

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private readonly GameMetadata _game = new GameMetadata();

        public void Dispose() => _game.Dispose();

        [Fact]
        public void A_persons_marker_names_the_agent()
        {
            PropertyInfo? target = _game.Find(PersonsMarker).GetProperty("Target", BindingFlags.Instance | BindingFlags.Public);

            Assert.NotNull(target);
            Assert.Equal("TaleWorlds.MountAndBlade.Agent", target!.PropertyType.FullName);
        }

        [Fact]
        public void The_markers_are_a_list_the_reader_can_count()
        {
            PropertyInfo? targets = _game.Find(Markers).GetProperty("Targets", BindingFlags.Instance | BindingFlags.Public);

            Assert.NotNull(targets);
            Assert.Contains(targets!.PropertyType.GetInterfaces(), type => type.FullName == "System.Collections.IList");
        }

        /// <summary>The people's source reads the same companion as the quest markers: the one registered for the game's MissionNameMarkerVM.</summary>
        [Fact]
        public void The_people_are_read_from_the_companion_of_the_games_markers()
        {
            string navigation = File.ReadAllText(Path.Combine(Root, "src", "BannerlordAccess", "Hooks", "SceneNavigation.cs"));
            string screens = File.ReadAllText(Path.Combine(Root, "src", "BannerlordAccess", "Narration", "KnownScreens.Missions.cs"));

            Assert.Contains("new CharacterNavTargetSource(nameMarkers, _log)", navigation);
            Assert.Contains("KnownScreens.NameMarkerCompanion", navigation);
            Assert.Contains("\"" + Markers + "\"", screens);
            Assert.True(
                screens.Split('\n').SkipWhile(line => !line.Contains("\"" + Markers + "\"")).Take(4).Any(line => line.Contains("CompanionName = NameMarkerCompanion")),
                "The game's markers are no longer registered as the companion the people's source reads.");
        }
    }
}
