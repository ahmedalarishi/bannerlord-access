using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// Each family of the mod's own words has one home: the words a row is built from in
    /// RowWords (round 129), the words of an option in OptionWords (round 131), the words of
    /// a tab in TabWords (round 132), the short words beside the game's and the names in
    /// place of its own in ShortWords, the tutorial's trainers in PersonNames (round 137),
    /// the names that stand where the game gives none in FallbackNames, the words for a
    /// state that a screen shows by its look alone in StateWords (round 139), and the words
    /// that say what a value of the game's is in LabelWords (round 142). A screen that glued
    /// one of them itself would stay English when the game's texts are in another language.
    ///
    /// The sentences that the engine says by itself, on any screen, are in EngineWords
    /// (round 169). They are English there too, and the reason for their home is another one:
    /// what several keys say stays one sentence, and no file of the engine writes what is heard.
    ///
    /// A line of code outside a word's home that writes the word is named. A search of a
    /// pattern, not a proof: the place of a row, or of a tab, is written in too many ways to
    /// search for, and the tests in German stand for it.
    /// </summary>
    public class WordsHaveOneHomeTests
    {
        /// <summary>
        /// Each home, and the forms its words take in a line that glues them itself. A kind
        /// of option is searched only inside a string, since the code names its variables
        /// "selector" and "number" too. "on" and "off" are searched as a choice between the
        /// two: the settings file is read with the words on and off as well, and the mod's
        /// own options screen words its switches apart, in its own table, beside names of
        /// its own in English. A tab is searched where it follows a value put into a string,
        /// or is glued on as a string of its own: the code names its variables "tab" too, and
        /// the log writes "Tab" before a name. "selected" is searched alone in a string as
        /// well, as a list of a row's parts takes it, and after a value put into a string
        /// (round 137): the game's own members that say so begin with a capital, "IsSelected".
        /// "you" is searched after a comma, and where a line sets it or chooses it: the scene
        /// takes it from ShortWords too (round 139). The log of an attack's timing returns its
        /// own "you", a word of the log that is never spoken.
        /// "Character" is searched where it stands alone as a name, at the end of a line or a
        /// choice: the character sheet's heading has the same word for another use. A kingdom
        /// tab's name is searched at the end of a declaration and as a choice: the code reads
        /// the game's lists and members by the same names (round 139).
        /// "Selected:" is searched where a string begins with it, and "you have" before a value
        /// put into a string or where a string begins with it (round 142): the trade's "You
        /// have none to give back.", the order of battle's "Selected heroes:" and the board
        /// game's "Selected" before a square are other sentences of the mod's.
        /// </summary>
        private static readonly (string Home, string[] Glued)[] Homes =
        {
            ("src/BannerlordAccess/Services/RowWords.cs", new[]
            {
                "\", disabled",
                "\", heading\"",
                "\", submenu\"",
                "\", selected\"",
                "\"selected\"",
                "}, selected\"",
                "\"Unnamed choice\"",
                "\"Menu is empty\"",
                "\"Nothing focused\"",
            }),
            ("src/BannerlordAccess/Narration/OptionWords.cs", new[] { "toggle", "slider", "selector", "button", "number" }
                .SelectMany(KindInAString)
                .Concat(new[] { "\"on\" : \"off\"", "\"off\" : \"on\"", "} group" })
                .ToArray()),
            ("src/BannerlordAccess/Narration/TabWords.cs", new[] { "} tab\"", "} tab,", "\" tab\"", "\"Not narrated yet\"" }),
            ("src/BannerlordAccess/Services/ShortWords.cs", new[]
            {
                "\"locked\"",
                "\", locked\"",
                "}, locked\"",
                "\"unlocked\"",
                "\", you\"",
                "}, you\"",
                "= \"you\"",
                "? \"you\"",
                "\"Category\"",
                "\"Unknown\"",
                "\"Unnamed\"",
            }),
            ("src/BannerlordAccess/Services/PersonNames.cs", new[] { " trainer\"" }),
            ("src/BannerlordAccess/Services/FallbackNames.cs", new[]
            {
                "\"Unnamed item\"",
                "\"Unnamed option\"",
                "\"Character\";",
                "? \"Character\"",
                ": \"Character\"",
            }
                .Concat(new[] { "Clans", "Fiefs", "Policies", "Armies", "Diplomacy" }.SelectMany(KingdomTabName))
                .ToArray()),
            ("src/BannerlordAccess/Services/StateWords.cs", new[]
            {
                "\"ready to choose\"",
                "\"active\"",
                "\"not chosen\"",
                "\"choose the earlier perk first\"",
                "\"Locked. It keeps its value while other shares move.\"",
                "\"Unlocked.\"",
                "\"locked, cannot be changed\"",
            }),
            ("src/BannerlordAccess/Services/LabelWords.cs", new[] { "\"Selected:", "you have {", "\"you have " }),
            ("src/BannerlordAccess/Services/EngineWords.cs", new[]
            {
                "\"No encyclopedia entry here.\"",
                "\"The encyclopedia did not open.\"",
                "\"No more headings.\"",
                "\"Nothing to go back to.\"",
                "\"The board could not be read.\"",
                "\"No objectives.\"",
            }),
        };

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        /// <summary>A kind of option as a string of its own, alone or after a comma, or after a value put into a string.</summary>
        private static string[] KindInAString(string word) => new[] { $"\"{word}\"", $"\", {word}\"", $"}}, {word}" };

        /// <summary>A kingdom tab's name at the end of a declaration, or as a choice.</summary>
        private static string[] KingdomTabName(string name) => new[] { $"\"{name}\")", $"? \"{name}\"" };

        /// <summary>The lines of code, outside a word's home and outside comments, that write the word themselves.</summary>
        internal static IEnumerable<string> GluedElsewhere(IEnumerable<(string Name, string Text)> files)
        {
            foreach ((string name, string text) in files)
            {
                string[] lines = text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.StartsWith("//", StringComparison.Ordinal) || line.StartsWith("*", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    foreach ((string home, string[] glued) in Homes.Where(home => home.Home != name))
                    {
                        string? word = glued.FirstOrDefault(form => line.Contains(form));
                        if (word != null)
                        {
                            yield return $"{name}, line {i + 1}: {word}, whose home is {home}";
                        }
                    }
                }
            }
        }

        [Fact]
        public void No_screen_glues_a_word_of_the_mods_own_itself()
        {
            List<(string Name, string Text)> sources = RepositoryTree.Files(Root, ".cs")
                .Where(name => name.StartsWith("src/BannerlordAccess/", StringComparison.Ordinal))
                .Select(name => (name, File.ReadAllText(RepositoryTree.FullPath(Root, name))))
                .ToList();

            // Every home itself has to be among the files looked at.
            Assert.All(Homes, home => Assert.Contains(sources, source => source.Name == home.Home));

            Assert.Empty(GluedElsewhere(sources));
        }

        [Theory]
        [InlineData("text += \", selected\";", true)]
        [InlineData("return text + \", disabled\";", true)]
        [InlineData("private const string DisabledSuffix = \", disabled\";", true)]
        [InlineData("return name.Length > 0 ? name : \"Unnamed choice\";", true)]
        [InlineData("return \"Menu is empty\";", true)]
        [InlineData("text += \", \" + RowWords.Selected();", false)]
        [InlineData("/// spoken as \", selected\".", false)]
        [InlineData("// a row \", heading\" in the log", false)]
        [InlineData("case BooleanTypeName: return \"toggle\";", true)]
        [InlineData("return $\"{name}, slider, {value}\";", true)]
        [InlineData("case 2: return $\"{name}, selector, {SelectorValue(option)}\";", true)]
        [InlineData("case ActionTypeName: return \"button\";", true)]
        [InlineData("return $\"{name}, number, {value}\";", true)]
        [InlineData("return newValue ? \"on\" : \"off\";", true)]
        [InlineData("string Text() => $\"{label()}: {(isOn() ? \"on\" : \"off\")}\";", true)]
        [InlineData("return off ? \"off\" : \"on\";", true)]
        [InlineData("return groupHeader == null ? text : $\"{groupHeader} group. {text}\";", true)]
        [InlineData("case BooleanTypeName: return OptionWords.Toggle();", false)]
        [InlineData("return OptionWords.OnOrOff(newValue);", false)]
        [InlineData("case \"on\":", false)]
        [InlineData("new ModOptionChoice(\"false\", \"off\"),", false)]
        [InlineData("object? selector = ReflectionAccess.ReadProperty<object>(viewModel, selectorProperty, log);", false)]
        [InlineData("text.SetTextVariable(value.Key, number);", false)]
        [InlineData("string.Format(CultureInfo.InvariantCulture, \"{0} {1}\", kind, \"scene\", number)", false)]
        [InlineData("text += \", button\";", true)]
        [InlineData("// a toggle reads \"on\" : \"off\" here", false)]
        [InlineData("context.TabParts.Add($\"{tabName} tab\");", true)]
        [InlineData("return $\"{label} tab, {active + 1} of {KingdomTabs.Length}\";", true)]
        [InlineData("return name + \" tab\";", true)]
        [InlineData("context.TabParts.Add(\"Not narrated yet\");", true)]
        [InlineData("context.TabParts.Add(TabWords.Tab(tabName));", false)]
        [InlineData("_log.Info($\"Tab '{tabName}' has no narratable option shape.\");", false)]
        [InlineData("int tab = ShownTab;", false)]
        [InlineData("AttachHint = \"Not narrated yet; defaults are used. Enter continues, Escape goes back.\",", false)]
        [InlineData("parts.Add(\"selected\");", true)]
        [InlineData("When(Is(row, \"IsSelected\"), \"selected\"),", true)]
        [InlineData("said.Add($\"{after.Usage}, selected\");", true)]
        [InlineData("? $\"{Text(tab, hint)}, selected\" : Text(tab, hint),", true)]
        [InlineData("When(Is(row, \"IsSelected\"), RowWords.Selected()),", false)]
        [InlineData("bool selected = ReflectionAccess.ReadProperty<bool>(hero, \"IsSelected\", log);", false)]
        [InlineData("text += \", locked\";", true)]
        [InlineData("When(!Is(card, \"PlayerHasPiece\"), \"locked\"));", true)]
        [InlineData("case 0: return \"locked\";", true)]
        [InlineData("return $\"{WeaponName(weapon)}, {(Is(weapon, \"IsLocked\") ? \"locked\" : \"unlocked\")}\";", true)]
        [InlineData("return $\"{name}, locked\";", true)]
        [InlineData("line += \", you\";", true)]
        [InlineData("return $\"{HeroName(hero)}, you\";", true)]
        [InlineData("text: () => ComposeFaceGenTab(viewModel, log) ?? \"Category\",", true)]
        [InlineData("string tabName = activeCategory == null ? \"Unknown\" : name;", true)]
        [InlineData("private const string UnnamedItemText = \"Unnamed\";", true)]
        [InlineData("text += \", \" + ShortWords.Locked();", false)]
        [InlineData("bool Locked() => ReflectionAccess.ReadProperty<bool>(classVm, \"IsLocked\", log);", false)]
        [InlineData("disabledReason: () => \"locked, cannot be changed\",", true)]
        [InlineData("return locked ? \"Locked. It keeps its value while other shares move.\" : \"Unlocked.\";", true)]
        [InlineData("return \"Unlocked.\";", true)]
        [InlineData("return \"Locked. It keeps its value while other shares move.\";", true)]
        [InlineData("case 1: return \"ready to choose\";", true)]
        [InlineData("case 2: return \"active\";", true)]
        [InlineData("case 3: return \"not chosen\";", true)]
        [InlineData("case 4: return \"choose the earlier perk first\";", true)]
        [InlineData("case 2: return Services.StateWords.PerkActive();", false)]
        [InlineData("disabledReason: Services.StateWords.TroopLocked,", false)]
        [InlineData("? \"It keeps its value while other shares move. Space unlocks it\"", false)]
        [InlineData("bool active = ReflectionAccess.ReadProperty<bool>(perk, \"IsActive\", log);", false)]
        [InlineData("identity: \"only unlocked\"));", false)]
        [InlineData("public const string You = \"you\";", true)]
        [InlineData("return agent.IsMainAgent ? \"you\" : agent.Name;", true)]
        [InlineData("return agent.IsMainAgent ? SceneObjectWords.You() : agent.Name;", false)]
        [InlineData("return \"you\";", false)]
        [InlineData("private const string UnnamedOptionText = \"Unnamed option\";", true)]
        [InlineData("return index >= 0 && index < flat.Count ? TextFor(flat[index]) : \"Unnamed item\";", true)]
        [InlineData("return index >= 0 && index < flat.Count ? TextFor(flat[index]) : FallbackNames.UnnamedItem();", false)]
        [InlineData("public const string Fallback = \"Character\";", true)]
        [InlineData("return string.IsNullOrWhiteSpace(gamesName) ? \"Character\" : gamesName!;", true)]
        [InlineData("return string.IsNullOrWhiteSpace(gamesName) ? gamesName! : \"Character\";", true)]
        [InlineData("return Speak(string.IsNullOrWhiteSpace(gamesName) ? gamesName! : \"Character\", log);", true)]
        [InlineData("flat.Add((\"Character\", null, \"heading\"));", false)]
        [InlineData("(\"FiefsText\", \"Settlement.Show\", \"Fiefs\"),", true)]
        [InlineData("label = label ?? \"Diplomacy\";", true)]
        [InlineData("(\"ClansText\", \"Clan.Show\", Services.FallbackNames.Clans),", false)]
        [InlineData("foreach (object army in ReflectionAccess.ReadList(tab, \"Armies\", log))", false)]
        [InlineData("(\"FiefsText\", \"Fiefs\", 5, 6),", false)]
        [InlineData("rows.Add(InfoRow(() => Services.LabelValue.Join(\"Clans\", ClanNames(tab, Item + clans, \"Hint.HintText\", log))));", false)]
        [InlineData("[\"tutorial_npc_basic_melee\"] = \"Melee trainer\",", true)]
        [InlineData("return \"Veteran trainer\";", true)]
        [InlineData("/// all Training Master in the game, read \"Melee trainer\", \"Rookie trainer\" and so on.", false)]
        [InlineData("string name = PersonNames.Of(agent.Character?.StringId, agent.Name);", false)]
        [InlineData("ChosenWeaponRow == null ? Text(_smithy, \"SelectItemToSmeltText\") : $\"Selected: {WeaponName(ChosenWeaponRow)}\";", true)]
        [InlineData("return \"Selected: \" + JoinWithAnd(chosen) + \".\";", true)]
        [InlineData("When(Number(weapon, \"NumOfItems\") > 1, $\"you have {Number(weapon, \"NumOfItems\")}\");", true)]
        [InlineData("Missing(recipe).Select(name => $\"not enough {name}, you have {Amount(name)}\").ToArray()),", true)]
        [InlineData("return \"you have \" + count;", true)]
        [InlineData("ChosenWeaponRow == null ? Text(_smithy, \"SelectItemToSmeltText\") : Services.LabelWords.Selected(WeaponName(ChosenWeaponRow));", false)]
        [InlineData("When(Number(weapon, \"NumOfItems\") > 1, Services.LabelWords.YouHave(Number(weapon, \"NumOfItems\")));", false)]
        [InlineData("return \"You have none to give back.\";", false)]
        [InlineData("return \"Selected heroes: none\";", false)]
        [InlineData("return $\"Selected {tileName}, {count}: {string.Join(\", \", names)}.\";", false)]
        [InlineData("_screenReader.Announce(\"Nothing to go back to.\", AnnouncementPriority.Interrupt);", true)]
        [InlineData("private const string NoEncyclopediaEntry = \"No encyclopedia entry here.\";", true)]
        [InlineData("return \"No encyclopedia entry here.\";", true)]
        [InlineData("_screenReader.Announce(text.Length > 0 ? text : \"No objectives.\", AnnouncementPriority.Interrupt);", true)]
        [InlineData("_log, \"grid gesture\", \"The board could not be read.\", () => gesture(context.Grid!));", true)]
        [InlineData("public const string NoMoreHeadings = \"No more headings.\";", true)]
        [InlineData("_screenReader.Announce(\"The encyclopedia did not open.\", AnnouncementPriority.Interrupt);", true)]
        [InlineData("_screenReader.Announce(EngineWords.NothingToGoBackTo, AnnouncementPriority.Interrupt);", false)]
        [InlineData("/// when false, Left says \"Nothing to go back to.\"", false)]
        [InlineData("return \"The encyclopedia is not available here.\";", false)]
        public void A_word_written_outside_its_home_is_named(string line, bool named)
        {
            Assert.Equal(named, GluedElsewhere(new[] { ("src/BannerlordAccess/Narration/Sample.cs", line) }).Any());
        }

        [Fact]
        public void A_word_in_its_own_home_is_not_named()
        {
            Assert.Empty(GluedElsewhere(new[]
            {
                ("src/BannerlordAccess/Services/RowWords.cs", "new ModText(\"BannerlordAccess.Row.Heading\", \", heading\")"),
                ("src/BannerlordAccess/Narration/OptionWords.cs", "new ModText(\"BannerlordAccess.Option.Toggle\", \"toggle\")"),
                ("src/BannerlordAccess/Narration/TabWords.cs", "new ModText(\"BannerlordAccess.Tab.NotNarrated\", \"Not narrated yet\")"),
                ("src/BannerlordAccess/Services/ShortWords.cs", "new ModText(\"BannerlordAccess.Row.Locked\", \"locked\")"),
                ("src/BannerlordAccess/Services/PersonNames.cs", "new ModText(\"BannerlordAccess.Person.MeleeTrainer\", \"Melee trainer\")"),
                ("src/BannerlordAccess/Services/FallbackNames.cs", "new ModText(\"BannerlordAccess.Name.UnnamedItem\", \"Unnamed item\");"),
                ("src/BannerlordAccess/Services/FallbackNames.cs", "new ModText(\"BannerlordAccess.Person.Unnamed\", \"Character\");"),
                ("src/BannerlordAccess/Services/FallbackNames.cs", "new ModText(\"BannerlordAccess.KingdomTab.Fiefs\", \"Fiefs\");"),
                ("src/BannerlordAccess/Services/StateWords.cs", "new ModText(\"BannerlordAccess.Perk.Active\", \"active\");"),
                ("src/BannerlordAccess/Services/StateWords.cs", "new ModText(\"BannerlordAccess.Share.Unlocked\", \"Unlocked.\");"),
                ("src/BannerlordAccess/Services/LabelWords.cs", "new ModText(\"BannerlordAccess.Label.Selected\", \"Selected: {SELECTION}\");"),
                ("src/BannerlordAccess/Services/LabelWords.cs", "new ModText(\"BannerlordAccess.Label.YouHave\", \"you have {COUNT}\");"),
                ("src/BannerlordAccess/Services/EngineWords.cs", "internal const string NoObjectives = \"No objectives.\";"),
            }));
        }

        [Fact]
        public void A_word_of_one_family_in_the_home_of_another_is_named()
        {
            Assert.Single(GluedElsewhere(new[] { ("src/BannerlordAccess/Services/RowWords.cs", "return \"toggle\";") }));
        }
    }
}
