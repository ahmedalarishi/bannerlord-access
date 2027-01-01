using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The files of Narration, the largest folder, stand in one order too (round 169), as the
    /// folders do (<see cref="FoldersInOrderTests"/>). Each file is on one list, by its name, and
    /// uses only files of its own list and of the lists before it. So the engine knows no screen,
    /// what the screens share knows none of them, and no class of a screen reaches back into the
    /// catalog that registers it. Each list stands behind those that its files use. Where two
    /// lists do not use each other, the one that has to know nothing of the other stands first.
    ///
    /// A file uses another where its code names a type that the other declares, or asks a value
    /// for an extension method of the other's, which takes no name of a type. Comments, strings
    /// and characters are left out. A thing that is handed over, as a function or behind an
    /// interface of an earlier file, is no use of the file it comes from: that is how a screen
    /// brings its own to the engine.
    ///
    /// A pattern, not a proof: a member that bears such a name counts as the type. A member that
    /// is reached through a value is not seen where the file does not name the value's type. That
    /// hides no breach: whoever hands such a value on names its type, so of every way to a later
    /// list one step is found. Not seen at all is a name that is written as text, for reflection,
    /// and an extension method that the language calls by itself, as a foreach can.
    /// </summary>
    public class NarrationInOrderTests
    {
        private const string Folder = RepositoryTree.ModSource + "Narration/";

        private static readonly string Root = RepositoryTree.Root;

        /// <summary>
        /// The lists in their order. A list knows a file by its name up to the first dot, so all
        /// the files of a class that is cut into several are on it together.
        /// </summary>
        private static readonly (string List, string[] Names)[] InOrder =
        {
            // What the engine and the screens are both made with: how the game's objects are
            // read, what a list, a grid and a row are, and the words that a row adds.
            ("the ground", new[]
            {
                "ActivationResult", "GridSource", "ListNavigator", "ListSource", "OptionItemReader", "OptionWords", "PanelRow",
                "ReflectionAccess", "RowMarks", "RowStock", "TabWords", "TooltipReader",
            }),

            // What a screen hands to the engine: its description, and what the options in it hold.
            ("the description", new[]
            {
                "AddedRow", "BulkMove", "DoneButton", "FurtherList", "IPageThatWaits", "MapTurn", "ScreenDescriptor",
                "ScreenDescriptorRegistry", "ScreenEscape", "StoryNoticeQuestion",
            }),

            // What reads any screen from its description, with the parts and the answers of its own.
            ("the engine", new[]
            {
                "GridNavigator", "LineUnderAKey", "ListsInOne", "MapKeysReach", "NarrationCoordinator",
                "OptionCategorySourceFactory", "StoryNoticeButtons", "TimeKeysReach", "ViewModelListSourceFactory",
            }),

            // No screen at all: the ways to what stands around the player, and who comes into sight.
            ("the map and the scene", new[]
            {
                "FollowedParty", "MapChoice", "MapTravelNavigator", "MissionNavigator", "NameMarkerTargets",
                "NearbyInteractableRing", "PartiesInSight",
            }),

            // What the classes of several screens are built with. It knows none of them.
            ("what screens share", new[]
            {
                "HeardChoice", "ListInAListsPlace", "ListSelector", "Pictures", "ScreenRows", "SelectorWalk",
                "SkillsAndTraits", "TypedOptionRow",
            }),

            // Each a screen of the game's, a part of one, or what a family of them has in common.
            ("the game's screens", new[]
            {
                "AnimalSlaughter", "BarterList", "BoardGameNarration", "CampaignOptionsList", "ChoicesPanel", "CreationNames",
                "EducationScreen", "HeirList", "InventoryPurpose", "MarriageOfferList", "PartyChanges", "PartyHeroCard",
                "PartyList", "PartyPopups", "PartyUpgrades", "PersonRows", "PortraitPopup", "RecruitmentList",
                "RowToComeBackTo", "SmithyResult", "SmithyScreen", "TownManagementList", "TradeList",
            }),

            // The screens that the mod itself puts up, and what they show.
            ("the mod's own screens", new[]
            {
                "ArmyPanelScreen", "ConsoleWindow", "ControlsTab", "HearingQuiz", "KeyQuestion", "MapNoticesScreen",
                "ModOptions", "ModOptionsScreen", "NoticesOrArmyScreen", "OwnScreen", "SiegeEngineList",
                "SiegeEnginesScreen", "SiegeTooltips",
            }),

            // Every screen of the game's as data, a file for each family.
            ("the catalog", new[] { "KnownScreens" }),

            // What a check start runs over all of these. None of them knows a check.
            ("the checks of a start", new[] { "ChecksAtStart", "ConsoleCheck", "ICheckAtStart", "OptionsCheck" }),
        };

        private const string SharedRows =
            "a part that the rows of several screens share: its maker lies in the catalog's class until step 12 of docs/PLAN-ROUND-169.md moves it out";

        /// <summary>
        /// The uses that go against the order today, each as "file uses what it names", with its
        /// reason. One that is gone has to leave the list.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, string> NotYet = new Dictionary<string, string>
        {
            ["ArmyPanelScreen.cs uses KnownScreens.NumberRow"] = SharedRows,
            ["ArmyPanelScreen.cs uses KnownScreens.PanelInspect"] = SharedRows,
            ["ArmyPanelScreen.cs uses KnownScreens.PartyText"] = SharedRows,
            ["ArmyPanelScreen.cs uses KnownScreens.WarningWord"] = SharedRows,
            ["PortraitPopup.cs uses KnownScreens.QuestInWords"] = SharedRows,
            ["SmithyScreen.cs uses KnownScreens.ChangeAmountText"] = SharedRows,
            ["TownManagementList.cs uses KnownScreens.StatText"] = SharedRows,
            ["RecruitmentList.cs uses KnownScreens.NoGame"] =
                "the game's side with no game behind it, for a count that asks for no popup: it lies in the catalog's class until it gets a file of its own",
            ["NarrationCoordinator.HeldArrows.cs uses ScreenRows.Gone"] =
                "the count of what a press took away, which a held arrow needs for each step: it lies in the base of the screens' classes until it gets a place on an earlier list",
        };

        /// <summary>The files of the folder, each with its code alone.</summary>
        private static readonly Lazy<IReadOnlyDictionary<string, string>> InTheFolder = new Lazy<IReadOnlyDictionary<string, string>>(() =>
            RepositoryTree.ModSourceFiles(Root)
                .Where(name => name.StartsWith(Folder, StringComparison.Ordinal))
                .ToDictionary(name => name.Substring(Folder.Length), name => FoldersInOrderTests.CodeOf(RepositoryTree.Text(name))));

        // ---- the real files ----

        [Fact]
        public void Every_file_stands_on_exactly_one_list()
        {
            // The folder has 121 files (round 169). A reading that finds far fewer has gone wrong.
            Assert.True(InTheFolder.Value.Count >= 100, $"Only {InTheFolder.Value.Count} files of the folder were found.");
            Problems.AssertNone(WronglyListed(InTheFolder.Value.Keys, InOrder));
        }

        [Fact]
        public void A_file_uses_only_files_of_its_own_list_and_of_the_lists_before_it()
        {
            List<(string File, string Named, string Declares)> uses = Uses(InTheFolder.Value).ToList();

            // The files make 916 uses, those of their own types among them (round 169). A search that finds far fewer has gone wrong.
            Assert.True(uses.Count >= 700, $"Only {uses.Count} uses of the files were found.");
            Problems.AssertNone(AgainstTheOrder(uses, InOrder, NotYet).Concat(WithoutAType(InTheFolder.Value)).Concat(WithASecondName(InTheFolder.Value)));
        }

        // ---- the rules ----

        /// <summary>The name by which a list knows a file.</summary>
        internal static string NameOf(string file) => file.Substring(0, file.IndexOf('.'));

        /// <summary>The files that are on no list or on several, and the names on a list that no file has.</summary>
        internal static IEnumerable<string> WronglyListed(IEnumerable<string> files, (string List, string[] Names)[] lists)
        {
            List<string> all = files.ToList();
            ILookup<string, string> listsOf = lists.SelectMany(list => list.Names.Select(name => (name, list.List)))
                .ToLookup(listed => listed.name, listed => listed.List, StringComparer.Ordinal);
            foreach (string file in all)
            {
                int count = listsOf[NameOf(file)].Count();
                if (count == 0)
                {
                    yield return $"{file} stands on no list. Put its name on the list of its kind: it may use the files of that list and of those before it.";
                }
                else if (count > 1)
                {
                    yield return $"{file} stands on {count} lists: {string.Join(", ", listsOf[NameOf(file)])}. It belongs on one.";
                }
            }

            foreach (IGrouping<string, string> listed in listsOf.Where(listed => !all.Any(file => NameOf(file) == listed.Key)))
            {
                yield return $"{listed.Key} is on the list of {string.Join(", ", listed)}, and no file has that name. Take it off.";
            }
        }

        /// <summary>A name where a type's can stand, with the member behind it: not behind a dot, unless it is the one behind this folder's namespace.</summary>
        private static readonly Regex Name = new Regex(
            @"(?<![\w.])(?:(?:BannerlordAccess\s*\.\s*)?Narration\s*\.\s*)?(?<type>[A-Z]\w*)(?:\s*\.\s*(?<member>[A-Z]\w*))?");

        /// <summary>A second name for this folder's namespace, or for the one around it.</summary>
        private static readonly Regex SecondName = new Regex(@"\busing\s+\w+\s*=\s*(?:global::\s*)?BannerlordAccess(?:\s*\.\s*Narration)?\s*;");

        /// <summary>What a value is asked for, and a method that is declared to be asked of a value.</summary>
        private static readonly Regex Asked = new Regex(@"\.\s*(?<member>[A-Z]\w*)");
        private static readonly Regex Extension = new Regex(@"\b(?<method>[A-Z]\w*)(?:<[^()]*>)?\(\s*this\s");

        /// <summary>
        /// The uses that the files make of what is declared in the folder: the file, what it names,
        /// and the name of the file that declares that. A class in files of several names counts for
        /// each of them, so a file on an earlier list is held to the rest of its own class as well.
        /// </summary>
        internal static IEnumerable<(string File, string Named, string Declares)> Uses(IReadOnlyDictionary<string, string> codes)
        {
            ILookup<string, string> types = Declared(codes, FoldersInOrderTests.TypesDeclaredIn);
            ILookup<string, string> extensions = Declared(codes, code => Extension.Matches(code).Cast<Match>().Select(match => match.Groups["method"].Value));
            return codes.SelectMany(file =>
                Name.Matches(file.Value).Cast<Match>()
                    .SelectMany(match => types[match.Groups["type"].Value].Select(declares => (file.Key, Named(match), declares)))
                    .Concat(Asked.Matches(file.Value).Cast<Match>().Select(match => match.Groups["member"].Value)
                        .SelectMany(method => extensions[method].Select(declares => (file.Key, method, declares))))
                    .Distinct());
        }

        private static string Named(Match name) =>
            name.Groups["type"].Value + (name.Groups["member"].Success ? "." + name.Groups["member"].Value : string.Empty);

        /// <summary>What the files declare, each with the names of the files that declare it.</summary>
        private static ILookup<string, string> Declared(IReadOnlyDictionary<string, string> codes, Func<string, IEnumerable<string>> declaredIn) =>
            codes.SelectMany(file => declaredIn(file.Value).Select(declared => (declared, name: NameOf(file.Key))))
                .ToLookup(one => one.declared, one => one.name, StringComparer.Ordinal);

        /// <summary>The files in which no type is found. No use of such a file would be found either.</summary>
        internal static IEnumerable<string> WithoutAType(IReadOnlyDictionary<string, string> codes) =>
            codes.Where(file => !FoldersInOrderTests.TypesDeclaredIn(file.Value).Any())
                .Select(file => $"{file.Key}: no type was found in it, so no use of it would be found.");

        /// <summary>The files that give the folder's namespace a second name. What they name behind it would not be found.</summary>
        internal static IEnumerable<string> WithASecondName(IReadOnlyDictionary<string, string> codes) =>
            codes.SelectMany(file => SecondName.Matches(file.Value).Cast<Match>()
                .Select(line => $"{file.Key}: \"{line.Value}\" hides which files it uses. Name the types without it."));

        /// <summary>
        /// The uses of a file on a later list that are not listed as not yet in order, and those that
        /// are listed and gone. A file on no list is left to <see cref="WronglyListed"/>.
        /// </summary>
        internal static IEnumerable<string> AgainstTheOrder(
            IEnumerable<(string File, string Named, string Declares)> uses, (string List, string[] Names)[] lists, IReadOnlyDictionary<string, string> notYet)
        {
            int PlaceOf(string name) => Array.FindIndex(lists, list => list.Names.Contains(name));

            var stillThere = new HashSet<string>();
            foreach ((string file, string named, string declares) in uses)
            {
                int own = PlaceOf(NameOf(file));
                int its = PlaceOf(declares);
                if (own < 0 || its <= own)
                {
                    continue;
                }

                string use = $"{file} uses {named}";
                if (notYet.ContainsKey(use))
                {
                    stillThere.Add(use);
                }
                else
                {
                    yield return $"{use}. It is on the list of {lists[own].List}, and {declares} on a later one, {lists[its].List}. "
                        + "Have the thing handed over, as a screen's description does, or move what both need into a file of an earlier list.";
                }
            }

            foreach (string use in notYet.Keys.Where(use => !stillThere.Contains(use)))
            {
                yield return $"{use}: listed as not yet in order, and it is in order now. Take it off the list.";
            }
        }

        // ---- planted files: which are wrongly listed ----

        private static readonly (string List, string[] Names)[] Lists =
        {
            ("the rows", new[] { "Row" }),
            ("the engine", new[] { "Engine" }),
            ("the screens", new[] { "Barter", "Smithy" }),
        };

        private static readonly string[] Sorted = { "Row.cs", "Engine.cs", "Engine.Search.cs", "Barter.cs", "Smithy.cs" };

        [Fact]
        public void Files_that_are_each_on_one_list_are_no_problem()
        {
            Assert.Empty(WronglyListed(Sorted, Lists));
        }

        [Theory]
        [InlineData("Trade.cs")]
        [InlineData("Trade.Goods.cs")]
        [InlineData("EngineRoom.cs")]
        [InlineData("Barter/Barter.cs")]
        public void A_file_on_no_list_is_a_problem(string file)
        {
            Assert.StartsWith($"{file} stands on no list.", Assert.Single(WronglyListed(Sorted.Append(file), Lists)));
        }

        [Fact]
        public void A_file_on_two_lists_is_a_problem()
        {
            Assert.StartsWith(
                "Smithy.cs stands on 2 lists: the screens, the catalog.",
                Assert.Single(WronglyListed(Sorted, Lists.Append(("the catalog", new[] { "Smithy" })).ToArray())));
        }

        [Fact]
        public void A_listed_name_that_no_file_has_is_a_problem()
        {
            Assert.StartsWith(
                "Trade is on the list of the catalog, and no file has that name.",
                Assert.Single(WronglyListed(Sorted, Lists.Append(("the catalog", new[] { "Trade" })).ToArray())));
        }

        // ---- planted files: which use goes against the order ----

        private static string Class(string name, string body) =>
            "namespace BannerlordAccess.Narration\n{\n    internal sealed class " + name + "\n    {\n        " + body + "\n    }\n}\n";

        /// <summary>A small folder in order: a row, an engine in two files, and two screens, of which one has an extension method.</summary>
        private static Dictionary<string, string> InAFolder(params (string File, string Code)[] others)
        {
            var codes = new Dictionary<string, string>
            {
                ["Row.cs"] = Class("Row", ""),
                ["Engine.cs"] = Class("Engine", "private Row _row;"),
                ["Engine.Search.cs"] = Class("Engine", ""),
                ["Barter.cs"] = Class("Barter", "private Row _row; private Engine _engine; private Smithy _smithy;")
                    + "namespace BannerlordAccess.Narration\n{\n    internal static class Offers\n    {\n"
                    + "        internal static string? AsOffered<T>(this T thing) => null;\n    }\n}\n",
                ["Smithy.cs"] = Class("Smithy", "private Barter _barter;"),
            };
            foreach ((string file, string code) in others)
            {
                codes[file] = code;
            }

            return codes.ToDictionary(file => file.Key, file => FoldersInOrderTests.CodeOf(file.Value));
        }

        /// <summary>What goes against the order in the small folder with these files in it, and nothing listed as not yet in order.</summary>
        private static List<string> Against(params (string File, string Code)[] others) => Against(new Dictionary<string, string>(), others);

        private static List<string> Against(Dictionary<string, string> notYet, params (string File, string Code)[] others) =>
            AgainstTheOrder(Uses(InAFolder(others)), Lists, notYet).ToList();

        [Fact]
        public void A_file_may_use_its_own_list_and_those_before_it()
        {
            Assert.Empty(Against());
        }

        [Theory]
        [InlineData("private Barter _barter;", "Barter")]
        [InlineData("private object Made() => new Barter();", "Barter")]
        [InlineData("private bool Is(object screen) => screen is Barter;", "Barter")]
        [InlineData("private List<Barter> _all;", "Barter")]
        [InlineData("private string Name => Barter.Title;", "Barter.Title")]
        [InlineData("private string Name => Barter\n            .Title;", "Barter.Title")]
        [InlineData("private string Name => Narration.Barter.Title;", "Barter.Title")]
        [InlineData("private string Name => BannerlordAccess.Narration.Barter.Title;", "Barter.Title")]
        [InlineData("private string Name => global::BannerlordAccess.Narration.Barter.Title;", "Barter.Title")]
        [InlineData("private string Name => BannerlordAccess\n            .Narration\n            .Barter.Title;", "Barter.Title")]
        [InlineData("private string Line => $\"{Barter.Title} here\";", "Barter.Title")]
        [InlineData("private string Offer => _thing.AsOffered();", "AsOffered")]
        [InlineData("private string Offer => _thing?.AsOffered<object>();", "AsOffered")]
        [InlineData("private Func<string?> Offer => _thing.AsOffered;", "AsOffered")]
        [InlineData("private Barter _one; private Barter _two;", "Barter")]
        public void A_use_of_a_later_list_is_found(string body, string named)
        {
            string problem = Assert.Single(Against(("Engine.Search.cs", Class("Engine", body))));

            Assert.StartsWith($"Engine.Search.cs uses {named}. It is on the list of the engine, and Barter on a later one, the screens.", problem);
        }

        [Theory]
        [InlineData("// Barter, and new Barter()")]
        [InlineData("/* Barter */ private int _count;")]
        [InlineData("private string Text => \"Barter\";")]
        [InlineData("private string Text => $\"{{Barter}}\";")]
        [InlineData("private object Other => _screens.Barter;")]
        [InlineData("private object Other => _screens?.Barter;")]
        [InlineData("private Bartering _other;")]
        [InlineData("private object Other => Services.Barter.Title;")]
        [InlineData("private bool AsOffered => true;")]
        public void Nothing_else_is_a_use(string body)
        {
            Assert.Empty(Against(("Engine.Search.cs", Class("Engine", body))));
        }

        [Theory]
        [InlineData("using static BannerlordAccess.Narration.Barter;")]
        [InlineData("using Deal = BannerlordAccess.Narration.Barter;")]
        public void A_use_in_a_using_line_is_found(string line)
        {
            string problem = Assert.Single(Against(("Engine.Search.cs", line + "\n\n" + Class("Engine", ""))));

            Assert.StartsWith("Engine.Search.cs uses Barter.", problem);
        }

        [Theory]
        [InlineData("using Screens = BannerlordAccess.Narration;")]
        [InlineData("using Mod = global::BannerlordAccess;")]
        public void A_second_name_for_the_namespace_is_a_problem(string line)
        {
            string problem = Assert.Single(WithASecondName(InAFolder(("Row.cs", line + "\n\n" + Class("Row", "")))));

            Assert.StartsWith($"Row.cs: \"{line}\"", problem);
        }

        [Fact]
        public void A_file_on_no_list_is_left_to_the_rule_of_the_lists()
        {
            Assert.Empty(Against(("Trade.cs", Class("Trade", "private Barter _barter;"))));
        }

        [Fact]
        public void A_value_that_arrives_without_its_types_name_is_found_where_it_is_handed_on()
        {
            string problem = Assert.Single(Against(
                ("Row.cs", Class("Row", "public Barter Screen { get; }")),
                ("Engine.Search.cs", Class("Engine", "private string Name => _row.Screen.Title;"))));

            Assert.StartsWith("Row.cs uses Barter.", problem);
        }

        [Fact]
        public void A_class_whose_files_are_on_two_lists_is_found_in_the_earlier_one()
        {
            string problem = Assert.Single(Against(("Row.cs", Class("Row", "") + Class("Smithy", ""))));

            Assert.StartsWith("Row.cs uses Smithy.", problem);
        }

        [Fact]
        public void A_file_in_which_no_type_is_found_is_a_problem()
        {
            string problem = Assert.Single(WithoutAType(InAFolder(("Row.cs", "namespace BannerlordAccess.Narration;\n\ninternal sealed class Row\n{\n}\n"))));

            Assert.StartsWith("Row.cs: no type was found in it", problem);
        }

        // ---- planted files: the uses that are listed ----

        [Fact]
        public void A_listed_use_is_let_pass_and_no_other_of_the_same_file()
        {
            var listed = new Dictionary<string, string> { ["Engine.cs uses Barter.Title"] = "a reason" };
            const string title = "private string Name => Barter.Title;";

            Assert.Empty(Against(listed, ("Engine.cs", Class("Engine", title))));
            Assert.StartsWith(
                "Engine.cs uses Barter.Price.",
                Assert.Single(Against(listed, ("Engine.cs", Class("Engine", title + " private int Price => Barter.Price;")))));
        }

        [Fact]
        public void A_listed_use_that_is_gone_is_a_problem()
        {
            var listed = new Dictionary<string, string> { ["Engine.cs uses Barter.Title"] = "a reason" };

            Assert.StartsWith("Engine.cs uses Barter.Title: listed", Assert.Single(Against(listed)));
        }
    }
}
