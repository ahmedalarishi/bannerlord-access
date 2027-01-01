using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What the game's name markers stand over (round 156), read from the game's own list, so
    /// that whoever it names is listed at any distance. The fakes carry the game's names and
    /// are held to its types by the contract test.
    /// </summary>
    public sealed class NameMarkerTargetsTests
    {
        /// <summary>Someone in the scene, as a marker's target.</summary>
        private sealed class Person
        {
            public Person(string name)
            {
                Name = name;
            }

            public string Name { get; }
        }

        private readonly FakeLogSink _sink = new FakeLogSink();

        private List<Person> Read(object? markers)
        {
            var found = new List<Person>();
            NameMarkerTargets.Collect(markers, found, new LogService(_sink));
            return found;
        }

        [Fact]
        public void ThePeopleTheGameNames_AreReadFromItsMarkers()
        {
            var lord = new Person("Pharon");
            var smith = new Person("Smith");
            var markers = new FakeNameMarkersVM();
            markers.Targets.Add(new FakeAgentMarkerVM(lord));
            markers.Targets.Add(new FakeAgentMarkerVM(smith));

            Assert.Equal(new[] { "Pharon", "Smith" }, Read(markers).Select(person => person.Name));
        }

        /// <summary>A door, a workshop or an alley has a marker too, and is nobody.</summary>
        [Fact]
        public void AMarkerOverSomethingElse_NamesNobody()
        {
            var lord = new Person("Jonna");
            var markers = new FakeNameMarkersVM();
            markers.Targets.Add(new FakePassageMarkerVM());
            markers.Targets.Add(new FakeAgentMarkerVM(lord));

            Assert.Same(lord, Assert.Single(Read(markers)));
        }

        /// <summary>
        /// Two kinds of marker stand at a place and over nothing (MissionGenericMarkerTargetVM,
        /// MissionStealthAreaUsePointNameMarkerTargetVM, read from the game's code, v1.5.7). They
        /// have no target, and that is no failure: nothing is logged.
        /// </summary>
        [Fact]
        public void AMarkerWithoutATarget_IsPassedQuietly()
        {
            var lord = new Person("Alympia");
            var markers = new FakeNameMarkersVM();
            markers.Targets.Add(new FakeGenericMarkerVM());
            markers.Targets.Add(null);
            markers.Targets.Add(new FakeAgentMarkerVM(lord));

            Assert.Same(lord, Assert.Single(Read(markers)));
            Assert.DoesNotContain(_sink.Entries, entry => entry.Level >= LogLevel.Warning);
        }

        /// <summary>
        /// A workshop stands nowhere itself, and the generic marker has nothing under it: both keep the
        /// place in a field of their own. A person's and a door's keep none, which is no failure.
        /// </summary>
        [Fact]
        public void The_place_that_a_marker_keeps_for_itself_is_read_and_a_persons_and_a_doors_keep_none()
        {
            var sign = new object();
            var place = new object();
            var lord = new Person("Pharon");

            Assert.Same(sign, NameMarkerTargets.OwnPlaceOf(new FakeWorkshopMarkerVM(sign)));
            Assert.Same(place, NameMarkerTargets.OwnPlaceOf(new FakeGenericMarkerVM(place)));
            Assert.Null(NameMarkerTargets.OwnPlaceOf(new FakeAgentMarkerVM(lord)));
            Assert.Null(NameMarkerTargets.OwnPlaceOf(new FakePassageMarkerVM()));
        }

        [Fact]
        public void What_a_marker_stands_over_is_its_target_and_nothing_where_it_has_none()
        {
            var lord = new Person("Pharon");

            Assert.Same(lord, NameMarkerTargets.TargetOf(new FakeAgentMarkerVM(lord)));
            Assert.Null(NameMarkerTargets.TargetOf(new FakeGenericMarkerVM()));
            Assert.Null(NameMarkerTargets.TargetOf(null));
        }

        /// <summary>A battle or the training field has no markers' layer: nobody is named, and nothing is wrong.</summary>
        [Fact]
        public void WithoutTheMarkers_NobodyIsNamed()
        {
            Assert.Empty(Read(null));
            Assert.Empty(_sink.Entries);
        }
    }
}
