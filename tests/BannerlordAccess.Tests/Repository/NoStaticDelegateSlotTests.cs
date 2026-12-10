using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// A static slot that one class fills and another calls is a wire nobody can see (round
    /// 132). The scene's behavior filled two: the order panel's reader for a screen of the
    /// catalog, and the choice for F for a patch. A scene's own state is now found through the
    /// game's scene, and everything else is handed over. A pattern, not a proof: it finds a
    /// static field or property of a Func or Action type that can be set.
    /// </summary>
    public class NoStaticDelegateSlotTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private const string Modifiers = @"^\s*(?:(?:public|internal|private|protected)\s+)*static\s+";
        private const string DelegateType = @"(?:System\.)?(?:Func|Action)\b(?:<[^;={]*>)?\??\s+\w+\s*";

        private static readonly Regex Slot = new Regex(
            Modifiers + @"(?!readonly\b|event\b)(?:volatile\s+)?" + DelegateType
            + @"(?:[;=]|\{\s*get;\s*(?:(?:private|internal|protected)\s+)?set;)");

        /// <summary>The static slots for a delegate in a piece of code, each as its line.</summary>
        internal static IEnumerable<string> SlotsIn(string code)
        {
            return code.Replace("\r\n", "\n").Split('\n')
                .Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal) && Slot.IsMatch(line))
                .Select(line => line.Trim());
        }

        [Fact]
        public void No_class_keeps_a_static_slot_for_a_delegate()
        {
            List<string> files = RepositoryTree.Files(Root, ".cs")
                .Where(name => name.StartsWith("src/BannerlordAccess/", StringComparison.Ordinal))
                .ToList();
            Assert.True(files.Count >= 200, $"Only {files.Count} source files of the mod were found.");

            Problems.AssertNone(files.SelectMany(name => SlotsIn(File.ReadAllText(RepositoryTree.FullPath(Root, name)))
                .Select(slot => $"{name}: {slot} is a static slot for a delegate. Hand the delegate to whoever calls it; a scene's own state is found through the game's scene.")));
        }

        // ---- the pattern finds one ----

        [Theory]
        [InlineData("        public static System.Func<string?>? DescribeOrderPanel { get; set; }")]
        [InlineData("        internal static Func<bool, NearbyInteractable?>? ChoiceProvider;")]
        [InlineData("        private static Action<string>? _announce;")]
        [InlineData("        internal static Func<bool> Gate { get; private set; } = () => false;")]
        [InlineData("        private static Action _done = () => { };")]
        public void A_static_slot_for_a_delegate_is_found(string line)
        {
            Assert.Single(SlotsIn(line));
        }

        [Theory]
        [InlineData("        private static readonly Func<int, string> Describe = number => number.ToString();")]
        [InlineData("        public static event Action<string>? Spoken;")]
        [InlineData("        private readonly Func<bool> _isOpen;")]
        [InlineData("        public static Func<string?> Make() => () => null;")]
        [InlineData("        public static System.Func<string?>? Describe { get; } = () => null;")]
        [InlineData("        // internal static Func<bool, NearbyInteractable?>? ChoiceProvider; was the old way")]
        public void Anything_else_is_not(string line)
        {
            Assert.Empty(SlotsIn(line));
        }
    }
}
