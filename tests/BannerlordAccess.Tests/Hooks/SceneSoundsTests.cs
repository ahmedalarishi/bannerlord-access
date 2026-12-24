using System;
using System.IO;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Hooks
{
    /// <summary>
    /// The sounds of a scene need the running game, so what they are made from is read from their
    /// source (round 167): what a person is to the player, and never the list they stand in. By
    /// their list the tutorial's trainers would sound as things, and one who fights the player
    /// would be in no sweep of enemies.
    /// </summary>
    public sealed class SceneSoundsTests
    {
        private static readonly string Source = File.ReadAllText(Path.Combine(
            GitRepository.FindRoot(AppContext.BaseDirectory) ?? throw new InvalidOperationException("The tests are not running inside the repository."),
            "src", "BannerlordAccess", "Hooks", "SceneSounds.cs"));

        [Theory]
        [InlineData("SweepKind.Of(target.Kind)")] // a sweep
        [InlineData("SweepKind.Of(spot.Kind)")]   // pulses
        public void What_a_thing_sounds_as_goes_by_its_kind(string expected)
        {
            Assert.Contains(expected, Source, StringComparison.Ordinal);
        }

        [Fact]
        public void The_list_it_stands_in_is_not_asked()
        {
            Assert.DoesNotContain(".Category", Source, StringComparison.Ordinal);
        }
    }
}
