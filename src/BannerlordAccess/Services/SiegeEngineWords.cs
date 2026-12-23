using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The words for the list of a siege's engines and walls on the campaign map (round 163). What
    /// stands on a place, and how, is the game's. The names of the places are the mod's: the screen
    /// has a circle on the ground for an empty one, and no word. Pure, with tests.
    /// </summary>
    internal static class SiegeEngineWords
    {
        /// <summary>The list, and the row of the siege's menu that opens it.</summary>
        internal const string List = "Siege engines";

        internal const string Closed = "Siege engines closed.";

        // The list's three parts, each a heading.
        internal const string Own = "Your siege engines";
        internal const string Walls = "Walls";
        internal const string Enemy = "Enemy siege engines";

        /// <summary>A place without an engine (str_empty, v1.5.7).</summary>
        private static readonly GameText Empty = new GameText("XBIPqxA2", "Empty");

        /// <summary>The title of what the mouse shows over a wall (str_wall, v1.5.7).</summary>
        private static readonly GameText Wall = new GameText("6pNrNj93", "Wall");

        /// <summary>What the game says elsewhere to a player who may not choose (v1.5.7). A click on a place gets no answer from it.</summary>
        internal static readonly GameText NotInCommand = new GameText("1Hd19nq5", "You are not in command of this siege.");

        /// <summary>The game's name for a wall section among its kinds of places.</summary>
        internal const string WallKind = "WallSection";

        /// <summary>
        /// The kinds of places for engines, by the game's names for them (MapSiegePOIVM.POIType,
        /// v1.5.7), in the order in which the list has them. The game's own order follows the camera.
        /// </summary>
        private static readonly (string Kind, string Name)[] Places =
        {
            ("AttackerRamSiegeMachine", "Ram's place"),
            ("AttackerTowerSiegeMachine", "Tower's place"),
            ("AttackerRangedSiegeMachine", "Ranged place"),
            ("DefenderSiegeMachine", "Place"),
        };

        internal static IEnumerable<string> KindsOfPlaces => Places.Select(place => place.Kind);

        /// <summary>The list's keys. Who does not command hears of none that would do nothing.</summary>
        internal static string Hint(bool playerCommands) => KeyNames.In(playerCommands
            ? "Up and Down browse. Space on a place of yours chooses what is built there. {Period} reads more. Left goes back, Escape closes."
            : "Up and Down browse. {Period} reads more. Left or Escape closes.");

        /// <summary>A place's name, with its number where there are more of its kind: "Ram's place", "Tower's place 2".</summary>
        /// <param name="kind">One of <see cref="KindsOfPlaces"/>.</param>
        internal static string PlaceName(string kind, int number, int ofItsKind)
        {
            string name = Places.First(place => place.Kind == kind).Name;
            return ofItsKind > 1 ? $"{name} {number}" : name;
        }

        /// <summary>A place's row: "Ram's place: Battering Ram, In Progress: 40%, Currently Building", or "Ram's place: Empty".</summary>
        /// <param name="engine">The engine there, by the game's name of its kind; null for none.</param>
        internal static string Place(string name, string? engine, IEnumerable<string> howItStands) =>
            With(LabelValue.Join(name, engine ?? Words.Say(Empty)), howItStands);

        /// <summary>A wall section's row: "Wall 1, Hit Points: 85% (425 / 500)".</summary>
        internal static string WallSection(int number, IEnumerable<string> howItStands) => With($"{Words.Say(Wall)} {number}", howItStands);

        /// <summary>A kind of engine to choose, and how many of it lie in the reserve; no number for none, as on its button.</summary>
        internal static string ToChoose(string kind, int inReserve) => inReserve > 0 ? $"{kind}, {inReserve} in reserve" : kind;

        /// <summary>
        /// "Cancel" throws away an engine that is not finished, with all the work in it. The game does
        /// not ask, and the mod does (the owner's word). The number is the one that the game says of
        /// the engine, rounded as it rounds (MathF.Round, v1.5.7).
        /// </summary>
        internal static string AskFirst(string engine, float progress) =>
            $"This throws away the {engine}, {(int)Math.Round(progress * 100f)}% built. Enter does it, Escape keeps it.";

        private static string With(string first, IEnumerable<string> rest) => string.Join(", ", new[] { first }.Concat(rest));
    }
}
