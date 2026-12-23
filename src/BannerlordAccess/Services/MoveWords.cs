using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a press moved, in one short sentence: what was done, how many, and of what
    /// (round 147, the owner's choice). The number is what the screen lost, never what the key
    /// asked for. The game has no plural of a troop's name, so none is made up here.
    /// </summary>
    public static class MoveWords
    {
        internal const string NothingMoved = "Nothing moved.";

        /// <summary>
        /// "Moved one Imperial Archer.", "Moved 5 Grain to the discard pile.", and by the name
        /// alone where there is only one such thing: "Moved Gudra." Where nothing went, nothing
        /// is claimed.
        /// </summary>
        /// <param name="to">Where it went, for a place that matters; null elsewhere.</param>
        public static string Did(string verb, int count, string name, bool onlyOne = false, string? to = null)
        {
            if (count <= 0)
            {
                return NothingMoved;
            }

            string what = Thing(count, name, onlyOne);
            return to == null ? $"{verb} {what}." : $"{verb} {what} to {to}.";
        }

        /// <summary>The same for a press that moved several things at once: "Offered Sumpter Horse, 12 Grain." Null where it moved none.</summary>
        /// <param name="things">Each as <see cref="Thing"/> names it.</param>
        public static string? DidWith(string verb, IReadOnlyCollection<string> things) =>
            things.Count == 0 ? null : $"{verb} {string.Join(", ", things)}.";

        /// <summary>A thing with how many of it went: "one Grain", "12 Grain", and "Gudra" where there is only one such thing.</summary>
        public static string Thing(int count, string name, bool onlyOne) => onlyOne ? name : $"{HowMany(count)} {name}";

        /// <summary>
        /// What a key that moves everything moved: "All troops given." Where something is left
        /// that could go, both numbers: "15 troops given, 3 left." And what is worth knowing
        /// next, behind it, a sentence of its own.
        /// </summary>
        /// <param name="thing">What was moved, one of it: "troop".</param>
        /// <param name="done">What was done with it: "given".</param>
        /// <param name="count">How many went.</param>
        /// <param name="left">How many are left that could go; null where those who stay could not, and the number is said alone.</param>
        /// <param name="then">What is worth knowing next: "Yours: 1."</param>
        public static string Many(string thing, string done, int count, int? left, string? then = null)
        {
            if (count <= 0)
            {
                return NothingMoved;
            }

            string moved = left == 0
                ? $"All {thing}s {done}."
                : $"{(count == 1 ? $"One {thing}" : $"{count} {thing}s")} {done}{(left == null ? string.Empty : $", {left} left")}.";
            return then == null ? moved : $"{moved} {then}";
        }

        /// <summary>"Upgraded one to Imperial Archer."; without what they became where the troop has one way to go.</summary>
        public static string Upgraded(int count, string? to) =>
            to == null ? $"Upgraded {HowMany(count)}." : $"Upgraded {HowMany(count)} to {to}.";

        private static string HowMany(int count) => count == 1 ? "one" : $"{count}";
    }
}
