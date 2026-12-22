using System;
using System.Text.RegularExpressions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// How many troops a party has, as the game's tooltips on the campaign map write it, in words:
    /// "(45+3w)" is "45, 3 wounded". The game builds the number in three places of its code (v1.5.7:
    /// PartyBaseHelper.GetPartySizeText, CampaignUIHelper.GetPartyNameplateText and
    /// TooltipRefresherCollection), with and without spaces and parentheses, and with a letter or a
    /// word for the wounded that each language has of its own. So the form is matched, and no letter.
    ///
    /// Where a party is in sight and not counted, the game sets question marks for the number, and
    /// how many there are tells its size. Its own rules count everyone who comes into sight
    /// (DefaultMapVisibilityModel), so that is rare. This is the one place that knows where marks
    /// are a size: only behind the words for troops and for prisoners. Everywhere else, behind a
    /// party's ships too, they stand for a number that is not known at all.
    /// </summary>
    internal sealed class TroopNumbers
    {
        /// <summary>What one, two, three and four marks stand for (PartyBaseHelper.GetPartySizeText).</summary>
        private static readonly string[] SizeByMarks = { "up to 10", "up to 100", "up to 1000", "more than 1000" };

        /// <summary>Those fit to fight, then a plus and the wounded with their letter. Or question marks alone.</summary>
        private const string Size =
            @"(?:(?<fit>\d[\d.,]*\p{L}{0,3})(?:\s*\+\s*(?<wounded>\d+)\s*\p{L}[\p{L}.]*)?|(?<hidden>\?+))";

        private static readonly Regex Alone = new Regex(@"^\s*(?:" + Size + @"|\(" + Size + @"\))\s*$", RegexOptions.Compiled);

        /// <summary>"Troops (420+12w) + ?": a battle's side, with a mark at its end for a party whose number is hidden.</summary>
        private static readonly Regex BehindItsWord = new Regex(
            @"^\s*(?<word>[^\d\s(](?:.*[^\d\s])?)\s*\(" + Size + @"\)(?<more>\s*\+\s*\?+)?\s*$", RegexOptions.Compiled);

        private readonly string[] _labels;

        /// <param name="labels">
        /// The words behind which question marks are a size: the game's own in front of a party's
        /// number, "Troops" and "Prisoners", in its language.
        /// </param>
        internal TroopNumbers(params string[] labels)
        {
            _labels = labels;
        }

        /// <summary>The cell in words where it is such a number; every other cell as it is.</summary>
        /// <param name="label">What stands in front of the cell in its row, empty for nothing.</param>
        internal string InWords(string label, string cell)
        {
            Match number = Alone.Match(cell);
            if (number.Success)
            {
                return Say(number, marksTellTheSize: Array.IndexOf(_labels, label) >= 0);
            }

            Match labelled = BehindItsWord.Match(cell);
            if (!labelled.Success)
            {
                return cell;
            }

            string more = labelled.Groups["more"].Success ? ", plus unknown" : string.Empty;
            return $"{labelled.Groups["word"].Value} {Say(labelled, marksTellTheSize: false)}{more}";
        }

        private static string Say(Match number, bool marksTellTheSize)
        {
            Group hidden = number.Groups["hidden"];
            if (hidden.Success)
            {
                string unknown = MaskedValue.InWords(hidden.Value);
                return marksTellTheSize && hidden.Length <= SizeByMarks.Length
                    ? $"{unknown}, {SizeByMarks[hidden.Length - 1]}"
                    : unknown;
            }

            Group wounded = number.Groups["wounded"];
            string fit = number.Groups["fit"].Value;
            return wounded.Success ? $"{fit}, {wounded.Value} wounded" : fit;
        }
    }
}
