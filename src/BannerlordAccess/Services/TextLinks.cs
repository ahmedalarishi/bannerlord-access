using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The links in a text of the game's, each a name whose page a click opens, as the towns of a
    /// realm in a ruler's election (round 165). The game writes one as
    /// <c>&lt;a style="Link.Settlement" href="event:Settlement-town_V1"&gt;&lt;b&gt;Pravend&lt;/b&gt;&lt;/a&gt;</c>.
    /// A click hands on what stands behind the colon of the address, and an address of another
    /// shape as it stands (HyperlinkTexts and RichTextWidget, read from the game's code, v1.5.7).
    /// What stands between two links, such as a comma, belongs to neither.
    /// </summary>
    public static class TextLinks
    {
        private static readonly Regex Link = new Regex(
            "<a\\b[^>]*\\bhref=\"([^\"]*)\"[^>]*>(.*?)</a>", RegexOptions.Compiled | RegexOptions.Singleline);

        /// <summary>The links of a text, in their order; none where it has none.</summary>
        public static IReadOnlyList<(string Name, string Page)> In(string? text) =>
            Link.Matches(text ?? string.Empty).Cast<Match>()
                .Select(link => (TextSanitizer.Sanitize(link.Groups[2].Value), PageAt(link.Groups[1].Value)))
                .ToList();

        private static string PageAt(string address) =>
            address.Split(':') is { Length: 2 } parts ? parts[1] : address;
    }
}
