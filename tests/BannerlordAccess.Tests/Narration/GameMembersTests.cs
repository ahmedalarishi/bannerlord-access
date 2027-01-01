using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Every member name the mod reads from the game by reflection is somewhere in the game
    /// (round 115). A name written as text in a reflection call is invisible to the compiler;
    /// when a game update takes it away, the screen goes quiet and the log says "has no
    /// property or field". This finds such a name on the build after the version is raised.
    ///
    /// It is a broad net, not an exact one: a name is looked for in every type of the game,
    /// not in the type the code reads, so a name that only moved to another type passes. The
    /// contract test checks the screens' declarations exactly. Replayed once on the source
    /// from before the update to 1.5.7 (round 88), it named the members that update took away.
    /// </summary>
    public class GameMembersTests
    {
        private static readonly string Root = RepositoryTree.Root;

        /// <summary>Every name in the game, read once for the tests that ask for it.</summary>
        private static readonly Lazy<HashSet<string>> Known = new Lazy<HashSet<string>>(() => ReflectedNames.KnownTo(GameMetadata.Files));

        /// <summary>Whether anything in the game has this name.</summary>
        internal static bool TheGameHas(string name) => Known.Value.Contains(name);

        // ---- the real code ----

        [Fact]
        public void Every_name_the_mod_reads_by_reflection_is_somewhere_in_the_game()
        {
            HashSet<string> known = Known.Value;
            List<(string File, ReflectedName Name)> reads = RepositoryTree.Files(Root, ".cs")
                .Where(name => name.StartsWith("src/BannerlordAccess/", StringComparison.Ordinal))
                .SelectMany(name => ReflectedNames.In(File.ReadAllText(RepositoryTree.FullPath(Root, name))).Select(read => (name, read)))
                .ToList();

            // A changed way of calling must not pass as "every name is fine".
            Assert.True(reads.Count >= 500, $"Only {reads.Count} names read by reflection were found.");

            Problems.AssertNone(reads
                .Where(read => read.Name.Parts.Any(part => !known.Contains(part)))
                .Select(read => $"{read.File}, line {read.Name.Line}: \"{read.Name.Text}\" is in no type of the game."));
        }

        // ---- the check can fail ----

        [Fact]
        public void A_name_handed_to_a_reflection_call_is_found_with_its_line()
        {
            string code = "class A\n{\n    void B() { string name = ReflectionAccess.ReadProperty<string>(row, \"PartyName\", _log); }\n}\n";

            ReflectedName read = Assert.Single(ReflectedNames.In(code));
            Assert.Equal("PartyName", read.Text);
            Assert.Equal(3, read.Line);
        }

        [Fact]
        public void A_call_inside_a_call_gives_each_its_own_name()
        {
            IReadOnlyList<ReflectedName> reads = ReflectedNames.In(
                "int count = ReflectionAccess.ReadProperty<int>(ReflectionAccess.ReadProperty<object>(vm, \"Party\", log), \"MemberCount\", log);");

            Assert.Equal(new[] { "MemberCount", "Party" }, reads.Select(read => read.Text).OrderBy(text => text, StringComparer.Ordinal).ToArray());
        }

        [Fact]
        public void A_dotted_path_is_read_part_by_part()
        {
            ReflectedName read = Assert.Single(ReflectedNames.In("var list = ReflectionAccess.ReadList(vm, \"PartyList.Members\", log);"));

            Assert.Equal(new[] { "PartyList", "Members" }, read.Parts);
        }

        [Theory]
        [InlineData("ReflectionAccess.InvokeParameterlessMethod(vm, \"ExecuteDone\", log);")]
        [InlineData("ReflectionAccess.TryInvokeParameterlessMethod(vm, \"ExecuteDone\", log);")]
        [InlineData("ReflectionAccess.InvokeParameterlessFunction(vm, \"GetName\", log);")]
        [InlineData("ReflectionAccess.WriteProperty(vm, \"IsSelected\", true, log);")]
        [InlineData("ReflectionAccess.TryReadInheritedField(vm, \"_list\", out object? value);")]
        [InlineData("var property = type.GetProperty(\"Title\", Flags);")]
        public void Each_kind_of_reflection_call_is_read(string line)
        {
            Assert.Single(ReflectedNames.In(line));
        }

        [Theory]
        [InlineData("Log.Info(\"PartyName\");")]
        [InlineData("string key = \"EnableAchievements\";")]
        [InlineData("// ReflectionAccess.ReadProperty<string>(row, \"PartyName\", _log) in a comment")]
        [InlineData("ReflectionAccess.ReadProperty<string>(row, nameProperty, _log);")]
        public void Text_that_no_reflection_call_reads_is_left_alone(string line)
        {
            Assert.Empty(ReflectedNames.In(line));
        }

        [Fact]
        public void A_name_that_is_in_no_type_of_the_game_is_unknown_and_a_real_one_is_known()
        {
            HashSet<string> known = Known.Value;

            Assert.DoesNotContain("NoSuchMemberAnywhereInTheGame", known);

            // A type, a generic one, a member, and an event that no field carries the name of. The mod
            // reaches each of them through the compiler too, so it is surely there.
            Assert.Contains("MissionScreen", known);
            Assert.Contains("MBBindingList", known);
            Assert.Contains("CameraElevation", known);
            Assert.Contains("PropertyChangedWithValue", known);
        }
    }
}
