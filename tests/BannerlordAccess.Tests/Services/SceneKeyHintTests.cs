using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The line a scene with navigation targets begins with, once: that navigation is there, and
    /// the scene's keys. It is said when the player can use them. Round 149, from a log: three
    /// scenes began with a talk, and the line was said into it, twice because the talk came up in
    /// the frame after the line.
    /// </summary>
    public class SceneKeyHintTests
    {
        private const float Frame = 0.016f;

        private readonly FakeLogSink _sink = new FakeLogSink();

        private SceneKeyHint Hint(bool forOneTalk = false) => new SceneKeyHint(new LogService(_sink), forOneTalk);

        /// <summary>How many seconds of such frames pass until the line is said; null where it is not said in all of them.</summary>
        private static double? SaidAfter(SceneKeyHint hint, double seconds, bool screenInFront = false, bool targets = true)
        {
            for (double passed = 0; passed <= seconds; passed += Frame)
            {
                if (hint.IsDue(Frame, screenInFront, () => targets))
                {
                    return passed;
                }
            }

            return null;
        }

        [Fact]
        public void The_hint_says_navigation_is_there_and_names_its_keys()
        {
            Assert.Equal(
                "Navigation available. Brackets cycle targets. Shift brackets, categories. "
                + "M snaps you onto the walking path. Comma faces the target directly. "
                + "Period repeats the directions. Slash plays what is around you, Shift Slash only enemies. Arrows turn the view. "
                + "P picks up. B wields next weapon. Q reads equipment.",
                SceneKeyHint.Line(new KeyBindings(KeyActions.All)));
        }

        /// <summary>
        /// Round 153: the hint names the keys the player chose. A sentence about one key puts
        /// the player's in its place; one about two says the row of each, as the Controls tab
        /// does; an action without a key is left out.
        /// </summary>
        [Fact]
        public void The_hint_names_the_keys_the_player_chose()
        {
            var keys = new KeyBindings(KeyActions.All);
            keys.Choose(keys.Choices
                .With(SceneActions.NextTarget.Slots[0], Key.F10)
                .With(SceneActions.TurnToPath.Slots[0], KeyChord.Ctrl(Key.K))
                .WithNoKey(SceneActions.PickUp.Slots[0]));

            Assert.Equal(
                "Navigation available. Next target: F10. Previous target: left bracket. Shift brackets, categories. "
                + "Ctrl plus K snaps you onto the walking path. Comma faces the target directly. "
                + "Period repeats the directions. Slash plays what is around you, Shift Slash only enemies. Arrows turn the view. "
                + "B wields next weapon. Q reads equipment.",
                SceneKeyHint.Line(keys));
        }

        [Fact]
        public void It_is_said_once_when_the_scene_has_stood_for_half_a_second()
        {
            SceneKeyHint hint = Hint();

            Assert.InRange(SaidAfter(hint, 2) ?? 0, 0.49, 0.53);
            Assert.Null(SaidAfter(hint, 60));
        }

        [Fact]
        public void A_talk_that_comes_up_a_frame_later_is_not_spoken_into_and_its_end_starts_the_half_second()
        {
            SceneKeyHint hint = Hint();

            Assert.False(hint.IsDue(Frame, false, () => true));
            Assert.Null(SaidAfter(hint, 60, screenInFront: true));
            Assert.InRange(SaidAfter(hint, 2) ?? 0, 0.49, 0.53);
        }

        [Fact]
        public void The_quiet_before_a_talk_is_not_counted_behind_it()
        {
            SceneKeyHint hint = Hint();

            Assert.Null(SaidAfter(hint, 0.4));
            Assert.Null(SaidAfter(hint, 10, screenInFront: true));
            Assert.InRange(SaidAfter(hint, 2) ?? 0, 0.49, 0.53);
        }

        /// <summary>The frame in which a scene comes up can be a long one: the load is in it.</summary>
        [Fact]
        public void The_first_frames_length_is_not_counted()
        {
            SceneKeyHint hint = Hint();

            Assert.False(hint.IsDue(3f, false, () => true));
            Assert.InRange(SaidAfter(hint, 2) ?? 0, 0.46, 0.53);
        }

        [Fact]
        public void Targets_that_are_made_a_little_later_are_waited_for()
        {
            SceneKeyHint hint = Hint();

            Assert.Null(SaidAfter(hint, 4, targets: false));
            Assert.Equal(0, SaidAfter(hint, 1));
        }

        [Fact]
        public void Without_targets_it_gives_up_after_five_seconds_and_the_log_has_it()
        {
            SceneKeyHint hint = Hint();

            Assert.Null(SaidAfter(hint, 30, screenInFront: true, targets: false));
            Assert.Empty(_sink.Entries);
            Assert.Null(SaidAfter(hint, 6, targets: false));

            Assert.Single(_sink.Entries, entry => entry.Message.Contains("no targets"));
            Assert.Null(SaidAfter(hint, 60));
        }

        [Fact]
        public void A_scene_for_one_talk_only_never_has_it()
        {
            Assert.Null(SaidAfter(Hint(forOneTalk: true), 60));
            Assert.Empty(_sink.Entries);
        }
    }
}
