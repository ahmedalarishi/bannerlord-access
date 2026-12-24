using System;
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
    /// The scene as pulses read it (round 144): a look around a few times a second, and a
    /// read of the things whose sound is due, many times a second. Both say nothing,
    /// choose nothing and keep nothing of where a thing is. They ask as little of the
    /// game as they can: a source that can have nothing of what is wanted is passed by,
    /// and a source that can give bare places is asked for those and not for whole
    /// targets with their names.
    /// </summary>
    public class MissionNavigatorSpotsTests
    {
        /// <summary>A source as most of the mod's are: whole targets, and it says nothing about itself.</summary>
        private class PlainSource : IMissionNavTargetSource
        {
            public readonly List<NavTarget> Targets = new List<NavTarget>();

            public int Collected;

            public Exception? Throws;

            public void Collect(List<NavTarget> into)
            {
                Collected++;
                if (Throws != null)
                {
                    throw Throws;
                }

                into.AddRange(Targets);
            }
        }

        /// <summary>A source that says beforehand of which kinds its targets can be.</summary>
        private class DeclaringSource : PlainSource, INavTargetKinds
        {
            public IReadOnlyList<string> Kinds { get; set; } = new[] { NavTargetCategories.PointsOfInterest, NavTargetCategories.Objects };
        }

        /// <summary>A source that can also give its targets as bare places, and find some of them again by identity.</summary>
        private sealed class SpotSource : DeclaringSource, IMissionNavSpotSource
        {
            public int SpotsCollected;

            public readonly List<string[]> Found = new List<string[]>();

            public void CollectSpots(List<NavSpot> into)
            {
                SpotsCollected++;
                if (Throws != null)
                {
                    throw Throws;
                }

                into.AddRange(Targets.Select(Bare));
            }

            public void FindSpots(IReadOnlyList<string> ids, List<NavSpot> into)
            {
                Found.Add(ids.ToArray());
                if (Throws != null)
                {
                    throw Throws;
                }

                into.AddRange(Targets.Where(target => ids.Contains(target.Id)).Select(Bare));
            }

            private static NavSpot Bare(NavTarget target) => new NavSpot(target.Id, target.Kind, target.X, target.Y, target.Z);
        }

        private static readonly string[] People =
        {
            NavTargetCategories.Hostile, NavTargetCategories.Friendly, NavTargetCategories.Neutral,
        };

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly PlainSource _marks = new PlainSource();
        private readonly DeclaringSource _places = new DeclaringSource();
        private readonly SpotSource _people = new SpotSource { Kinds = People };
        private readonly List<NavSpot> _spots = new List<NavSpot>();
        private NavPlayerState? _player = new NavPlayerState(0f, 0f, 0f, facingX: 0f, facingY: 1f);

        private MissionNavigator CreateNavigator()
        {
            return new MissionNavigator(
                _reader,
                () => _player,
                new IMissionNavTargetSource[] { _marks, _places, _people },
                new LogService(_logSink),
                (x, y, pitch) => { });
        }

        /// <summary>A quest marker, a door and a seat, and three people: a guard, a companion and a looter.</summary>
        private void FillTheScene()
        {
            _marks.Targets.Add(new NavTarget("mark", "Quest giver", 1f, 1f, 0f, NavTargetCategories.Quests));
            _places.Targets.Add(new NavTarget("door", "Tavern, door", 0f, 30f, 0f));
            _places.Targets.Add(new NavTarget("seat", "Chair", 2f, 0f, 0f, NavTargetCategories.Objects));
            _people.Targets.Add(new NavTarget("guard", "Prison Guard", 4f, 3f, 0.5f, NavTargetCategories.Neutral));
            _people.Targets.Add(new NavTarget("companion", "Companion", -6f, 0f, 0f, NavTargetCategories.Friendly));
            _people.Targets.Add(new NavTarget("looter", "Looter", 0f, 40f, 0f, NavTargetCategories.Hostile));
        }

        private static bool PeopleOnly(string category) => People.Contains(category);

        private static bool Everything(string category) => true;

        /// <summary>The scene, and a first look at its people.</summary>
        private MissionNavigator AfterALookAtThePeople()
        {
            FillTheScene();
            MissionNavigator navigator = CreateNavigator();
            Assert.True(navigator.TryReadSpots(PeopleOnly, _spots, out _));
            ForgetWhatWasAsked();
            return navigator;
        }

        /// <summary>The scene, and a first look at everything in it.</summary>
        private MissionNavigator AfterALookAtEverything()
        {
            FillTheScene();
            MissionNavigator navigator = CreateNavigator();
            Assert.True(navigator.TryReadSpots(Everything, _spots, out _));
            ForgetWhatWasAsked();
            return navigator;
        }

        private void ForgetWhatWasAsked()
        {
            _spots.Clear();
            _marks.Collected = 0;
            _places.Collected = 0;
            _people.Collected = 0;
            _people.SpotsCollected = 0;
            _people.Found.Clear();
        }

        private string[] Ids => _spots.Select(spot => spot.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray();

        // ---- the look ------------------------------------------------------------------------------

        [Fact]
        public void A_look_gives_the_things_of_the_wanted_categories_as_bare_places_with_the_pose_it_was_read_with()
        {
            FillTheScene();
            _player = new NavPlayerState(1f, 2f, 3f, facingX: 0f, facingY: 1f, headingX: 1f, headingY: 0f);
            MissionNavigator navigator = CreateNavigator();

            Assert.True(navigator.TryReadSpots(PeopleOnly, _spots, out NavPlayerState player));

            Assert.Equal(new[] { "companion", "guard", "looter" }, Ids);
            NavSpot guard = _spots.Single(spot => spot.Id == "guard");
            Assert.Equal(NavTargetCategories.Neutral, guard.Kind);
            Assert.Equal(4f, guard.X);
            Assert.Equal(3f, guard.Y);
            Assert.Equal(0.5f, guard.Z);
            Assert.Equal(NavTargetCategories.Hostile, _spots.Single(spot => spot.Id == "looter").Kind);
            Assert.Equal(1f, player.X);
            Assert.Equal(2f, player.Y);
            Assert.Equal(3f, player.Z);
            Assert.Equal(1f, player.HeadingX);
        }

        [Fact]
        public void A_look_at_everything_has_every_sources_things()
        {
            FillTheScene();
            MissionNavigator navigator = CreateNavigator();

            Assert.True(navigator.TryReadSpots(Everything, _spots, out _));

            Assert.Equal(new[] { "companion", "door", "guard", "looter", "mark", "seat" }, Ids);
        }

        /// <summary>
        /// Round 167: somebody with a list of their own among the brackets' lists is to a sound
        /// what they are to the player. By their list they would be no person at all, and would
        /// sound as a thing.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Somebody_with_a_list_of_their_own_is_looked_for_by_what_they_are_to_the_player(bool givesBarePlaces)
        {
            var source = givesBarePlaces ? _people : _marks;
            source.Targets.Add(new NavTarget("master", "Master", 0f, 5f, 0f, "Masters", kind: NavTargetCategories.Hostile));
            source.Targets.Add(new NavTarget("friend", "Master", 0f, 6f, 0f, "Masters", kind: NavTargetCategories.Friendly));
            MissionNavigator navigator = CreateNavigator();

            Assert.True(navigator.TryReadSpots(kind => kind == NavTargetCategories.Hostile, _spots, out _));

            NavSpot master = Assert.Single(_spots);
            Assert.Equal("master", master.Id);
            Assert.Equal(NavTargetCategories.Hostile, master.Kind);

            _spots.Clear();
            Assert.True(navigator.TryFindSpots(new[] { "master" }, _spots, out _));
            Assert.Equal(NavTargetCategories.Hostile, Assert.Single(_spots).Kind);
        }

        [Fact]
        public void A_look_adds_to_what_the_list_holds()
        {
            FillTheScene();
            MissionNavigator navigator = CreateNavigator();
            _spots.Add(new NavSpot("before", NavTargetCategories.Items, 0f, 0f, 0f));

            navigator.TryReadSpots(PeopleOnly, _spots, out _);

            Assert.Equal(new[] { "before", "companion", "guard", "looter" }, Ids);
        }

        [Fact]
        public void A_source_that_can_have_nothing_of_what_is_wanted_is_not_asked()
        {
            FillTheScene();
            MissionNavigator navigator = CreateNavigator();

            Assert.True(navigator.TryReadSpots(PeopleOnly, _spots, out _));

            Assert.Equal(0, _places.Collected);
            Assert.Equal(1, _marks.Collected);
            Assert.Equal(1, _people.SpotsCollected);
        }

        [Fact]
        public void A_source_that_can_have_one_wanted_category_among_others_is_asked_and_its_other_things_are_left_out()
        {
            FillTheScene();
            MissionNavigator navigator = CreateNavigator();

            navigator.TryReadSpots(category => category == NavTargetCategories.Objects, _spots, out _);

            Assert.Equal(1, _places.Collected);
            Assert.Equal(new[] { "seat" }, Ids);
        }

        [Fact]
        public void A_source_that_says_nothing_about_itself_is_always_asked_and_what_is_not_wanted_is_left_out()
        {
            FillTheScene();
            _marks.Targets.Add(new NavTarget("stranger", "Stranger", 9f, 9f, 0f, NavTargetCategories.Neutral));
            MissionNavigator navigator = CreateNavigator();

            navigator.TryReadSpots(PeopleOnly, _spots, out _);

            Assert.Equal(1, _marks.Collected);
            Assert.Equal(new[] { "companion", "guard", "looter", "stranger" }, Ids);
        }

        [Fact]
        public void A_source_of_bare_places_is_asked_for_those_and_not_for_whole_targets()
        {
            FillTheScene();
            MissionNavigator navigator = CreateNavigator();

            navigator.TryReadSpots(PeopleOnly, _spots, out _);

            Assert.Equal(1, _people.SpotsCollected);
            Assert.Equal(0, _people.Collected);
        }

        [Fact]
        public void A_bare_place_of_a_category_nobody_wants_is_left_out()
        {
            FillTheScene();
            MissionNavigator navigator = CreateNavigator();

            navigator.TryReadSpots(category => category == NavTargetCategories.Hostile, _spots, out _);

            Assert.Equal(new[] { "looter" }, Ids);
        }

        [Fact]
        public void With_nothing_around_a_look_is_an_answer_too_and_says_nothing()
        {
            MissionNavigator navigator = CreateNavigator();

            Assert.True(navigator.TryReadSpots(Everything, _spots, out _));

            Assert.Empty(_spots);
            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void Without_a_player_to_hear_for_there_is_no_look_and_nothing_is_said_and_no_source_is_asked()
        {
            FillTheScene();
            _player = null;
            MissionNavigator navigator = CreateNavigator();

            Assert.False(navigator.TryReadSpots(Everything, _spots, out _));

            Assert.Empty(_spots);
            Assert.Empty(_reader.Announced);
            Assert.Equal(0, _marks.Collected + _places.Collected + _people.Collected + _people.SpotsCollected);
        }

        [Fact]
        public void A_look_says_nothing_chooses_nothing_and_tracks_nothing()
        {
            FillTheScene();
            MissionNavigator navigator = CreateNavigator();

            Assert.True(navigator.TryReadSpots(Everything, _spots, out _));

            Assert.Equal(6, _spots.Count);
            Assert.Empty(_reader.Announced);
            Assert.False(navigator.HasSelection);
            Assert.Null(navigator.TrackedId);
        }

        [Fact]
        public void A_look_leaves_the_brackets_choice_and_their_category_as_they_are()
        {
            FillTheScene();
            MissionNavigator navigator = CreateNavigator();
            navigator.CycleNext();
            string? chosen = navigator.SelectedId;
            _reader.Announced.Clear();

            Assert.True(navigator.TryReadSpots(PeopleOnly, _spots, out _));
            Assert.Equal(3, _spots.Count);
            navigator.AnnounceCurrent();

            Assert.Equal(chosen, navigator.SelectedId);
            Assert.NotNull(chosen);
            Assert.Single(_reader.Announced);
        }

        [Fact]
        public void A_source_that_fails_in_a_look_is_written_to_the_log_once_and_the_others_still_answer()
        {
            FillTheScene();
            _places.Throws = new InvalidOperationException("the scene is gone");
            MissionNavigator navigator = CreateNavigator();

            Assert.True(navigator.TryReadSpots(Everything, _spots, out _));
            _spots.Clear();
            Assert.True(navigator.TryReadSpots(Everything, _spots, out _));

            Assert.Equal(new[] { "companion", "guard", "looter", "mark" }, Ids);
            Assert.Single(_logSink.Entries, entry => entry.Level == LogLevel.Error);
            Assert.Contains("DeclaringSource", _logSink.Entries.Single(entry => entry.Level == LogLevel.Error).Message, StringComparison.Ordinal);
        }

        // ---- the read of the things whose sound is due ----------------------------------------------

        [Fact]
        public void Things_are_found_again_by_identity_as_they_stand_now_with_the_pose_now()
        {
            MissionNavigator navigator = AfterALookAtThePeople();
            _people.Targets[0] = new NavTarget("guard", "Prison Guard", 7f, 8f, 9f, NavTargetCategories.Hostile); // walked off, and drew a sword
            _player = new NavPlayerState(5f, 5f, 0f, facingX: 1f, facingY: 0f);

            Assert.True(navigator.TryFindSpots(new[] { "guard", "looter" }, _spots, out NavPlayerState player));

            Assert.Equal(new[] { "guard", "looter" }, Ids);
            NavSpot guard = _spots.Single(spot => spot.Id == "guard");
            Assert.Equal(7f, guard.X);
            Assert.Equal(8f, guard.Y);
            Assert.Equal(9f, guard.Z);
            Assert.Equal(NavTargetCategories.Hostile, guard.Kind); // the kind it is of now, wanted or not
            Assert.Equal(5f, player.X);
            Assert.Equal(1f, player.FacingX);
        }

        [Fact]
        public void A_source_of_bare_places_is_asked_once_for_all_its_things_that_are_due_and_not_for_whole_targets()
        {
            MissionNavigator navigator = AfterALookAtThePeople();

            navigator.TryFindSpots(new[] { "looter", "guard" }, _spots, out _);

            string[] asked = Assert.Single(_people.Found);
            Assert.Equal(new[] { "guard", "looter" }, asked.OrderBy(id => id, StringComparer.Ordinal));
            Assert.Equal(0, _people.Collected);
            Assert.Equal(0, _people.SpotsCollected);
        }

        [Fact]
        public void A_source_of_whole_targets_is_asked_once_for_all_its_things_that_are_due()
        {
            MissionNavigator navigator = AfterALookAtEverything();

            navigator.TryFindSpots(new[] { "door", "seat" }, _spots, out _);

            Assert.Equal(new[] { "door", "seat" }, Ids);
            Assert.Equal(1, _places.Collected);
        }

        [Fact]
        public void Only_the_sources_that_had_the_things_are_asked()
        {
            MissionNavigator navigator = AfterALookAtEverything();

            navigator.TryFindSpots(new[] { "door" }, _spots, out _);

            Assert.Equal(1, _places.Collected);
            Assert.Equal(0, _marks.Collected);
            Assert.Empty(_people.Found);
            Assert.Equal(0, _people.Collected + _people.SpotsCollected);
        }

        [Fact]
        public void A_thing_that_has_left_is_not_among_them_and_nothing_is_said()
        {
            MissionNavigator navigator = AfterALookAtEverything();
            _people.Targets.RemoveAll(target => target.Id == "guard");
            _places.Targets.RemoveAll(target => target.Id == "door");

            Assert.True(navigator.TryFindSpots(new[] { "guard", "looter", "door" }, _spots, out _));

            Assert.Equal(new[] { "looter" }, Ids);
            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void A_thing_that_was_in_no_look_is_not_found_and_no_source_is_asked_for_it()
        {
            MissionNavigator navigator = AfterALookAtThePeople();

            Assert.True(navigator.TryFindSpots(new[] { "door", "nobody" }, _spots, out _));

            Assert.Empty(_spots);
            Assert.Equal(0, _marks.Collected + _places.Collected + _people.Collected);
            Assert.Empty(_people.Found);
        }

        [Fact]
        public void What_the_last_look_left_out_is_not_found_after_it()
        {
            MissionNavigator navigator = AfterALookAtEverything();
            navigator.TryReadSpots(PeopleOnly, _spots, out _);
            ForgetWhatWasAsked();

            navigator.TryFindSpots(new[] { "door", "guard" }, _spots, out _);

            Assert.Equal(new[] { "guard" }, Ids);
            Assert.Equal(0, _places.Collected);
        }

        [Fact]
        public void Without_a_player_nothing_is_found_and_no_source_is_asked()
        {
            MissionNavigator navigator = AfterALookAtEverything();
            _player = null;

            Assert.False(navigator.TryFindSpots(new[] { "guard", "door" }, _spots, out _));

            Assert.Empty(_spots);
            Assert.Equal(0, _marks.Collected + _places.Collected + _people.Collected);
            Assert.Empty(_people.Found);
            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void A_source_that_fails_in_a_read_is_written_to_the_log_once_and_the_others_still_answer()
        {
            MissionNavigator navigator = AfterALookAtEverything();
            _people.Throws = new InvalidOperationException("the scene is gone");

            Assert.True(navigator.TryFindSpots(new[] { "guard", "door" }, _spots, out _));
            _spots.Clear();
            Assert.True(navigator.TryFindSpots(new[] { "guard", "door" }, _spots, out _));

            Assert.Equal(new[] { "door" }, Ids);
            Assert.Single(_logSink.Entries, entry => entry.Level == LogLevel.Error);
        }

        [Fact]
        public void A_player_whose_read_fails_is_written_to_the_log_once_however_often_pulses_ask()
        {
            FillTheScene();
            var navigator = new MissionNavigator(
                _reader,
                () => throw new InvalidOperationException("no pose"),
                new IMissionNavTargetSource[] { _marks, _places, _people },
                new LogService(_logSink),
                (x, y, pitch) => { });

            // Pulses look four times a second, and read in every frame in which a sound is due.
            for (int time = 0; time < 5; time++)
            {
                Assert.False(navigator.TryReadSpots(Everything, _spots, out _));
                Assert.False(navigator.TryFindSpots(new[] { "guard" }, _spots, out _));
            }

            string message = Assert.Single(_logSink.Entries, entry => entry.Level == LogLevel.Error).Message;
            Assert.StartsWith("Reading mission player state failed.", message, StringComparison.Ordinal);
            Assert.Contains("no pose", message, StringComparison.Ordinal);
            Assert.Empty(_spots);
            Assert.Equal(0, _marks.Collected + _places.Collected + _people.Collected + _people.SpotsCollected);
            Assert.Empty(_reader.Announced);
        }

        // ---- beside the sweep ----------------------------------------------------------------------

        [Fact]
        public void A_look_for_pulses_does_not_disturb_where_a_sweeps_things_are_found_again()
        {
            FillTheScene();
            MissionNavigator navigator = CreateNavigator();
            Assert.True(navigator.TryReadSurroundings(null, out _));

            Assert.True(navigator.TryReadSpots(PeopleOnly, _spots, out _));
            Assert.Equal(3, _spots.Count);

            Assert.True(navigator.TryReadThing("door", out _, out NavTarget door));
            Assert.Equal("door", door.Id);
        }

        [Fact]
        public void A_sweeps_look_does_not_disturb_where_the_things_of_pulses_are_found_again()
        {
            MissionNavigator navigator = AfterALookAtThePeople();
            _people.Targets.RemoveAll(target => target.Id == "companion");
            Assert.True(navigator.TryReadSurroundings(NavTargetCategories.Hostile, out _));
            ForgetWhatWasAsked();

            navigator.TryFindSpots(new[] { "guard" }, _spots, out _);

            Assert.Equal(new[] { "guard" }, Ids);
        }
    }
}
