using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.PrivacyScan.Core;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// Every rule knows how short a line can be and still hold one of its findings, and a
    /// shorter line is not examined for it (round 115). A program read as text falls apart
    /// into a million fragments of one or two characters; running every rule over each of
    /// them was most of the scan's time.
    ///
    /// The danger is a length set too high: findings in shorter lines would vanish without
    /// a word. So each rule's shortest possible finding stands here, worked out from its
    /// pattern and from what its filter lets through, and it has to be found. Its length is
    /// the rule's minimum: one more, and the sample is missed and this test fails.
    /// </summary>
    public class RuleLengthTests
    {
        internal static readonly IReadOnlyDictionary<string, string> Shortest = new Dictionary<string, string>
        {
            // A fine-grained token is shorter than the classic kind: 11 + 22, against 4 + 36.
            ["github-token"] = "github" + "_pat_" + Sample.Mixed(22),
            ["anthropic-key"] = "sk" + "-ant-" + Sample.Mixed(24),
            ["openai-key"] = "sk" + "-" + Sample.Mixed(32),
            ["aws-access-key"] = "AK" + "IA" + Sample.Upper(16),
            ["google-api-key"] = "AI" + "za" + Sample.Mixed(35),
            ["slack-token"] = "xo" + "xb-" + Sample.Mixed(10),
            ["stripe-key"] = "sk" + "_live_" + Sample.Mixed(16),
            ["nuget-key"] = "oy" + "2" + Sample.Lower(43),
            ["private-key"] = "-----BEGIN " + "PRIVATE KEY-----",
            ["web-token"] = "ey" + "J" + Sample.Mixed(8) + "." + "ey" + "J" + Sample.Mixed(8) + "." + Sample.Mixed(8),

            // A two-letter scheme, a one-letter user, a one-letter password, a one-letter host.
            ["address-with-password"] = "ab" + "://u:p@h",

            // The shortest name is "token"; a quoted value of twelve beats a bare one of sixteen.
            ["named-secret"] = "tok" + "en='" + Sample.Mixed(12) + "'",
            ["authorization-header"] = "authoriz" + "ation:basic " + Sample.Mixed(16),
            ["account-folder"] = Sample.Windows('c', "Users", "q"),
            ["home-folder"] = Sample.Home("q"),
            ["email"] = Sample.Mail("a", "b.cd"),
            ["steam-id"] = "7656" + "119" + "1234567890",
            ["steam-account-folder"] = "user" + "data/123",
            ["windows-sid"] = "S-1-5-" + "21-12345-12345-12345-123",

            // Its filter wants a first folder of two letters at least.
            ["machine-folder"] = Sample.Windows('e', "ab"),
            ["cloud-folder"] = "Drop" + "box/a",

            // The pattern looks at the character after the share's host: the line needs it.
            ["network-share"] = Sample.Back + Sample.Back + "ab" + Sample.Back + "c",
            ["ip-address"] = Sample.Address(1, 2, 3, 4),
            ["network-card-address"] = Sample.CardAddress,
        };

        public static IEnumerable<object[]> RuleIds() => Shortest.Keys.Select(id => new object[] { id });

        [Fact]
        public void Every_rule_has_its_shortest_finding_here()
        {
            Assert.Equal(
                RuleCatalog.Standard.Select(rule => rule.Id).OrderBy(id => id, StringComparer.Ordinal),
                Shortest.Keys.OrderBy(id => id, StringComparer.Ordinal));
        }

        [Theory]
        [MemberData(nameof(RuleIds))]
        public void A_rules_shortest_finding_is_found_and_its_length_is_the_rules_minimum(string id)
        {
            string sample = Shortest[id];
            Rule rule = RuleCatalog.Standard.Single(candidate => candidate.Id == id);

            Assert.Contains(new TextScanner(RuleCatalog.Standard).ScanText(sample, "a test"), hit => hit.Hit.Rule.Id == id);
            Assert.Equal(sample.Length, rule.MinimumLength);
        }

        [Fact]
        public void A_line_shorter_than_a_rules_minimum_is_not_examined_for_it()
        {
            var rule = new Rule("any", "any character", Severity.Review, ".", minimumLength: 3);

            Assert.Empty(rule.Find("ab"));
            Assert.Equal(3, rule.Find("abc").Count());
        }

        [Fact]
        public void A_rule_that_declares_no_minimum_examines_every_line()
        {
            var rule = new Rule("any", "any character", Severity.Review, ".");

            Assert.Equal(1, rule.MinimumLength);
            Assert.Single(rule.Find("a"));
        }

        [Fact]
        public void A_line_must_hold_a_hint_so_the_shortest_hint_is_a_minimum_too()
        {
            var rule = new Rule("word", "a word", Severity.Review, "[0-9]", hints: new[] { "needle", "pin" });

            Assert.Equal(3, rule.MinimumLength);
        }

        [Fact]
        public void A_sign_will_do_in_the_place_of_a_hint_so_no_hint_is_a_minimum_beside_one()
        {
            var rule = new Rule("word", "a word", Severity.Review, "7", hints: new[] { "needle" }, signs: new[] { "7" });

            Assert.Equal(1, rule.MinimumLength);
        }

        [Fact]
        public void A_scanner_passes_over_lines_too_short_for_every_rule_and_counts_them_still()
        {
            var rule = new Rule("any", "any character", Severity.Review, "[a-z]+", minimumLength: 3);
            var scanner = new TextScanner(new[] { rule });

            List<TextHit> hits = scanner.ScanText("ab\nabc\nx\nabcd", "a test").ToList();

            Assert.Equal(new[] { 2, 4 }, hits.Select(hit => hit.Line).ToArray());
        }
    }
}
