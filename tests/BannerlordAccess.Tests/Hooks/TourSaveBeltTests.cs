using System;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Hooks.HarmonyPatches;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Hooks
{
    /// <summary>
    /// The belt of an unattended tour (round 131, rule 3 of docs/UNATTENDED-TOUR.md): while a
    /// tour runs, a save and the deletion of a save are refused, each with an error in the
    /// log. It is put on by hand, in a tour only. Its prefixes find it through the patches'
    /// way in (round 132), which these tests open as the start does.
    /// </summary>
    [Collection(PatchContextCollection.Name)]
    public sealed class TourSaveBeltTests : IDisposable
    {
        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly GameMetadata _game = new GameMetadata();
        private readonly TourSaveBelt _belt;

        public TourSaveBeltTests()
        {
            var log = new LogService(_sink);
            _belt = new TourSaveBelt(log);
            PatchContext.Open(log, null, null, _belt);
        }

        public void Dispose()
        {
            PatchContext.Close();
            _game.Dispose();
        }

        [Fact]
        public void The_belt_carries_no_harmony_attribute_so_only_a_tour_puts_it_on()
        {
            Type type = typeof(TourSaveBelt);

            Assert.DoesNotContain(type.GetCustomAttributesData(), IsHarmonyAttribute);
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                Assert.DoesNotContain(method.GetCustomAttributesData(), IsHarmonyAttribute);
            }
        }

        [Fact]
        public void A_save_is_refused_counted_and_named_in_the_log()
        {
            Assert.False(TourSaveBelt.SavePrefix());

            Assert.Equal(1, _belt.Refusals);
            LogEntryAssert(LogLevel.Error, "Tour: the game asked to write a save; the belt refused it.");
        }

        [Fact]
        public void The_deletion_of_a_save_is_refused_and_answers_that_nothing_was_deleted()
        {
            bool deleted = true;

            Assert.False(TourSaveBelt.DeletePrefix(ref deleted));

            Assert.False(deleted);
            Assert.Equal(1, _belt.Refusals);
            LogEntryAssert(LogLevel.Error, "Tour: the game asked to delete a save; the belt refused it.");
        }

        [Fact]
        public void Each_refusal_is_counted()
        {
            bool deleted = true;
            TourSaveBelt.SavePrefix();
            TourSaveBelt.DeletePrefix(ref deleted);
            TourSaveBelt.SavePrefix();

            Assert.Equal(3, _belt.Refusals);
            Assert.Equal(3, _sink.Entries.Count(entry => entry.Level == LogLevel.Error));
        }

        /// <summary>
        /// The mod may have closed the patches' way in, as it does when it unloads: a save is
        /// still refused, only no longer counted or written.
        /// </summary>
        [Fact]
        public void With_the_way_in_closed_a_save_and_a_deletion_are_still_refused()
        {
            PatchContext.Close();
            bool deleted = true;

            Assert.False(TourSaveBelt.SavePrefix());
            Assert.False(TourSaveBelt.DeletePrefix(ref deleted));
            Assert.False(deleted);
            Assert.Equal(0, _belt.Refusals);
            Assert.Empty(_sink.Entries);
        }

        /// <summary>The belt finds each of its targets by name alone: the game has to have exactly one method of each name.</summary>
        [Fact]
        public void The_belts_targets_are_one_method_each_in_the_game()
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            Type game = _game.Assemblies.Select(assembly => assembly.GetType("TaleWorlds.Core.Game")).Single(type => type != null)!;
            Type saves = _game.Assemblies.Select(assembly => assembly.GetType("TaleWorlds.Core.MBSaveLoad")).Single(type => type != null)!;

            MethodInfo save = Assert.Single(game.GetMethods(all), method => method.Name == TourSaveBelt.SaveMethod);
            MethodInfo delete = Assert.Single(saves.GetMethods(all), method => method.Name == TourSaveBelt.DeleteMethod);

            Assert.Equal(4, save.GetParameters().Length);
            Assert.Equal("System.Boolean", delete.ReturnType.FullName);
        }

        private void LogEntryAssert(LogLevel level, string message)
        {
            Assert.Contains(_sink.Entries, entry => entry.Level == level && entry.Message == message);
        }

        private static bool IsHarmonyAttribute(CustomAttributeData attribute) =>
            attribute.AttributeType.Name.StartsWith("Harmony", StringComparison.Ordinal);
    }
}
