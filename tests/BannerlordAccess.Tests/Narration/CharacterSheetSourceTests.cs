using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The character sheet (round 116, step 4 of the plan): every row it speaks, in order, the
    /// skill details behind Right, and what Space and Left and Right do. The fakes stand for
    /// the game's own view models of v1.5.7 and carry their names; the contract test holds them
    /// to the game. The sheet has been in the field since round 43; the two of its lines that
    /// waited longest for a check are confirmed by round 141's log and say so where they are pinned.
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class CharacterSheetSourceTests : ScreenBuilderTests
    {
        private const string Developer = "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper.";

        [StandsFor(Developer + "CharacterDeveloperVM")]
        private sealed class FakeSheet
        {
            public FakeHero CurrentCharacter { get; set; } = new FakeHero();

            public string CurrentCharacterNameText { get; set; } = "Polmarc";

            public FakeSelector CharacterList { get; } = new FakeSelector();

            public string SkillsText { get; set; } = "Skills";

            /// <summary>The title over what the hero does in the party, and over the fief they govern.</summary>
            public string? PartyRoleText { get; set; } = "Party Role";

            public FakeHint LevelHint { get; } = new FakeHint("Level");
        }

        [StandsFor("TaleWorlds.Core.ViewModelCollection.Selector.SelectorVM`1")]
        private sealed class FakeSelector
        {
            public int SelectedIndex { get; set; }

            public List<object> ItemList { get; } = new List<object> { new object() };

            /// <summary>What the game does once another hero is selected: it puts them on the sheet.</summary>
            [OnlyInTheFake]
            public Action<int> Selected { get; set; } = index => { };

            public void ExecuteSelectNextItem() => Select(Math.Min(SelectedIndex + 1, ItemList.Count - 1));

            public void ExecuteSelectPreviousItem() => Select(Math.Max(SelectedIndex - 1, 0));

            private void Select(int index)
            {
                SelectedIndex = index;
                Selected(index);
            }
        }

        [StandsFor(Developer + "CharacterDeveloperHeroItemVM")]
        private sealed class FakeHero
        {
            public string CurrentCharacterLevelLbl { get; set; } = "11";

            public string HeroNextLevelText { get; set; } = "Level: 12";

            public string LevelProgressText { get; set; } = "XP 340/500";

            // The level bar's own hint, which the mouse shows over the bar: not the icon's word.
            public FakeHint LevelHint { get; } = new FakeHint("Total skill points: 340. Next level at: 500.");

            public string FocusPointsText { get; set; } = "Focus points";

            public int UnspentCharacterPoints { get; set; } = 3;

            public int UnspentAttributePoints { get; set; } = 1;

            public List<object> Attributes { get; } = new List<object>();

            public List<object> Skills { get; } = new List<object>();

            public List<object> CharacterStats { get; } = new List<object>();

            public List<object> Traits { get; } = new List<object>();

            public FakePerkSelection PerkSelection { get; } = new FakePerkSelection();
        }

        /// <summary>The game's chooser between two perks. It takes the perk that was asked for at once, and is never seen up.</summary>
        [StandsFor(Developer + "PerkSelection.PerkSelectionVM")]
        private sealed class FakePerkSelection
        {
            public bool IsActive { get; set; }
        }

        [StandsFor(Developer + "CharacterAttributeItemVM")]
        private sealed class FakeAttribute
        {
            public FakeAttribute(string name, string abbreviation, int value)
            {
                AttributeType = new FakeAttributeType(name, name + " is how strong you are.");
                Name = abbreviation;
                AttributeValue = value;
            }

            public FakeAttributeType? AttributeType { get; set; }

            public string Name { get; }

            public int AttributeValue { get; }

            public bool CanAddPoint { get; set; }

            public List<object> BoundSkills { get; } = new List<object>();

            [OnlyInTheFake]
            public int PointsAdded { get; private set; }

            public void ExecuteAddAttributePoint() => PointsAdded++;
        }

        [StandsFor("TaleWorlds.Core.CharacterAttribute")]
        private sealed class FakeAttributeType
        {
            public FakeAttributeType(string name, string description)
            {
                Name = name;
                Description = description;
            }

            public string Name { get; }

            public string Description { get; }
        }

        [StandsFor(Developer + "AttributeBoundSkillItemVM")]
        private sealed class FakeBoundSkill
        {
            public FakeBoundSkill(string name)
            {
                Name = name;
            }

            public string Name { get; }
        }

        [StandsFor(Developer + "SkillVM")]
        private sealed class FakeSkill
        {
            public FakeSkill(string name, int level, int focus)
            {
                NameText = name;
                Level = level;
                CurrentFocusLevel = focus;
            }

            public string NameText { get; }

            public int Level { get; }

            public int CurrentFocusLevel { get; }

            public int NumOfUnopenedPerks { get; set; }

            public bool CanAddFocus { get; set; }

            public string DescriptionText { get; set; } = string.Empty;

            public FakeSkillObject Skill { get; } = new FakeSkillObject();

            public string AttributesText { get; set; } = string.Empty;

            public string CurrentLearningRateText { get; set; } = string.Empty;

            public string HowToLearnText { get; set; } = string.Empty;

            public string HowToLearnTitle { get; set; } = "How to learn";

            public List<object> SkillEffects { get; } = new List<object>();

            public List<object> Perks { get; } = new List<object>();

            /// <summary>The hint of the button that adds focus, which shows while it is grey too.</summary>
            public FakeHint AddFocusHint { get; } = new FakeHint();

            [OnlyInTheFake]
            public int FocusAdded { get; private set; }

            public void ExecuteAddFocus() => FocusAdded++;
        }

        [StandsFor("TaleWorlds.Core.SkillObject")]
        private sealed class FakeSkillObject
        {
            public List<object> Attributes { get; } = new List<object>();
        }

        [StandsFor("TaleWorlds.Core.ViewModelCollection.Generic.BindingListStringItem")]
        private sealed class FakeEffect
        {
            public FakeEffect(string item)
            {
                Item = item;
            }

            public string Item { get; }
        }

        [StandsFor(Developer + "PerkVM")]
        private sealed class FakePerk
        {
            public FakePerk(string name, int level, int state, string description = "")
            {
                Perk = new FakePerkObject(name, description);
                Level = level;
                PerkState = state;
            }

            public FakePerkObject? Perk { get; set; }

            public string PerkId { get; set; } = string.Empty;

            public int Level { get; }

            public int PerkState { get; set; }

            [OnlyInTheFake]
            public int SelectionsStarted { get; private set; }

            /// <summary>What the game does with the choice.</summary>
            [OnlyInTheFake]
            public Action Chosen { get; set; } = () => { };

            public void ExecuteStartSelection()
            {
                SelectionsStarted++;
                Chosen();
            }
        }

        [StandsFor("TaleWorlds.CampaignSystem.CharacterDevelopment.PerkObject")]
        private sealed class FakePerkObject
        {
            public FakePerkObject(string name, string description)
            {
                Name = name;
                Description = description;
            }

            public string Name { get; }

            public string Description { get; }
        }

        [StandsFor("TaleWorlds.Core.ViewModelCollection.Generic.StringPairItemVM")]
        private sealed class FakeStat
        {
            public FakeStat(string definition, string value)
            {
                Definition = definition;
                Value = value;
            }

            public string Definition { get; }

            public string Value { get; }
        }

        /// <summary>One hero with an attribute, two skills, a stat of each kind and a trait.</summary>
        private static (FakeSheet Sheet, FakeAttribute Vigor, FakeSkill OneHanded, FakeSkill Riding) Polmarc()
        {
            var sheet = new FakeSheet();
            FakeHero hero = sheet.CurrentCharacter;

            var vigor = new FakeAttribute("Vigor", "VIG", 4) { CanAddPoint = true };
            vigor.BoundSkills.Add(new FakeBoundSkill("One Handed"));
            vigor.BoundSkills.Add(new FakeBoundSkill("Two Handed"));
            hero.Attributes.Add(vigor);

            var oneHanded = new FakeSkill("One Handed", 45, 2) { NumOfUnopenedPerks = 1, CanAddFocus = true };
            oneHanded.DescriptionText = "Mastery of fighting with one-handed weapons.";
            oneHanded.Skill.Attributes.Add(new FakeAttributeType("Vigor", "unused"));
            oneHanded.AttributesText = "VIG";
            oneHanded.CurrentLearningRateText = "Learning rate: x1.20";
            oneHanded.HowToLearnText = "Hit enemies with one-handed weapons.";
            oneHanded.SkillEffects.Add(new FakeEffect("Damage: +4.5%"));
            oneHanded.Perks.Add(new FakePerk("Deadly Purpose", 25, 1, "Increases damage."));
            oneHanded.Perks.Add(new FakePerk("Wrapped Handles", 50, 0));
            hero.Skills.Add(oneHanded);

            var riding = new FakeSkill("Riding", 10, 0);
            hero.Skills.Add(riding);

            hero.CharacterStats.Add(new FakeStat("Surgeon", string.Empty));
            hero.CharacterStats.Add(new FakeStat("Clan", "Polmarc's clan"));
            hero.Traits.Add(new FakeEncyclopediaTrait("Mercy", "Mercy", 1, "Merciful", "An aversion to suffering."));
            return (sheet, vigor, oneHanded, riding);
        }

        // ---- the keys ----

        /// <summary>
        /// The keys name only keys that act on a keyboard. The game's reset of pending points
        /// has none: its Reset is a gamepad button only, and R is the game's Randomize, which
        /// this screen does not read (GauntletCharacterDeveloperScreen and
        /// GenericPanelGameKeyCategory, read from the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void The_keys_name_no_key_for_the_games_reset_which_has_none_on_a_keyboard()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);

            Assert.Equal(
                "Up and down browse. Space spends a point on the focused skill or attribute, and picks "
                    + "a perk that is ready to choose. Right opens a skill's details and perks, Left goes "
                    + "back. Left and Right on the hero row switch heroes; Q and E do too. Enter saves "
                    + "and closes, Escape cancels.",
                registry.Find(Developer + "CharacterDeveloperVM")!.AttachHint);
        }

        // ---- what the sheet says ----

        [Fact]
        public void The_sheet_reads_the_hero_the_points_and_each_section_in_order()
        {
            ListSource source = KnownScreens.CreateCharacterSheetSource(Polmarc().Sheet, Log)!;

            Assert.Equal(
                new[]
                {
                    "Hero: Polmarc",
                    "Level: 11, XP 340/500",
                    "Focus points: 3",
                    "Attribute points: 1",
                    "Attributes",
                    "Vigor: 4, can increase, governs One Handed, Two Handed. Vigor is how strong you are.",
                    "Skills",
                    "One Handed 45, focus 2, 1 perk to choose, can add focus",
                    "Riding 10, focus 0",
                    "Party Role",

                    // A whole text in the definition, and no colon after it, confirmed by round 141's log: "Engineer".
                    "Surgeon",
                    "Clan: Polmarc's clan",
                    "Traits",
                    "Mercy 1. Merciful. An aversion to suffering",
                },
                Rows(source));
        }

        /// <summary>
        /// Round 158: the heading over the hero's role is the screen's, read as it stands, like the
        /// one over the skills. The mod said "Character", which the screen has nowhere, and which
        /// stands in where the game has no word.
        /// </summary>
        [Fact]
        public void The_headings_over_the_skills_and_the_role_are_the_screens()
        {
            FakeSheet sheet = Polmarc().Sheet;
            ListSource source = KnownScreens.CreateCharacterSheetSource(sheet, Log)!;
            int skills = Array.IndexOf(Rows(source), "Skills");
            int role = Array.IndexOf(Rows(source), "Party Role");
            Assert.Equal(RowMarks.Heading, source.MarksAt!(skills));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(role));

            sheet.SkillsText = "Fertigkeiten";
            sheet.PartyRoleText = "Rolle";
            Assert.Equal("Fertigkeiten", source.TextAt(skills));
            Assert.Equal("Rolle", source.TextAt(role));

            foreach (string? missing in new[] { null, string.Empty })
            {
                sheet.PartyRoleText = missing;
                Assert.Equal("Character", source.TextAt(role));
            }
        }

        /// <summary>
        /// The level is the one the screen shows beside the hero's name: the game's level icon,
        /// named by its own hint, with the hero's level. The game's text that holds a word and a
        /// number, HeroNextLevelText, carries the next level and is hidden on the screen
        /// (CharacterDeveloperHeroItemVM and the prefab CharacterDeveloper.xml, read from the
        /// game, v1.5.7). Round 141's log heard "Level: 6" where the screen and the save showed 5.
        /// </summary>
        [Fact]
        public void The_level_row_says_the_level_beside_the_name_and_not_the_hidden_next_one()
        {
            FakeSheet sheet = Polmarc().Sheet;
            sheet.CurrentCharacter.CurrentCharacterLevelLbl = "5";
            sheet.CurrentCharacter.HeroNextLevelText = "Level: 6";
            sheet.CurrentCharacter.LevelProgressText = "XP 18592/19650";

            ListSource source = KnownScreens.CreateCharacterSheetSource(sheet, Log)!;

            Assert.Equal("Level: 5, XP 18592/19650", Rows(source)[1]);
        }

        [Fact]
        public void The_section_rows_are_headings_and_a_skill_row_opens_a_submenu()
        {
            ListSource source = KnownScreens.CreateCharacterSheetSource(Polmarc().Sheet, Log)!;
            RowMarks[] marks = Marks(source);

            Assert.Equal(new[] { 4, 6, 9, 12 }, Enumerable.Range(0, marks.Length).Where(index => marks[index] == RowMarks.Heading).ToArray());
            Assert.Equal(new[] { 7, 8 }, Enumerable.Range(0, marks.Length).Where(index => marks[index] == RowMarks.Submenu).ToArray());
            Assert.Equal("No action here.", new ListNavigator(source).Activate(4).Announcement);
        }

        [Fact]
        public void A_hero_among_several_is_counted_and_Left_and_Right_switch_heroes()
        {
            FakeSheet sheet = Polmarc().Sheet;
            sheet.CharacterList.ItemList.Add(new object());
            ListSource source = KnownScreens.CreateCharacterSheetSource(sheet, Log)!;

            Assert.Equal("Hero: Polmarc, 1 of 2", source.TextAt(0));

            sheet.CurrentCharacterNameText = "Gudra";
            Assert.Equal("Hero: Gudra, 2 of 2", source.AdjustAt!(0, 1));
            Assert.Equal(1, sheet.CharacterList.SelectedIndex);
            Assert.Equal("Hero: Gudra, 1 of 2", source.AdjustAt!(0, -1));
        }

        [Fact]
        public void Empty_traits_and_an_attribute_without_its_full_name_still_read()
        {
            (FakeSheet sheet, FakeAttribute vigor, _, _) = Polmarc();
            sheet.CurrentCharacter.Traits.Clear();
            vigor.AttributeType = null;
            vigor.CanAddPoint = false;
            sheet.SkillsText = string.Empty;
            ListSource source = KnownScreens.CreateCharacterSheetSource(sheet, Log)!;
            string[] rows = Rows(source);

            Assert.Equal("VIG: 4, governs One Handed, Two Handed", rows[5]);
            Assert.Equal("Skills", rows[6]);
            Assert.Equal("Traits, none", rows.Last());
        }

        /// <summary>A row asked for past the end of the sheet, or before its start, has a name of the mod's own.</summary>
        [Fact]
        public void A_row_past_the_end_reads_as_an_unnamed_item()
        {
            ListSource source = KnownScreens.CreateCharacterSheetSource(Polmarc().Sheet, Log)!;

            Assert.Equal("Unnamed item", source.TextAt(source.Count()));
            Assert.Equal("Unnamed item", source.TextAt(-1));
        }

        // ---- a skill's details ----

        [Fact]
        public void Right_on_a_skill_opens_its_details_and_perks_and_Left_goes_back()
        {
            ListSource source = KnownScreens.CreateCharacterSheetSource(Polmarc().Sheet, Log)!;

            Assert.Equal("One Handed. 2 perks. Left goes back.", source.AdjustAt!(7, 1));
            Assert.Equal(
                new[]
                {
                    "One Handed 45, focus 2, 1 perk to choose, can add focus",
                    "Mastery of fighting with one-handed weapons.",

                    // The attribute by its full name, confirmed by round 141's log: "Governed by Endurance".
                    "Governed by Vigor",
                    "Learning rate: x1.20",
                    "How to learn: Hit enemies with one-handed weapons.",
                    "Damage: +4.5%",
                    "Perks",
                    "Deadly Purpose, at 25, ready to choose. Increases damage.",
                    "Wrapped Handles, at 50, locked",
                },
                Rows(source));

            Assert.Equal("Skills.", source.AdjustAt!(0, -1));
            Assert.Equal("Hero: Polmarc", source.TextAt(0));
        }

        [Fact]
        public void A_skill_without_perks_or_attribute_names_says_so_in_its_details()
        {
            (FakeSheet sheet, _, _, FakeSkill riding) = Polmarc();
            riding.AttributesText = "END";
            ListSource source = KnownScreens.CreateCharacterSheetSource(sheet, Log)!;

            Assert.Equal("Riding. 0 perks. Left goes back.", source.AdjustAt!(8, 1));
            Assert.Equal(new[] { "Riding 10, focus 0", "Governed by END", "Perks, none" }, Rows(source));
        }

        /// <summary>
        /// Each state a perk can be in has words of its own (PerkVM.PerkStates, read from the
        /// game's code, v1.5.7): not earned, earned and ready, chosen, its other choice taken,
        /// and earned behind an earlier choice not made yet. The game shows them by the perk's
        /// look alone.
        /// </summary>
        [Fact]
        public void Each_state_of_a_perk_reads_in_words_of_its_own()
        {
            string[] rows = Rows(OneHandedWithAPerkInEachState());

            Assert.Equal(
                new[]
                {
                    "Wrapped Handles, at 25, locked",
                    "Deadly Purpose, at 25, ready to choose",
                    "Trained Hands, at 50, active",
                    "Shield Bash, at 50, not chosen",
                    "Counter Weight, at 75, choose the earlier perk first",
                },
                rows.Skip(rows.Length - 5));
        }

        /// <summary>
        /// The translation's fifth family (round 139): in German each state of a perk is said in
        /// German, after the game's name for the perk. "at" before its level stays the mod's
        /// English until a family takes it on.
        /// </summary>
        [Fact]
        public void In_German_each_state_of_a_perk_reads_in_German()
        {
            ListSource source = OneHandedWithAPerkInEachState();

            using (SpokenLanguage.German())
            {
                string[] rows = Rows(source);

                Assert.Equal(
                    new[]
                    {
                        "Wrapped Handles, at 25, gesperrt",
                        "Deadly Purpose, at 25, verfügbar",
                        "Trained Hands, at 50, aktiv",
                        "Shield Bash, at 50, nicht ausgewählt",
                        "Counter Weight, at 75, zuerst den vorherigen Vorteil auswählen",
                    },
                    rows.Skip(rows.Length - 5));
            }
        }

        /// <summary>The one-handed skill's details, opened, with one perk in each of the five states, in the game's order.</summary>
        private ListSource OneHandedWithAPerkInEachState()
        {
            (FakeSheet sheet, _, FakeSkill oneHanded, _) = Polmarc();
            oneHanded.Perks.Clear();
            oneHanded.Perks.Add(new FakePerk("Wrapped Handles", 25, 0));
            oneHanded.Perks.Add(new FakePerk("Deadly Purpose", 25, 1));
            oneHanded.Perks.Add(new FakePerk("Trained Hands", 50, 2));
            oneHanded.Perks.Add(new FakePerk("Shield Bash", 50, 3));
            oneHanded.Perks.Add(new FakePerk("Counter Weight", 75, 4));
            ListSource source = KnownScreens.CreateCharacterSheetSource(sheet, Log)!;
            source.AdjustAt!(7, 1);
            return source;
        }

        [Fact]
        public void A_perk_without_its_name_reads_its_id_without_the_path()
        {
            (FakeSheet sheet, _, FakeSkill oneHanded, _) = Polmarc();
            var perk = (FakePerk)oneHanded.Perks[1];
            perk.Perk = null;
            perk.PerkId = "SPPerks\\OneHandedWrappedHandles";
            ListSource source = KnownScreens.CreateCharacterSheetSource(sheet, Log)!;
            source.AdjustAt!(7, 1);

            Assert.Equal("One Handed Wrapped Handles, at 50, locked", Rows(source).Last());
        }

        // ---- what Space does ----

        [Fact]
        public void Space_spends_a_point_only_where_the_game_allows_one()
        {
            (FakeSheet sheet, FakeAttribute vigor, FakeSkill oneHanded, FakeSkill riding) = Polmarc();
            // Where a point can go, the hint's last line is what it costs, and no reason against it.
            oneHanded.AddFocusHint.HintText = "Focus Points\nCurrent focus amount: 2\nCost: 1";
            ListSource source = KnownScreens.CreateCharacterSheetSource(sheet, Log)!;

            new ListNavigator(source).Activate(5);
            new ListNavigator(source).Activate(7);
            new ListNavigator(source).Activate(8);

            Assert.Equal(1, vigor.PointsAdded);
            Assert.Equal(1, oneHanded.FocusAdded);
            Assert.Equal(0, riding.FocusAdded);
        }

        /// <summary>
        /// Round 154, from the owner's log: Space on a skill whose focus could not rise read the
        /// row again, and nothing said why. The game says it in the hint of the grey button that
        /// adds focus, on its last line: "Focus Points", "Current focus amount: 0", then the
        /// reason (SkillVM.RefreshCanAddFocus and CampaignUIHelper.GetAddFocusHintString, read
        /// from the game's code, v1.5.7). Space says the skill and that reason, by the owner's
        /// answer of round 155, and adds nothing.
        /// </summary>
        [Theory]
        [InlineData("You don't have enough points", "Riding. You don't have enough points.")]
        [InlineData("You don't have enough points.", "Riding. You don't have enough points.")]
        [InlineData("You cannot give anymore focus points to this skill", "Riding. You cannot give anymore focus points to this skill.")]
        public void Space_on_a_skill_whose_focus_cannot_rise_says_the_skill_and_the_games_reason(string reason, string said)
        {
            (FakeSheet sheet, _, _, FakeSkill riding) = Polmarc();
            riding.AddFocusHint.HintText = "Focus Points\nCurrent focus amount: 0\n" + reason;
            ListSource source = KnownScreens.CreateCharacterSheetSource(sheet, Log)!;
            var navigator = new ListNavigator(source);

            Assert.Equal(said, Refused(navigator, 8));

            // The first row of the skill's details is the skill as well.
            source.AdjustAt!(8, 1);
            Assert.Equal(said, Refused(navigator, 0));
            Assert.Equal(0, riding.FocusAdded);
        }

        /// <summary>Where the hint gives no reason, Space answers as before: the row again.</summary>
        [Fact]
        public void Space_on_a_skill_whose_hint_gives_no_reason_answers_as_before()
        {
            (FakeSheet sheet, _, _, FakeSkill riding) = Polmarc();
            ListSource source = KnownScreens.CreateCharacterSheetSource(sheet, Log)!;

            ActivationResult result = new ListNavigator(source).Activate(8);

            Assert.True(result.Activated);
            Assert.Equal(0, riding.FocusAdded);
        }

        [Fact]
        public void Space_opens_the_games_chooser_only_for_a_perk_that_is_ready_to_choose()
        {
            (FakeSheet sheet, _, FakeSkill oneHanded, _) = Polmarc();
            ListSource source = KnownScreens.CreateCharacterSheetSource(sheet, Log)!;
            source.AdjustAt!(7, 1);

            new ListNavigator(source).Activate(7);
            new ListNavigator(source).Activate(8);

            Assert.Equal(1, ((FakePerk)oneHanded.Perks[0]).SelectionsStarted);
            Assert.Equal(0, ((FakePerk)oneHanded.Perks[1]).SelectionsStarted);
        }

        /// <summary>
        /// Round 155, the owner's answer: Space on a perk that cannot be chosen read its whole row
        /// again, description and all. The game gives no reason there (PerkVM.ExecuteStartSelection,
        /// read from the game's code, v1.5.7), so Space says the short name and the state.
        /// </summary>
        [Fact]
        public void Space_on_a_perk_that_cannot_be_chosen_says_its_name_and_its_state()
        {
            ListSource source = OneHandedWithAPerkInEachState();
            var navigator = new ListNavigator(source);
            int locked = source.Count() - 5;

            Assert.Equal("Wrapped Handles, locked.", Refused(navigator, locked));
            Assert.True(navigator.Activate(locked + 1).Activated);
            Assert.Equal("Trained Hands, active.", Refused(navigator, locked + 2));
            Assert.Equal("Shield Bash, not chosen.", Refused(navigator, locked + 3));
            Assert.Equal("Counter Weight, choose the earlier perk first.", Refused(navigator, locked + 4));
        }

        /// <summary>The same for an attribute with no point to give: its name and its value, without the skills it governs.</summary>
        [Fact]
        public void Space_on_an_attribute_with_no_point_to_give_says_its_name_and_its_value()
        {
            (FakeSheet sheet, FakeAttribute vigor, _, _) = Polmarc();
            vigor.CanAddPoint = false;
            var navigator = new ListNavigator(KnownScreens.CreateCharacterSheetSource(sheet, Log)!);

            Assert.Equal("Vigor: 4.", Refused(navigator, 5));
            Assert.Equal(0, vigor.PointsAdded);
        }

        // ---- another hero on the sheet ----

        /// <summary>
        /// The sheet as a player has it, with Polmarc on it, the second of three heroes. Another
        /// one who is selected comes onto the sheet, as in the game.
        /// </summary>
        /// <param name="first">The name of the first hero.</param>
        private (ScreenInPlay Screen, FakeSheet Sheet, FakeSkill OneHanded) PolmarcAmongThree(string first = "Gudra")
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            (FakeSheet sheet, _, FakeSkill oneHanded, _) = Polmarc();
            var heroes = new[]
            {
                (Hero: new FakeHero(), Name: first),
                (Hero: sheet.CurrentCharacter, Name: "Polmarc"),
                (Hero: new FakeHero(), Name: "Ira"),
            };
            sheet.CharacterList.ItemList.Add(new object());
            sheet.CharacterList.ItemList.Add(new object());
            sheet.CharacterList.SelectedIndex = 1;
            var screen = new ScreenInPlay(registry.Find(Developer + "CharacterDeveloperVM")!, sheet, Log);
            sheet.CharacterList.Selected = index =>
            {
                sheet.CurrentCharacterNameText = heroes[index].Name;
                sheet.CurrentCharacter = heroes[index].Hero;
                screen.Report("CurrentCharacter");
            };
            return (screen, sheet, oneHanded);
        }

        private static void Down(ScreenInPlay screen, int times)
        {
            for (int i = 0; i < times; i++)
            {
                screen.Keys.MoveNext();
            }
        }

        /// <summary>
        /// Round 164. Left and Right on the hero row go on from hero to hero. The first press used to
        /// take the cursor off the row, so a second one did nothing and said nothing.
        /// </summary>
        [Fact]
        public void Left_and_Right_go_on_from_hero_to_hero()
        {
            (ScreenInPlay screen, _, _) = PolmarcAmongThree();
            Down(screen, 1);

            Assert.Equal(new[] { "Hero: Gudra, 1 of 3" }, screen.Said(() => screen.Keys.AdjustCurrent(-1)));
            Assert.Equal(new[] { "Hero: Polmarc, 2 of 3" }, screen.Said(() => screen.Keys.AdjustCurrent(1)));
            Assert.Equal(new[] { "Hero: Ira, 3 of 3" }, screen.Said(() => screen.Keys.AdjustCurrent(1)));
            Assert.Equal(new[] { "Level: 11, XP 340/500, 2 of 8" }, screen.Said(() => screen.Keys.MoveNext()));
        }

        /// <summary>
        /// With Q and E the game puts another hero on the sheet by itself, and the sheet says who:
        /// each time, also after Left and Right, and also where two are called the same.
        /// </summary>
        [Theory]
        [InlineData("Gudra")]
        [InlineData("Polmarc")]
        public void The_games_own_keys_for_another_hero_are_answered_by_the_name(string first)
        {
            (ScreenInPlay screen, FakeSheet sheet, _) = PolmarcAmongThree(first);
            Assert.Equal(new[] { $"Character sheet. {first}" }, screen.Said(sheet.CharacterList.ExecuteSelectPreviousItem));
            Assert.Equal(new[] { "Character sheet. Polmarc" }, screen.Said(sheet.CharacterList.ExecuteSelectNextItem));

            Down(screen, 1);
            screen.Said(() => screen.Keys.AdjustCurrent(-1));
            Assert.Equal(new[] { "Character sheet. Polmarc" }, screen.Said(sheet.CharacterList.ExecuteSelectNextItem));
        }

        /// <summary>
        /// Round 164. After each perk the game fills its list of heroes anew
        /// (CharacterDeveloperVM.OnPerkSelection, read from the game's code, v1.5.7). While it is at
        /// it the first hero is on the sheet, and then the companion again, all in one frame:
        /// nobody sees it. A session's log had both names before every such answer.
        /// </summary>
        [Fact]
        public void A_perk_chosen_for_a_companion_is_answered_by_the_perk_alone()
        {
            (ScreenInPlay screen, FakeSheet sheet, FakeSkill oneHanded) = PolmarcAmongThree();
            var perk = (FakePerk)oneHanded.Perks[0];
            perk.Chosen = () =>
            {
                perk.PerkState = 2;
                sheet.CharacterList.Selected(0);
                sheet.CharacterList.Selected(1);
            };
            Down(screen, 8);
            screen.Keys.AdjustCurrent(1);
            Down(screen, 8);

            Assert.Equal(
                new[] { "Deadly Purpose, at 25, active. Increases damage. 8 of 9" }, screen.Said(screen.Keys.ActivateCurrentItem));
        }

        /// <summary>A skill's details are another list: browsing starts at its top, and at the sheet's once they are closed.</summary>
        [Fact]
        public void A_skills_details_and_the_way_back_start_at_the_top()
        {
            (ScreenInPlay screen, _, _) = PolmarcAmongThree();
            Down(screen, 1);
            screen.Keys.AdjustCurrent(-1);
            screen.Keys.AdjustCurrent(1);
            Down(screen, 7);

            Assert.Equal("One Handed. 2 perks. Left goes back.", screen.Said(() => screen.Keys.AdjustCurrent(1)).Last());
            Assert.Equal(
                "One Handed 45, focus 2, 1 perk to choose, can add focus, 1 of 9", screen.Said(() => screen.Keys.MoveNext()).Last());
            Assert.Equal("Skills.", screen.Said(() => screen.Keys.AdjustCurrent(-1)).Last());
            Assert.Equal("Hero: Polmarc, 2 of 3, 1 of 14", screen.Said(() => screen.Keys.MoveNext()).Last());
        }

        /// <summary>What Space answers on a row where the game takes nothing.</summary>
        private static string Refused(ListNavigator navigator, int index)
        {
            ActivationResult result = navigator.Activate(index);
            Assert.False(result.Activated);
            return result.Announcement;
        }
    }
}
