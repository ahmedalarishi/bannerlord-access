using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Every fake that stands for a game type carries only names that type has (round 116).
    /// This is how a hand-built screen's names are checked exactly: its tests run the builder
    /// over the fakes, and the fakes are held to the game here. The samples planted below
    /// stand for real types with names those types lack; the real check leaves them out.
    /// </summary>
    public sealed class FakeContractTests : IDisposable
    {
        private readonly GameMetadata _game = new GameMetadata();

        public void Dispose() => _game.Dispose();

        private Type? FindGameType(string fullName)
        {
            return _game.Assemblies.Select(assembly => assembly.GetType(fullName)).FirstOrDefault(type => type != null);
        }

        // ---- the real fakes ----

        /// <summary>The names in the texts that the mod's library holds. In a text a name can stand behind a dot, behind a condition with its "?", and behind a label with its "=".</summary>
        private static HashSet<string> WrittenAsTextByTheMod()
        {
            using var library = new PEReader(File.OpenRead(typeof(ModRoot).Assembly.Location));
            MetadataReader reader = library.GetMetadataReader();
            var names = new HashSet<string>(StringComparer.Ordinal);
            UserStringHandle text = MetadataTokens.UserStringHandle(0);
            do
            {
                names.UnionWith(reader.GetUserString(text).Split('.', '?', '='));
                text = reader.GetNextHandle(text);
            }
            while (!text.IsNil);

            return names;
        }

        [Fact]
        public void Every_fake_of_a_game_type_carries_only_names_the_type_has()
        {
            List<Type> fakes = typeof(StandsForAttribute).Assembly.GetTypes()
                .Where(type => type.GetCustomAttribute<StandsForAttribute>() != null && type.DeclaringType != typeof(FakeContractTests))
                .ToList();

            // A moved attribute must not pass as "every fake is fine".
            Assert.True(fakes.Count >= 180, $"Only {fakes.Count} fakes that stand for a game type were found.");
            HashSet<string> written = WrittenAsTextByTheMod();
            Assert.True(written.Count >= 3000, $"Only {written.Count} names and words were found in the texts of the mod's library.");
            // Written alone, behind a dot and behind a condition.
            Assert.Subset(written, new HashSet<string> { "ExecuteShowWarLogs", "AvailableGovernors", "WinnerIntro" });

            Problems.AssertNone(fakes.SelectMany(fake => FakeContract.ProblemsOf(fake, FindGameType, written.Contains)));
        }

        // ---- the check can fail ----

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper.SkillVM")]
        private sealed class PlantedSkill
        {
            public int Level { get; set; }

            public string NoSuchMemberOnSkills { get; set; } = string.Empty;

            [OnlyInTheFake]
            public int Counted { get; set; }

            public void ExecuteAddFocus()
            {
            }

            public void NoSuchMethodOnSkills()
            {
            }
        }

        [StandsFor("TaleWorlds.CampaignSystem.CharacterDevelopment.PerkObject")]
        private sealed class PlantedPerkObject
        {
            /// <summary>Declared on a base type of the game's, not on the type itself.</summary>
            public string StringId { get; set; } = string.Empty;
        }

        /// <summary>A part that two fakes share, standing for no game type of its own.</summary>
        private abstract class PlantedSharedPart
        {
            public int Level { get; set; }

            public string NoSuchMemberInTheSharedPart { get; set; } = string.Empty;
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper.SkillVM")]
        private sealed class PlantedSkillOnASharedPart : PlantedSharedPart
        {
        }

        /// <summary>A fake built on a type from outside the fakes, whose members the game type does not have.</summary>
        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper.SkillVM")]
        private sealed class PlantedSkillOnAFrameworkList : System.Collections.ObjectModel.Collection<int>
        {
            public int Level { get; set; }
        }

        [StandsFor("TaleWorlds.NoSuchNamespace.NoSuchViewModel")]
        private sealed class PlantedNowhere
        {
            public int Anything { get; set; }
        }

        [StandsFor("TaleWorlds.Core.ViewModelCollection.Information.BasicTooltipViewModel")]
        private sealed class PlantedTooltip
        {
#pragma warning disable CS0414 // only the names count here
            private readonly Func<string>? _hintProperty;
            private readonly Func<string>? _noSuchFieldOnTooltips;
#pragma warning restore CS0414

            public PlantedTooltip()
            {
                _hintProperty = null;
                _noSuchFieldOnTooltips = null;
            }
        }

        /// <summary>None of these is public. The first is the game's, private there as well, and the last is a helper of the fake's own.</summary>
        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.Diplomacy.KingdomDiplomacyVM")]
        private sealed class PlantedDiplomacy
        {
            private void ExecuteShowWarLogs()
            {
            }

            private void NoSuchHiddenMethodOnDiplomacy()
            {
            }

            private bool NoSuchHiddenPropertyOnDiplomacy => true;

            private void Help()
            {
            }
        }

        /// <summary>The game's battle has the method twice, with nothing and with a side. None of that name takes two things.</summary>
        [StandsFor("TaleWorlds.CampaignSystem.MapEvents.MapEvent")]
        private sealed class PlantedBattle
        {
            public int GetNumberOfInvolvedMen() => 0;

            public int GetNumberOfInvolvedMen(int side) => side;

            public int GetNumberOfInvolvedMen(int side, int more) => side + more;
        }

        /// <summary>The game has the field, and has it on the base type of all these panels, where it is private.</summary>
        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay.ArmyMenuOverlayVM")]
        private sealed class PlantedPanel
        {
#pragma warning disable CS0414 // only the name counts here
            private readonly bool _closedHandled;
#pragma warning restore CS0414

            public PlantedPanel()
            {
                _closedHandled = true;
            }
        }

        /// <summary>A part of a fake with the same field, for everybody to see.</summary>
        private abstract class PlantedOpenPart
        {
            public bool _closedHandled = true;
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay.ArmyMenuOverlayVM")]
        private sealed class PlantedPanelOnAnOpenPart : PlantedOpenPart
        {
        }

        /// <summary>A part that hides it, as the game's does.</summary>
        private abstract class PlantedHidingPart
        {
#pragma warning disable CS0169 // only the name counts here
            private readonly bool _closedHandled;
#pragma warning restore CS0169
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay.ArmyMenuOverlayVM")]
        private sealed class PlantedPanelOnAHidingPart : PlantedHidingPart
        {
        }

        /// <summary>
        /// Every name is the game's. There the first leads to a persuasion, the second to answers, and the
        /// third to one answer and not to a list.
        /// </summary>
        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Conversation.MissionConversationVM")]
        private sealed class PlantedConversation
        {
            public PlantedPerkObject? Persuasion { get; set; }

            public List<PlantedPerkObject> AnswerList { get; } = new List<PlantedPerkObject>();

            public List<PlantedAnswer> CurrentSelectedAnswer { get; } = new List<PlantedAnswer>();

            /// <summary>Any thing at all: that claims nothing about what the game's gives.</summary>
            public object? DefenderLeader { get; set; }
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Conversation.ConversationItemVM")]
        private sealed class PlantedAnswer
        {
        }

        /// <summary>One value of the game's by a name it does not have, and one by a number it does not have.</summary>
        [StandsFor("TaleWorlds.CampaignSystem.Inventory.InventoryLogic+InventorySide")]
        private enum PlantedSide
        {
            OtherInventory,
            NoSuchSideOnTheScreen,
            CivilianEquipment = 4,
        }

        /// <summary>A helper of the game's with static functions alone, and one it does not have.</summary>
        [StandsFor("SandBox.ViewModelCollection.SandBoxUIHelper")]
        private static class PlantedHelper
        {
            public static string GetSiegeEngineTooltip(object engine) => engine.ToString();

            public static string NoSuchFunctionOnTheHelper() => string.Empty;

            [OnlyInTheFake]
            public static string Counted() => string.Empty;
        }

        /// <summary>
        /// Round 163: a fake of a helper with static functions alone has nothing else to be held to.
        /// On a fake of an object a static member is the fake's own, such as a way to make one.
        /// </summary>
        [Fact]
        public void The_functions_of_a_static_helper_are_held_to_the_game_as_well()
        {
            string problem = Assert.Single(FakeContract.ProblemsOf(typeof(PlantedHelper), FindGameType));

            Assert.Contains("NoSuchFunctionOnTheHelper", problem);
        }

        /// <summary>An enum is held by its values: the mod reads them by their names, and their numbers too.</summary>
        [Fact]
        public void A_value_that_the_games_enum_lacks_or_numbers_otherwise_is_named()
        {
            IReadOnlyList<string> problems = FakeContract.ProblemsOf(typeof(PlantedSide), FindGameType);

            Assert.Equal(2, problems.Count);
            Assert.Contains(problems, problem => problem.Contains("NoSuchSideOnTheScreen"));
            Assert.Contains(problems, problem => problem.Contains("CivilianEquipment"));
        }

        /// <summary>
        /// The mod reads joined names, such as "DialogController.AnswerList", and the second is read from
        /// whatever the first gives. So a member that leads to another fake is held to lead there in the game.
        /// </summary>
        [Fact]
        public void A_member_that_leads_to_another_type_than_the_games_is_named()
        {
            IReadOnlyList<string> problems = FakeContract.ProblemsOf(typeof(PlantedConversation), FindGameType);

            Assert.Equal(3, problems.Count);
            Assert.Contains(problems, problem => problem.Contains("Persuasion") && problem.Contains("PerkObject"));
            Assert.Contains(problems, problem => problem.Contains("AnswerList") && problem.Contains("PerkObject"));
            Assert.Contains(problems, problem => problem.Contains("CurrentSelectedAnswer"));
        }

        [Fact]
        public void A_name_the_game_type_lacks_is_named_and_one_it_has_is_not()
        {
            IReadOnlyList<string> problems = FakeContract.ProblemsOf(typeof(PlantedSkill), FindGameType);

            Assert.Equal(2, problems.Count);
            Assert.Contains(problems, problem => problem.Contains("NoSuchMemberOnSkills"));
            Assert.Contains(problems, problem => problem.Contains("NoSuchMethodOnSkills"));
        }

        [Fact]
        public void A_name_from_a_base_type_of_the_game_counts()
        {
            Assert.Empty(FakeContract.ProblemsOf(typeof(PlantedPerkObject), FindGameType));
        }

        /// <summary>
        /// Round 153: the six decisions between two kingdoms have the same members on six game
        /// types that share no type of the game's. Their fakes share them in a part that stands
        /// for nothing of its own, and its members are held to the type of each fake built on it.
        /// </summary>
        [Fact]
        public void A_shared_part_that_stands_for_nothing_is_held_to_the_type_of_the_fake_built_on_it()
        {
            string problem = Assert.Single(FakeContract.ProblemsOf(typeof(PlantedSkillOnASharedPart), FindGameType));

            Assert.Contains("NoSuchMemberInTheSharedPart", problem);
        }

        /// <summary>
        /// Round 153: only a base among the fakes is a part of a fake. A base from outside them,
        /// such as a list of the framework's, brings members the game type has no need of.
        /// </summary>
        [Fact]
        public void A_base_from_outside_the_fakes_is_not_held_to_the_game_type()
        {
            Assert.Empty(FakeContract.ProblemsOf(typeof(PlantedSkillOnAFrameworkList), FindGameType));
        }

        [Fact]
        public void A_private_field_is_held_to_the_game_as_well()
        {
            string problem = Assert.Single(FakeContract.ProblemsOf(typeof(PlantedTooltip), FindGameType));

            Assert.Contains("_noSuchFieldOnTooltips", problem);
        }

        /// <summary>
        /// The mod calls some of the game's private methods by a name written as text, and the fakes have
        /// them private too. Without this such a key could do nothing after an update, and every test pass.
        /// </summary>
        [Fact]
        public void A_hidden_member_is_held_to_the_game_where_the_mod_writes_its_name_as_text()
        {
            var written = new[] { "ExecuteShowWarLogs", "NoSuchHiddenMethodOnDiplomacy", "NoSuchHiddenPropertyOnDiplomacy" };

            IReadOnlyList<string> problems = FakeContract.ProblemsOf(typeof(PlantedDiplomacy), FindGameType, written.Contains);

            Assert.Equal(2, problems.Count);
            Assert.Contains(problems, problem => problem.Contains("the method NoSuchHiddenMethodOnDiplomacy"));
            Assert.Contains(problems, problem => problem.Contains("the member NoSuchHiddenPropertyOnDiplomacy"));
        }

        /// <summary>
        /// The mod calls a method by its name and hands it as many things as the stand-in takes. Where an update
        /// gives the game's one more, the call finds no method, and the key does nothing.
        /// </summary>
        [Fact]
        public void A_method_that_takes_another_number_of_things_than_the_games_is_named()
        {
            string problem = Assert.Single(FakeContract.ProblemsOf(typeof(PlantedBattle), FindGameType));

            Assert.Contains("GetNumberOfInvolvedMen", problem);
            Assert.Contains("takes 2", problem);
        }

        /// <summary>
        /// A read by name finds what the thing's own type has, and what its base types let it see. A private
        /// field of a base type is not among that, so a fake that has it on itself, or that has a part which
        /// lets it be seen, would answer where the game does not.
        /// </summary>
        [Theory]
        [InlineData(typeof(PlantedPanel))]
        [InlineData(typeof(PlantedPanelOnAnOpenPart))]
        public void A_name_that_the_game_keeps_private_on_a_base_type_is_named(Type fake)
        {
            string problem = Assert.Single(FakeContract.ProblemsOf(fake, FindGameType));

            Assert.Contains("_closedHandled", problem);
            Assert.Contains("GameMenuOverlay", problem);
        }

        [Fact]
        public void A_part_of_a_fake_may_hide_what_the_games_base_type_hides()
        {
            Assert.Empty(FakeContract.ProblemsOf(typeof(PlantedPanelOnAHidingPart), FindGameType));
        }

        [Fact]
        public void A_game_type_that_is_not_there_is_named()
        {
            string problem = Assert.Single(FakeContract.ProblemsOf(typeof(PlantedNowhere), FindGameType));

            Assert.Contains("TaleWorlds.NoSuchNamespace.NoSuchViewModel", problem);
        }
    }
}
