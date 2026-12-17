using System.Collections.Generic;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Round 149, from a session's log: a shield taken from a rack had the sword named a second
    /// time, and "Hands empty." was said between two weapons and before a body's first one. The
    /// game has one event for both hands, and the hand is empty for a tenth of a second while
    /// it goes from one weapon to the next.
    /// </summary>
    public class MainHandNoticeTests
    {
        private const double Frame = 0.016;

        private static readonly object Sword = new object();
        private static readonly object Crossbow = new object();

        private readonly MainHandNotice _notice = new MainHandNotice();
        private object _body = new object();
        private int _namesAsked;

        private string? Holds(object weapon, int slot = 0, string? name = "Iron Arming Sword", double seconds = Frame)
        {
            return _notice.Look(seconds, _body, hasWeapon: true, slot, weapon, () =>
            {
                _namesAsked++;
                return name;
            });
        }

        private string? IsEmpty(double seconds = Frame) => _notice.Look(seconds, _body, hasWeapon: false, -1, null, () => null);

        /// <summary>Everything that is said while the hand is empty for so long, frame by frame.</summary>
        private List<string> IsEmptyFor(double seconds)
        {
            var said = new List<string>();
            for (double passed = 0; passed < seconds; passed += Frame)
            {
                string? line = IsEmpty();
                if (line != null)
                {
                    said.Add(line);
                }
            }

            return said;
        }

        [Fact]
        public void A_weapon_that_comes_into_the_hand_is_named()
        {
            Assert.Equal("Wielding Iron Arming Sword.", Holds(Sword));
        }

        /// <summary>What the other hand does is no change of this one: that was the fault.</summary>
        [Fact]
        public void A_weapon_that_stays_in_the_hand_is_not_named_again()
        {
            Holds(Sword);

            Assert.Null(Holds(Sword));
            Assert.Null(Holds(Sword));
            Assert.Equal(1, _namesAsked);
        }

        [Fact]
        public void Hands_that_are_empty_from_the_start_are_no_news()
        {
            Assert.Empty(IsEmptyFor(2));

            Assert.Equal("Wielding Iron Arming Sword.", Holds(Sword));
        }

        /// <summary>The log has 0.10 and 0.13 seconds from one weapon to the next.</summary>
        [Fact]
        public void Between_two_weapons_only_the_new_one_is_said()
        {
            Holds(Sword);

            Assert.Empty(IsEmptyFor(0.13));
            Assert.Equal("Wielding Simple Light Crossbow.", Holds(Crossbow, 1, "Simple Light Crossbow"));
        }

        [Fact]
        public void One_weapon_right_after_the_other_is_named()
        {
            Holds(Sword);

            Assert.Equal("Wielding Simple Light Crossbow.", Holds(Crossbow, 1, "Simple Light Crossbow"));
        }

        [Fact]
        public void Hands_that_stay_empty_are_said_once()
        {
            Holds(Sword);

            Assert.Empty(IsEmptyFor(MainHandNotice.EmptyForGood - 2 * Frame));
            Assert.Equal(new[] { "Hands empty." }, IsEmptyFor(5));
        }

        /// <summary>Each time anew: the moment of one change is not counted towards the next.</summary>
        [Fact]
        public void Two_short_moments_do_not_add_up()
        {
            Holds(Sword);
            IsEmptyFor(0.2);
            Holds(Crossbow, 1, "Simple Light Crossbow");

            Assert.Empty(IsEmptyFor(0.2));
        }

        [Fact]
        public void The_same_weapon_back_within_the_moment_is_no_news()
        {
            Holds(Sword);
            IsEmptyFor(0.13);

            Assert.Null(Holds(Sword));
        }

        [Fact]
        public void The_same_weapon_after_empty_hands_is_named_again()
        {
            Holds(Sword);
            Assert.Single(IsEmptyFor(1));

            Assert.Equal("Wielding Iron Arming Sword.", Holds(Sword));
        }

        /// <summary>A weapon that is picked up can take the place of the one in the hand.</summary>
        [Fact]
        public void Another_weapon_in_the_same_slot_is_named()
        {
            Holds(Sword);

            Assert.Equal("Wielding Simple Light Crossbow.", Holds(Crossbow, 0, "Simple Light Crossbow"));
        }

        /// <summary>Two bundles of the same javelins lie in two slots.</summary>
        [Fact]
        public void The_same_kind_from_another_slot_is_named()
        {
            Holds(Sword, 0, "Javelins");

            Assert.Equal("Wielding Javelins.", Holds(Sword, 1, "Javelins"));
        }

        /// <summary>An arena gives the player a new body for every round, often with the same weapon in the same slot.</summary>
        [Fact]
        public void Another_body_s_weapon_is_named_whatever_the_last_one_held()
        {
            Holds(Sword);
            _body = new object();

            Assert.Equal("Wielding Iron Arming Sword.", Holds(Sword));
        }

        [Fact]
        public void Another_body_s_empty_hands_are_no_news()
        {
            Holds(Sword);
            _body = new object();

            Assert.Empty(IsEmptyFor(2));
        }

        /// <summary>Until now a weapon without a name was said to be empty hands.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void A_weapon_without_a_name_is_still_a_weapon(string? name)
        {
            Assert.Equal("Wielding weapon.", Holds(Sword, 0, name));
        }
    }
}
