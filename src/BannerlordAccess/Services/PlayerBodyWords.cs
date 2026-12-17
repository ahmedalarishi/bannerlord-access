using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What the player hears about their own body in a scene: the horse mounted and left
    /// (round 95), the weapon drawn, an item picked up or dropped, the stance after Z, what
    /// Q reads, and the answers of the body's keys where the game itself does nothing. The
    /// words are older; round 135 moved them here from the scene's code, as they were.
    /// </summary>
    public static class PlayerBodyWords
    {
        /// <summary>The horse left, by a dismount or a throw: the game says nothing of either.</summary>
        public const string Dismounted = "Dismounted.";

        /// <summary>The main hand holds nothing any more.</summary>
        public const string HandsEmpty = "Hands empty.";

        /// <summary>G with empty hands.</summary>
        public const string NothingToDrop = "Nothing to drop.";

        /// <summary>A key of the body pressed after the player's fall; the orders and the arrows keep working while the battle goes on.</summary>
        public static string YouAreDown(bool battleIsOver) =>
            battleIsOver ? "You are down. The battle is over." : "You are down. The battle continues.";

        /// <summary>P with nothing on the ground within reach.</summary>
        public const string NothingInReach = "Nothing in reach.";

        /// <summary>P where the game's own pick-up failed.</summary>
        public const string PickupFailed = "Pickup failed.";

        /// <summary>B with no weapon in any of the four slots.</summary>
        public const string NoWeaponsCarried = "No weapons carried.";

        /// <summary>The first word of an item the player picked up: <see cref="ItemEvent"/>.</summary>
        public const string PickedUp = "Picked up";

        /// <summary>The first word of an item the player dropped: <see cref="ItemEvent"/>.</summary>
        public const string Dropped = "Dropped";

        /// <summary>The horse mounted, by its name where the game gives one.</summary>
        public static string Mounted(string? mount) =>
            string.IsNullOrWhiteSpace(mount) ? "Mounted." : $"Mounted {mount}.";

        /// <summary>The weapon that came into the main hand, by its name where the game gives one.</summary>
        public static string Wielding(string? name) =>
            $"Wielding {(string.IsNullOrWhiteSpace(name) ? "weapon" : name)}.";

        /// <summary>An item picked up or dropped, by its name, else "item".</summary>
        /// <param name="verb"><see cref="PickedUp"/> or <see cref="Dropped"/>.</param>
        /// <param name="name">The item's name, as the game gives it.</param>
        public static string ItemEvent(string verb, string? name) =>
            $"{verb} {(string.IsNullOrWhiteSpace(name) ? "item" : name)}.";

        /// <summary>The stance after Z or CapsLock: crouching or standing, and walking or running.</summary>
        public static string Stance(bool crouching, bool walking) =>
            $"{(crouching ? "Crouching" : "Standing")}, {(walking ? "walking" : "running")}.";

        /// <summary>
        /// Q, the hands and the four weapon slots: "Wielding Practice Sword. Offhand: Board
        /// Shield. Carrying: Wooden Sword." A sheathed weapon is seen, not heard, and the
        /// training field takes weapons away outside its rack trainings, so "Carrying
        /// nothing." is news too. What is in a hand is also in a slot, and is said once, in
        /// its hand; of two alike, one stays in the list.
        /// </summary>
        /// <param name="mainHeld">Whether the main hand holds something.</param>
        /// <param name="mainName">Its name, or null where the game gives none: "weapon" then.</param>
        /// <param name="mainAmount">How many of it are left, such as arrows or javelins; only more than one is said.</param>
        /// <param name="offhandHeld">Whether the other hand holds something.</param>
        /// <param name="offhandName">Its name, or null where the game gives none: "item" then.</param>
        /// <param name="slots">What is in each weapon slot, by name; null or blank where a slot is empty or nameless.</param>
        public static string Equipment(
            bool mainHeld, string? mainName, int mainAmount, bool offhandHeld, string? offhandName, IEnumerable<string?> slots)
        {
            var carried = new List<string>();
            foreach (string? slot in slots)
            {
                if (!string.IsNullOrWhiteSpace(slot))
                {
                    carried.Add(slot!);
                }
            }

            if (mainHeld)
            {
                carried.Remove(mainName ?? string.Empty);
            }

            if (offhandHeld)
            {
                carried.Remove(offhandName ?? string.Empty);
            }

            string mainText = mainHeld ? $"Wielding {mainName ?? "weapon"}" : "Hands empty";
            if (mainHeld && mainAmount > 1)
            {
                mainText += $", {mainAmount} remaining";
            }

            string offhandText = offhandHeld ? $" Offhand: {offhandName ?? "item"}." : string.Empty;
            string carriedText = carried.Count > 0
                ? $" Carrying: {string.Join(", ", carried)}."
                : (!mainHeld && !offhandHeld ? " Carrying nothing." : string.Empty);
            return $"{mainText}.{offhandText}{carriedText}";
        }
    }
}
