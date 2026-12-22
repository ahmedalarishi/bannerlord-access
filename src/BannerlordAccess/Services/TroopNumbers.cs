using System.Text.RegularExpressions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// How many troops a party has, as the game's tooltips on the campaign map write it, in words:
    /// "(45+3w)" is "45, 3 wounded". The game builds the number in three places of its code (v1.5.7:
    /// PartyBaseHelper.GetPartySizeText, CampaignUIHelper.GetPartyNameplateText and
    /// TooltipRefresherCollection), with and without spaces and parentheses, and with a letter or a
    /// word for the wounded that each language has of its own. So the form is matched, and no letter.
    /// </summary>
    internal static class TroopNumbers
    {
        /// <summary>Those fit to fight, then a plus and the wounded with their letter. Or question marks alone.</summary>
        private const string Size =
            @"(?:(?<fit>\d[\d.,]*\p{L}{0,3})(?:\s*\+\s*(?<wounded>\d+)\s*\p{L}[\p{L}.]*)?|(?<hidden>\?+))";

        private static readonly Regex Alone = new Regex(@"^\s*(?:" + Size + @"|\(" + Size + @"\))\s*$", RegexOptions.Compiled);

        /// <summary>"Troops (420+12w) + ?": a battle's side, with a mark at its end for a party whose number is hidden.</summary>
        private static readonly Regex BehindItsWord = new Regex(
            @"^\s*(?<word>[^\d\s(](?:.*[^\d\s])?)\s*\(" + Size + @"\)(?<more>\s*\+\s*\?+)?\s*$", RegexOptions.Compiled);

        /// <summary>The cell in words where it is such a number; every other cell as it is.</summary>
        internal static string InWords(string cell)
        {
            Match number = Alone.Match(cell);
            if (number.Success)
            {
                return Say(number);
            }

            Match labelled = BehindItsWord.Match(cell);
            if (!labelled.Success)
            {
                return cell;
            }

            string more = labelled.Groups["more"].Success ? ", plus unknown" : string.Empty;
            return $"{labelled.Groups["word"].Value} {Say(labelled)}{more}";
        }

        private static string Say(Match number)
        {
            if (number.Groups["hidden"].Success)
            {
                return MaskedValue.InWords(number.Groups["hidden"].Value);
            }

            Group wounded = number.Groups["wounded"];
            string fit = number.Groups["fit"].Value;
            return wounded.Success ? $"{fit}, {wounded.Value} wounded" : fit;
        }
    }
}
