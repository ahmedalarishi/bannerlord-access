using System.Collections.Generic;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What the player hears about their own body in a scene. Round 135 moved these words
    /// out of the scene's code as they were, so that a test holds every one of them: the
    /// horse, the weapon drawn, an item picked up or dropped, the stance, what Q reads, and
    /// the body's keys where the game does nothing.
    /// </summary>
    public class PlayerBodyWordsTests
    {
        private static readonly string?[] NoSlots = { null, null, null, null };

        /// <summary>A name the game can give that names nothing: none at all, an empty text, or blanks.</summary>
        public static TheoryData<string?> NoName => new TheoryData<string?> { null, "", "   " };

        // ---- the horse ----

        [Fact]
        public void Mounting_names_the_horse()
        {
            Assert.Equal("Mounted Sumpter Horse.", PlayerBodyWords.Mounted("Sumpter Horse"));
        }

        [Theory]
        [MemberData(nameof(NoName))]
        public void A_horse_without_a_name_is_mounted_without_one(string? name)
        {
            Assert.Equal("Mounted.", PlayerBodyWords.Mounted(name));
        }

        [Fact]
        public void Leaving_the_horse_is_one_word()
        {
            Assert.Equal("Dismounted.", PlayerBodyWords.Dismounted);
        }

        // ---- the weapon in hand ----

        [Fact]
        public void A_weapon_drawn_is_named()
        {
            Assert.Equal("Wielding Practice Sword.", PlayerBodyWords.Wielding("Practice Sword"));
        }

        /// <summary>It is no empty hand, as the mod said until round 149.</summary>
        [Theory]
        [MemberData(nameof(NoName))]
        public void A_weapon_without_a_name_is_a_weapon(string? name)
        {
            Assert.Equal("Wielding weapon.", PlayerBodyWords.Wielding(name));
        }

        // ---- items picked up and dropped ----

        [Fact]
        public void An_item_picked_up_is_named()
        {
            Assert.Equal("Picked up Bodkin Arrows.", PlayerBodyWords.ItemEvent(PlayerBodyWords.PickedUp, "Bodkin Arrows"));
        }

        [Fact]
        public void An_item_dropped_is_named()
        {
            Assert.Equal("Dropped Wooden Sword.", PlayerBodyWords.ItemEvent(PlayerBodyWords.Dropped, "Wooden Sword"));
        }

        [Theory]
        [MemberData(nameof(NoName))]
        public void An_item_without_a_name_is_an_item(string? name)
        {
            Assert.Equal("Picked up item.", PlayerBodyWords.ItemEvent(PlayerBodyWords.PickedUp, name));
        }

        // ---- the stance ----

        [Theory]
        [InlineData(false, false, "Standing, running.")]
        [InlineData(false, true, "Standing, walking.")]
        [InlineData(true, false, "Crouching, running.")]
        [InlineData(true, true, "Crouching, walking.")]
        public void The_stance_says_both_halves(bool crouching, bool walking, string expected)
        {
            Assert.Equal(expected, PlayerBodyWords.Stance(crouching, walking));
        }

        // ---- the keys where the game does nothing ----

        [Fact]
        public void The_keys_answers_are_their_own_words()
        {
            Assert.Equal("Nothing to drop.", PlayerBodyWords.NothingToDrop);
            Assert.Equal("You are down. The battle continues.", PlayerBodyWords.YouAreDown(battleIsOver: false));
            Assert.Equal("You are down. The battle is over.", PlayerBodyWords.YouAreDown(battleIsOver: true));
            Assert.Equal("Nothing in reach.", PlayerBodyWords.NothingInReach);
            Assert.Equal("Pickup failed.", PlayerBodyWords.PickupFailed);
            Assert.Equal("No weapons carried.", PlayerBodyWords.NoWeaponsCarried);
        }

        // ---- Q: the hands and what is carried ----

        [Fact]
        public void Empty_hands_and_empty_slots_carry_nothing()
        {
            Assert.Equal("Hands empty. Carrying nothing.", Equipment(slots: NoSlots));
        }

        [Fact]
        public void Both_hands_and_the_slots_are_read_in_that_order()
        {
            Assert.Equal(
                "Wielding Practice Sword. Offhand: Board Shield. Carrying: Wooden Sword.",
                Equipment(main: "Practice Sword", offhand: "Board Shield", slots: new[] { "Practice Sword", "Board Shield", "Wooden Sword", null }));
        }

        [Fact]
        public void What_is_carried_is_listed_with_commas()
        {
            Assert.Equal(
                "Hands empty. Carrying: Wooden Sword, Hunting Bow.",
                Equipment(slots: new[] { "Wooden Sword", null, "Hunting Bow", null }));
        }

        [Fact]
        public void A_weapon_in_hand_without_more_to_carry_says_nothing_of_the_slots()
        {
            Assert.Equal("Wielding Practice Sword.", Equipment(main: "Practice Sword", slots: new[] { "Practice Sword", null, null, null }));
        }

        [Fact]
        public void An_offhand_alone_says_nothing_of_the_slots()
        {
            Assert.Equal("Hands empty. Offhand: Board Shield.", Equipment(offhand: "Board Shield", slots: new[] { "Board Shield", null, null, null }));
        }

        [Fact]
        public void More_than_one_left_of_what_is_in_hand_is_counted()
        {
            Assert.Equal("Wielding Javelin, 3 remaining.", Equipment(main: "Javelin", mainAmount: 3, slots: new[] { "Javelin", null, null, null }));
        }

        [Fact]
        public void One_left_is_not_counted()
        {
            Assert.Equal("Wielding Javelin.", Equipment(main: "Javelin", mainAmount: 1, slots: new[] { "Javelin", null, null, null }));
        }

        [Fact]
        public void Of_two_alike_only_the_one_in_hand_leaves_the_list()
        {
            Assert.Equal(
                "Wielding Javelin. Carrying: Javelin.",
                Equipment(main: "Javelin", slots: new[] { "Javelin", "Javelin", null, null }));
        }

        [Fact]
        public void Slots_without_a_name_are_left_out()
        {
            Assert.Equal("Hands empty. Carrying: Wooden Sword.", Equipment(slots: new[] { " ", null, "Wooden Sword", "" }));
        }

        [Fact]
        public void Something_in_hand_without_a_name_is_a_weapon_or_an_item()
        {
            Assert.Equal(
                "Wielding weapon. Offhand: item.",
                PlayerBodyWords.Equipment(mainHeld: true, mainName: null, mainAmount: 1, offhandHeld: true, offhandName: null, slots: NoSlots));
        }

        private static string Equipment(IReadOnlyList<string?> slots, string? main = null, int mainAmount = 1, string? offhand = null)
        {
            return PlayerBodyWords.Equipment(main != null, main, mainAmount, offhand != null, offhand, slots);
        }
    }
}
