using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What the smithy's Forge tab says about a weapon (round 122): after a key only what it
    /// changed, each number with its difference, which is the owner's choice; and all numbers
    /// in one line for F1. The difference is worked out from the texts on the screen, so it
    /// never disagrees with the numbers that were heard.
    /// </summary>
    public static class WeaponDesignLine
    {
        private const string NothingChanged = "Nothing changed.";

        /// <param name="kind">The piece whose own row the key was pressed on ("Blade"), which needs no name; null for any other row.</param>
        public static string Change(WeaponDesignState before, WeaponDesignState after, string? kind)
        {
            if (before.WeaponType != after.WeaponType)
            {
                return WholeDesign(after);
            }

            var said = new List<string>();
            foreach (DesignPiece piece in after.Pieces)
            {
                AddPiece(said, before.Pieces.Find(old => old.Kind == piece.Kind), piece, piece.Kind == kind);
            }

            // Before the numbers, which a player who steps on to the next piece cuts off.
            string? button = ButtonChange(after.ForgeLabel, before.ForgeOff, after.ForgeOff);
            if (button != null)
            {
                said.Add(button);
            }

            if (after.Usage != before.Usage && after.Usage.Length > 0)
            {
                said.Add($"{after.Usage}, {RowWords.Selected()}");
            }

            AddNumbers(said, before.Numbers, after.Numbers);
            said.AddRange(after.Flags.Except(before.Flags).Select(flag => $"{flag}, new"));
            said.AddRange(before.Flags.Except(after.Flags).Select(flag => $"{flag}, gone"));
            AddNumbers(said, One(before.Difficulty), One(after.Difficulty));
            if (after.Warning != before.Warning && after.Warning.Length > 0)
            {
                said.Add(after.Warning);
            }

            return said.Count == 0 ? NothingChanged : Close(said);
        }

        /// <summary>
        /// What a change did to the big button: "Forge, enabled", or "Forge, disabled: " and
        /// the game's reason. Null where it stayed as it was.
        /// </summary>
        /// <param name="offBefore">What was said of the button while it was off (WeaponDesignState.ForgeOff); null while it was on.</param>
        public static string? ButtonChange(string label, string? offBefore, string? offAfter) =>
            offBefore == offAfter ? null : offAfter ?? $"{label}, enabled";

        /// <summary>The weapon and all its numbers in one line, with what it takes of the materials.</summary>
        public static string AllNumbers(WeaponDesignState state) => Close(Compose(state, withPieces: false));

        /// <summary>The weapon, its pieces and all its numbers: a design the player has not heard yet.</summary>
        public static string WholeDesign(WeaponDesignState state) => Close(Compose(state, withPieces: true));

        /// <summary>A number with what an order wants of it, as its row and F1 say it: "94 of 100, not met".</summary>
        public static string ValueText(DesignNumber number) =>
            number.Target == null ? number.Value : $"{number.Value} of {number.Target}, {Met(number)}";

        private static List<string> Compose(WeaponDesignState state, bool withPieces)
        {
            var said = new List<string> { Listed(new[] { state.WeaponType, state.Usage }) };
            if (withPieces)
            {
                foreach (DesignPiece piece in state.Pieces)
                {
                    said.Add($"{piece.Kind}: {piece.Text}");
                    if ((piece.Size ?? 100) != 100)
                    {
                        said.Add(SizeText(piece));
                    }
                }
            }

            said.Add(Listed(state.Numbers.Select(number => $"{number.Label} {ValueText(number)}")));
            said.Add(Listed(One(state.Difficulty).Concat(One(state.OrderDifficulty)).Concat(One(state.Smithing))
                .Select(number => $"{number.Label} {number.Value}")));
            if (!withPieces)
            {
                said.Add(Listed(state.Materials));
            }

            said.Add(state.Warning);
            said.Add(state.ForgeOff ?? string.Empty);
            said.RemoveAll(part => part.Length == 0);
            return said;
        }

        private static void AddPiece(List<string> said, DesignPiece? old, DesignPiece piece, bool onItsOwnRow)
        {
            bool changed = old?.Id != piece.Id;
            if (changed)
            {
                said.Add(onItsOwnRow ? piece.Text : $"{piece.Kind}: {piece.Text}");
            }

            if (piece.Size != null && (old?.Size ?? 100) != piece.Size)
            {
                said.Add(onItsOwnRow && !changed ? $"{piece.Size} percent" : SizeText(piece));
            }
        }

        private static string SizeText(DesignPiece piece) => $"{piece.Kind} size {piece.Size} percent";

        private static void AddNumbers(List<string> said, List<DesignNumber> before, List<DesignNumber> after)
        {
            foreach (DesignNumber number in after)
            {
                DesignNumber? old = before.Find(candidate => candidate.Label == number.Label);
                if (old?.Value != number.Value)
                {
                    string change = old == null ? ", new" : Difference(old.Value, number.Value);
                    string met = number.Target == null ? string.Empty : $", {Met(number)}";
                    said.Add($"{number.Label} {number.Value}{change}{met}");
                }
            }

            said.AddRange(before
                .Where(old => !after.Exists(number => number.Label == old.Label))
                .Select(old => $"{old.Label}, gone"));
        }

        /// <summary>", plus 6" or ", minus 0.10", with as many decimals as the longer of the two; empty where one of them is no number.</summary>
        private static string Difference(string before, string after)
        {
            if (!TryRead(before, out decimal old) || !TryRead(after, out decimal now))
            {
                return string.Empty;
            }

            // A decimal keeps the places it was written with, and a difference the longer ones: 1.15 from 1.25 is 0.10.
            string size = Math.Abs(now - old).ToString(CultureInfo.InvariantCulture);
            return now > old ? $", plus {size}" : $", minus {size}";
        }

        /// <summary>The game writes its numbers in the computer's own way, with a point or with a comma.</summary>
        private static bool TryRead(string text, out decimal number) => decimal.TryParse(
            text.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number);

        private static string Met(DesignNumber number) => number.IsMet ? "met" : "not met";

        private static List<DesignNumber> One(DesignNumber? number) =>
            number == null ? new List<DesignNumber>() : new List<DesignNumber> { number };

        private static string Listed(IEnumerable<string> parts) => string.Join(", ", parts.Where(part => part.Length > 0));

        /// <summary>
        /// The sentences as one line with a period at its end, unless its last text ends in a full
        /// stop or an exclamation mark already, the game's own in Japanese and Chinese too (round 132).
        /// </summary>
        private static string Close(List<string> sentences)
        {
            string line = Sentences.Join(sentences);
            char last = line.Length == 0 ? ' ' : line[line.Length - 1];
            return SentenceMarks.IsFullStop(last) || SentenceMarks.IsExclamationMark(last) ? line : line + ".";
        }
    }
}
