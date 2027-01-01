using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// Most of the mod's code works without the game, so that a test can prove it: all of it but
    /// the adapters over the game, the hooks into it, and the start, SubModule, which makes the
    /// game's side (round 169). None of its files names anything of the game's, wherever a name
    /// can stand: in a using line or an alias, in an attribute, in full inside the code, in the
    /// braces of a text. And nothing opens a name of the game's to every file at once, no global
    /// using and no project file: the file that uses it would not show it. Nor is a name of the
    /// mod's own opened so. The guards of the mod's order go by what a file shows as well
    /// (<see cref="FoldersInOrderTests"/>, <see cref="NarrationInOrderTests"/>).
    ///
    /// A comment may name what it likes, and what the mod reads by a name written as text is
    /// held by other tests. A pattern, not a proof: <see cref="NamesOfTheGame"/> says how a name
    /// is found. It does not see a thing of the game's that arrives without its name, through
    /// var or as a member of another. Only the code that needs the game could hand one on, and
    /// <see cref="FoldersInOrderTests"/> keeps the rest from that code. Nor does it see which
    /// types a kept file with a using line names; there the runtime does.
    /// </summary>
    public class PureCodeNamesNothingOfTheGameTests
    {
        private static readonly string Root = RepositoryTree.Root;

        private const string Abstractions = RepositoryTree.ModSource + "Abstractions/";

        private const string Constants =
            "constants alone: the compiler puts their values in, so nothing of the game is asked for as the code runs, and an update that takes one away stops the build";

        /// <summary>What a file outside those places names all the same, as "file names what", with its reason. What is gone has to leave the list.</summary>
        private static readonly IReadOnlyDictionary<string, string> Kept = new Dictionary<string, string>
        {
            [Abstractions + "Key.cs names TaleWorlds.InputSystem.InputKey"] = Constants,
            [Abstractions + "SceneMark.cs names TaleWorlds.Core.MissionMode"] = Constants,
            [Abstractions + "GameKeyId.cs names TaleWorlds.MountAndBlade"] = Constants,
            [Abstractions + "GameHotKey.cs names TaleWorlds.MountAndBlade"] = Constants,
        };

        /// <summary>Whether a file is one that the build of a project reads.</summary>
        private static bool IsProjectFile(string name) =>
            new[] { ".csproj", ".props", ".targets" }.Contains(Path.GetExtension(name), StringComparer.OrdinalIgnoreCase);

        private static readonly Regex GlobalUsing = new Regex(@"\bglobal\s+using\b[^;]*;");
        private static readonly Regex OfTheMod = new Regex(@"\bBannerlordAccess\b(?:\s*\.\s*\w+)*");

        /// <summary>What breaks the rule in files, each given by its name from the root and its text, and what is kept for nothing.</summary>
        internal static IEnumerable<string> ProblemsIn(IEnumerable<(string Name, string Text)> files, IReadOnlyDictionary<string, string> kept)
        {
            var named = new HashSet<string>(StringComparer.Ordinal);
            foreach ((string name, string text) in files)
            {
                string code = IsProjectFile(name) ? UsingItemsOf(text) : FoldersInOrderTests.CodeOf(text);
                string opened = string.Concat(GlobalUsing.Matches(code).Cast<Match>().Select(line => line.Value));
                foreach (string what in NamesOfTheGame.In(opened).Concat(OfTheMod.Matches(opened).Cast<Match>().Select(ours => ours.Value)))
                {
                    yield return $"{name} opens {what} to every file of its project at once, also to the code that has to work without the game, "
                        + "where nothing would show it. Open it in each file that needs it.";
                }

                if (RepositoryTree.NeedsTheGame(name))
                {
                    continue;
                }

                foreach (string use in NamesOfTheGame.In(GlobalUsing.Replace(code, " ")).Select(what => $"{name} names {what}"))
                {
                    named.Add(use);
                    if (!kept.ContainsKey(use))
                    {
                        yield return $"{use}, and this code has to work without the game, so that a test can prove it. "
                            + "Have what it needs handed in behind a seam, and name the game's types in the adapter there.";
                    }
                }
            }

            foreach (string entry in kept.Keys.Where(entry => !named.Contains(entry)))
            {
                yield return $"{entry}: kept on the list, and not found any more. Take it off the list.";
            }
        }

        /// <summary>The Using items of a project file, each as the global using that the build makes of it.</summary>
        private static string UsingItemsOf(string project) => string.Concat(
            XDocument.Parse(project).Descendants().Where(item => item.Name.LocalName == "Using")
                .SelectMany(item => ((string?)item.Attribute("Include") ?? string.Empty).Split(';'))
                .Select(opened => $"global using {opened};\n"));

        [Fact]
        public void The_code_that_works_without_the_game_names_nothing_of_it()
        {
            List<string> files = RepositoryTree.Files(Root).Where(IsProjectFile).Concat(RepositoryTree.ModSourceFiles(Root)).ToList();
            Assert.Contains("Directory.Build.props", files);
            Assert.Contains(RepositoryTree.ModSource + "BannerlordAccess.csproj", files);

            Problems.AssertNone(ProblemsIn(files.Select(name => (name, RepositoryTree.Text(name))), Kept));
        }

        // ---- what is kept runs without the game ----

        private const BindingFlags Own = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        /// <summary>A type, and every type inside it, however deep.</summary>
        private static IEnumerable<Type> WithTheTypesInside(Type type) => type.GetNestedTypes(Own).SelectMany(WithTheTypesInside).Append(type);

        /// <summary>
        /// The library that a type of the mod's asks for and does not find, or null. None of the
        /// game's lies where the tests run. The runtime asks for one as it writes a member out, with
        /// the types of a field and of what a method takes and gives, and as it makes a method ready.
        /// A member without a body, as an interface has them, is only written out.
        /// </summary>
        private static string? AskedForBy(Type type)
        {
            try
            {
                foreach (MemberInfo member in WithTheTypesInside(type).SelectMany(own => own.GetMembers(Own)))
                {
                    _ = member.ToString();
                    if (member is MethodBase method && method.GetMethodBody() != null)
                    {
                        RuntimeHelpers.PrepareMethod(method.MethodHandle);
                    }
                }

                return null;
            }
            catch (FileNotFoundException missing)
            {
                return missing.FileName;
            }
        }

        [Fact]
        public void What_is_kept_asks_for_nothing_of_the_game_as_it_runs()
        {
            var problems = new List<string>();
            foreach (string file in Kept.Keys.Select(entry => entry.Substring(0, entry.IndexOf(' '))).Distinct())
            {
                List<string> types = FoldersInOrderTests.TypesDeclaredIn(FoldersInOrderTests.CodeOf(RepositoryTree.Text(file))).ToList();
                Assert.Contains(Path.GetFileNameWithoutExtension(file), types);

                string space = file.Substring("src/".Length, file.LastIndexOf('/') + 1 - "src/".Length).Replace('/', '.');
                problems.AddRange(types.Select(type => (Name: type, Asked: AskedForBy(typeof(ModRoot).Assembly.GetType(space + type, throwOnError: true)!)))
                    .Where(type => type.Asked != null)
                    .Select(type => $"{file} is kept for constants alone, and its type {type.Name} asks for {type.Asked} as it runs."));
            }

            Problems.AssertNone(problems);
        }

        private sealed class PlantedField
        {
#pragma warning disable CS0169 // only what it is written with counts here
            private readonly TaleWorlds.Core.ItemObject? _item;
#pragma warning restore CS0169
        }

        private interface IPlantedQuestion
        {
            bool IsHeavy(TaleWorlds.Core.ItemObject item);
        }

        private static class PlantedUse
        {
            internal static object? Chosen() => TaleWorlds.Core.Game.Current;
        }

        private static class PlantedNest
        {
            private static class Inside
            {
                private static readonly Func<object?> Chosen = () => TaleWorlds.Core.Game.Current;
            }
        }

        /// <summary>
        /// By its own methods, by static ones alone, and by nothing but its lambdas, which the compiler
        /// puts into types inside it. Then by a field alone, by what a member without a body takes, by
        /// what stands in a body alone, and by a lambda of a type inside it.
        /// </summary>
        [Theory]
        [InlineData(typeof(GameLocation))]
        [InlineData(typeof(MapTooltip))]
        [InlineData(typeof(TroopPopupAdapter))]
        [InlineData(typeof(PlantedField))]
        [InlineData(typeof(IPlantedQuestion))]
        [InlineData(typeof(PlantedUse))]
        [InlineData(typeof(PlantedNest))]
        public void A_type_that_uses_more_of_the_game_than_constants_asks_for_it(Type type)
        {
            Assert.StartsWith("TaleWorlds.", AskedForBy(type));
        }

        [Fact]
        public void A_member_without_a_body_asks_for_nothing_by_itself()
        {
            Assert.Null(AskedForBy(typeof(IClock)));
        }

        // ---- the pattern finds one ----

        private const string Pure = "src/BannerlordAccess/Services/Planted.cs";
        private const string Hook = "src/BannerlordAccess/Hooks/Planted.cs";
        private const string Project = "src/BannerlordAccess/BannerlordAccess.csproj";

        private static readonly IReadOnlyDictionary<string, string> NothingKept = new Dictionary<string, string>();

        private static List<string> ProblemsIn(string name, string text) => ProblemsIn(new[] { (name, text) }, NothingKept).ToList();

        [Theory]
        [InlineData("using TaleWorlds.Core;", "TaleWorlds.Core")]
        [InlineData("using HarmonyLib;", "HarmonyLib")]
        [InlineData("using Helpers;", "Helpers")]
        [InlineData("using static TaleWorlds.Core.MissionMode;", "TaleWorlds.Core.MissionMode")]
        [InlineData("using Mode = TaleWorlds.Core.MissionMode;", "TaleWorlds.Core.MissionMode")]
        [InlineData("using Helping = global::Helpers;", "Helpers")]
        [InlineData("using Agents = System.Collections.Generic.List<TaleWorlds.MountAndBlade.Agent>;", "TaleWorlds.MountAndBlade.Agent")]
        [InlineData("namespace SandBox.Planted { }", "SandBox.Planted")]
        [InlineData("namespace Helpers { }", "Helpers")]
        [InlineData("[HarmonyLib.HarmonyPatch] internal sealed class Planted { }", "HarmonyLib.HarmonyPatch")]
        [InlineData("[MonoPInvokeCallback(typeof(Action))] private static void Planted() { }", "MonoPInvokeCallback")]
        [InlineData("internal sealed class Planted : TaleWorlds.Library.ViewModel { }", "TaleWorlds.Library.ViewModel")]
        [InlineData("private StoryMode.Missions.TrainingFieldMissionController? _field;", "StoryMode.Missions.TrainingFieldMissionController")]
        [InlineData("private readonly List<TaleWorlds.Library.MBReadOnlyList<int>> _lists;", "TaleWorlds.Library.MBReadOnlyList")]
        [InlineData("private static readonly Type Map = typeof(SandBox.View.Map.MapScreen);", "SandBox.View.Map.MapScreen")]
        [InlineData("private const string Map = nameof(SandBox.View.Map.MapScreen);", "SandBox.View.Map.MapScreen")]
        [InlineData("private const string Maker = nameof(TaleWorlds);", "TaleWorlds")]
        [InlineData("private const int Battle = (int)TaleWorlds.Core.MissionMode.Battle, Duel = (int)TaleWorlds.Core.MissionMode.Duel;", "TaleWorlds.Core.MissionMode")]
        [InlineData("private const int Left = (int)TaleWorlds.MountAndBlade.Agent.MovementControlFlag.TurnLeft;", "TaleWorlds.MountAndBlade.Agent.MovementControlFlag")]
        [InlineData("private object? Scene => global::TaleWorlds.MountAndBlade.Mission.Current;", "TaleWorlds.MountAndBlade.Mission")]
        [InlineData("private object? Scene => @TaleWorlds. @MountAndBlade.Mission.Current;", "TaleWorlds.MountAndBlade.Mission")]
        [InlineData("private object? Scene => TaleWorlds /* the game's */ .MountAndBlade\n    .Mission // the scene\n    .Current;", "TaleWorlds.MountAndBlade.Mission")]
        [InlineData("private string Line => $\"The mode is {TaleWorlds.Core.MissionMode.Battle}\";", "TaleWorlds.Core.MissionMode")]
        [InlineData("private object? Fleet => NavalDLC.Planted.Current;", "NavalDLC.Planted.Current")]
        [InlineData("private static readonly Type Build = typeof(BuildInfo);", "BuildInfo")]
        [InlineData("private static readonly Type Waves = typeof(DWAHelpers);", "DWAHelpers")]
        public void A_name_of_the_games_is_found_wherever_it_stands(string code, string what)
        {
            Assert.StartsWith($"{Pure} names {what}, ", Assert.Single(ProblemsIn(Pure, code)));
        }

        [Theory]
        [InlineData("src/BannerlordAccess/ModRoot.cs")]
        [InlineData("src/BannerlordAccess/Abstractions/Planted.cs")]
        [InlineData("src/BannerlordAccess/Audio/Planted.cs")]
        [InlineData("src/BannerlordAccess/Input/Planted.cs")]
        [InlineData("src/BannerlordAccess/Narration/Planted.cs")]
        [InlineData("src/BannerlordAccess/AFolderToCome/Planted.cs")]
        public void It_is_found_in_every_place_that_works_without_the_game(string name)
        {
            Assert.Single(ProblemsIn(name, "using TaleWorlds.Core;"));
        }

        [Theory]
        [InlineData(Hook, "global using TaleWorlds.Core;", "TaleWorlds.Core")]
        [InlineData(Hook, "global using HarmonyLib;", "HarmonyLib")]
        [InlineData(Hook, "global using Mode = TaleWorlds.Core.MissionMode;", "TaleWorlds.Core.MissionMode")]
        [InlineData(Pure, "global using static TaleWorlds.Core.MissionMode;", "TaleWorlds.Core.MissionMode")]
        [InlineData(Project, "<Project><ItemGroup><Using Include=\"TaleWorlds.Core\" /></ItemGroup></Project>", "TaleWorlds.Core")]
        [InlineData(Project, "<Project><ItemGroup><Using Include=\"System.Linq;HarmonyLib\" /></ItemGroup></Project>", "HarmonyLib")]
        [InlineData("Directory.Build.props", "<Project><ItemGroup><Using Include=\"TaleWorlds.Core.MissionMode\" Alias=\"Mode\" /></ItemGroup></Project>", "TaleWorlds.Core.MissionMode")]
        [InlineData("Directory.Build.targets", "<Project><ItemGroup><Using Include=\"Helpers\" /></ItemGroup></Project>", "Helpers")]
        [InlineData(Pure, "global using Deal = BannerlordAccess.Narration.BarterList;", "BannerlordAccess.Narration.BarterList")]
        [InlineData(Project, "<Project><ItemGroup><Using Include=\"BannerlordAccess.Narration\" /></ItemGroup></Project>", "BannerlordAccess.Narration")]
        public void A_name_that_is_opened_to_every_file_at_once_is_found_in_whichever_file_it_stands(string name, string text, string what)
        {
            Assert.StartsWith($"{name} opens {what} to every file of its project at once, ", Assert.Single(ProblemsIn(name, text)));
        }

        // ---- and only that ----

        [Theory]
        [InlineData("// TaleWorlds.Core.MissionMode says what goes on in a scene.")]
        [InlineData("/// <summary>As <see cref=\"TaleWorlds.Core.MissionMode\"/> has it.</summary>")]
        [InlineData("/* using HarmonyLib; */ private int _count;")]
        [InlineData("private const string Map = \"SandBox.View.Map.MapScreen\";")]
        [InlineData("private const string Map = @\"using HarmonyLib; \"\"SandBox.View.Map.MapScreen\"\"\";")]
        [InlineData("private string Line => $\"{{TaleWorlds.Core.MissionMode}} {_count}\";")]
        [InlineData("using System.Collections.Generic;")]
        [InlineData("using BannerlordAccess.Services;")]
        [InlineData("using static BannerlordAccess.Services.KeyChord;")]
        [InlineData("private int Waiting => _log.Messages.Count + this.Messages.Count;")]
        [InlineData("private int Waiting => _log\n    .Messages.\n    Helpers.Count;")]
        [InlineData("private List<string> Messages { get; } = new List<string>();")]
        [InlineData("private string Name => TaleWorldsText.First + MyHelpers.First + BuildInfoLine.First + MyBuildInfo.First;")]
        public void Nothing_else_is(string code)
        {
            Assert.Empty(ProblemsIn(Pure, code));
        }

        [Theory]
        [InlineData(Hook, "using TaleWorlds.Core;\n[HarmonyLib.HarmonyPatch] internal static class Planted { }")]
        [InlineData("src/BannerlordAccess/Abstractions/Adapters/Planted.cs", "using TaleWorlds.Core;")]
        [InlineData("src/BannerlordAccess/SubModule.cs", "using TaleWorlds.Core;")]
        [InlineData(Hook, "global using System.Linq;")]
        [InlineData(Project, "<Project><ItemGroup><Using Include=\"System.Linq\" /><PackageReference Include=\"TaleWorlds.Core\" /></ItemGroup></Project>")]
        [InlineData(Project, "<Project><!-- <Using Include=\"TaleWorlds.Core\" /> --></Project>")]
        public void The_code_that_needs_the_game_may_name_it_and_a_project_may_be_built_against_it(string name, string text)
        {
            Assert.Empty(ProblemsIn(name, text));
        }

        // ---- what is kept ----

        private const string ModeKept = Pure + " names TaleWorlds.Core.MissionMode";

        private static List<string> ProblemsWithTheModeKept(string name, string text) =>
            ProblemsIn(new[] { (name, text) }, new Dictionary<string, string> { [ModeKept] = "a reason" }).ToList();

        [Fact]
        public void What_is_kept_is_no_problem()
        {
            Assert.Empty(ProblemsWithTheModeKept(Pure, "private const int Battle = (int)TaleWorlds.Core.MissionMode.Battle;"));
        }

        [Fact]
        public void It_is_kept_for_that_name_alone()
        {
            string problem = Assert.Single(ProblemsWithTheModeKept(
                Pure, "private const int Battle = (int)TaleWorlds.Core.MissionMode.Battle, Up = (int)TaleWorlds.InputSystem.InputKey.Up;"));

            Assert.StartsWith(Pure + " names TaleWorlds.InputSystem.InputKey, ", problem);
        }

        [Fact]
        public void What_is_kept_and_not_found_any_more_has_to_leave_the_list()
        {
            Assert.StartsWith(ModeKept + ": kept on the list, and not found any more.", Assert.Single(ProblemsWithTheModeKept(Pure, "private const int Battle = 2;")));
        }
    }
}
