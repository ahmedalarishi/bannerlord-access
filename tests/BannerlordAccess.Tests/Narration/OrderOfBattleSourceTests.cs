using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The Order of Battle full pass (round 67): formations read class, count and
    /// captain; Space selects heroes and assigns the single selected hero as
    /// captain through the game's own ExecuteAcceptCaptain; the alternate action
    /// adds hero troops or removes a captain; Left/Right cycle the class selector
    /// or move a class percentage through the Weight setter; the begin row obeys
    /// CanStartMission. Round 70 (user field round): every control carries a live
    /// hint saying what it does, share rows explain the game's model (a share is
    /// adjustable only while another formation holds the same troop type; the lock
    /// merely protects a share from rebalancing), and unset slots are skipped by
    /// the game's own IsUnset flag (the 1.4.8 enum aliases the unset value as
    /// "Unset", which the old name check never matched).
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class OrderOfBattleSourceTests : ScreenBuilderTests
    {
        [StandsFor("TaleWorlds.MountAndBlade.Agent")]
        private sealed class FakeAgent
        {
            public FakeAgent(string name)
            {
                Name = name;
                Character = new FakeCharacter(name);
            }

            public string Name { get; }

            public FakeCharacter Character { get; }
        }

        /// <summary>A hero to assign. Their page in the encyclopedia is told by the row's type's name, so the fake has the game's.</summary>
        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.OrderOfBattle." + nameof(OrderOfBattleHeroItemVM))]
        private sealed class OrderOfBattleHeroItemVM
        {
            public OrderOfBattleHeroItemVM(string name, bool isMainHero = false)
            {
                Agent = new FakeAgent(name);
                IsMainHero = isMainHero;
            }

            public FakeAgent Agent { get; }

            public bool IsMainHero { get; }

            public bool IsSelected { get; set; }

            public bool IsDisabled { get; set; }

            public bool IsShown { get; set; } = true;

            public FakeBasicTooltip? Tooltip { get; set; }

            [OnlyInTheFake]
            public int Selections { get; private set; }

            private void ExecuteSelection() => Selections++;
        }

        /// <summary>A share of a troop type in a formation. Period tells it from the other rows by its type's name, so the fake has the game's.</summary>
        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.OrderOfBattle." + nameof(OrderOfBattleFormationClassVM))]
        private sealed class OrderOfBattleFormationClassVM
        {
            public OrderOfBattleFormationClassVM(string className, int weight)
            {
                Class = className;
                Weight = weight;
            }

            public string Class { get; }

            public int Weight { get; set; }

            // The game's str_LEFT_over_RIGHT: "{LEFT} / {RIGHT}" (spaces around the slash).
            public string TroopCountText { get; set; } = "12 / 30";

            public bool IsAdjustable { get; set; } = true;

            public bool IsLocked { get; set; }

            public bool IsUnset { get; set; }

            public FakeHint LockWeightHint { get; } = new FakeHint("Lock troop percentage from relative changes.");
        }

        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.OrderOfBattle.OrderOfBattleFormationItemVM")]
        private sealed class FakeFormation
        {
            public FakeFormation(string title)
            {
                TitleText = title;
                FormationClassSelector.ItemList.ForEach(item => item.Hint = new FakeHint(item.StringItem));
            }

            public string TitleText { get; }

            public bool HasFormation { get; set; } = true;

            public int TroopCount { get; set; } = 24;

            public bool HasCaptain { get; set; }

            public OrderOfBattleHeroItemVM? Captain { get; set; }

            public bool IsAdjustable { get; set; } = true;

            public FakeHint CantAdjustHint { get; } = new FakeHint("You're not leading this battle.");

            // In the game's order, the unset one first, and each with its name in the hint too (v1.5.7).
            public FakeSelector FormationClassSelector { get; } = new FakeSelector(1, "Unset", "Infantry", "Ranged");

            public List<OrderOfBattleFormationClassVM> Classes { get; } = new List<OrderOfBattleFormationClassVM>();

            public List<OrderOfBattleHeroItemVM> HeroTroops { get; } = new List<OrderOfBattleHeroItemVM>();

            public FakeBasicTooltip? Tooltip { get; set; }

            [OnlyInTheFake]
            public int CaptainAccepts { get; private set; }

            [OnlyInTheFake]
            public int HeroTroopAccepts { get; private set; }

            public void ExecuteAcceptCaptain() => CaptainAccepts++;

            public void ExecuteAcceptHeroTroops() => HeroTroopAccepts++;
        }

        [StandsFor("SandBox.ViewModelCollection.SPOrderOfBattleVM")]
        private sealed class FakeDeployment
        {
            /// <summary>The game shows the screen under this, only where the player can deploy (OrderOfBattleVM, v1.5.7).</summary>
            public bool IsEnabled { get; set; } = true;

            public bool IsPlayerGeneral { get; set; } = true;

            public int SelectedHeroCount { get; set; }

            public OrderOfBattleHeroItemVM? LastSelectedHeroItem { get; set; }

            public bool CanStartMission { get; set; } = true;

            public FakeHint MissingFormationsHint { get; } = new FakeHint("Assign a troop type to every formation.");

            public string AutoDeployText { get; set; } = "Auto Deploy";

            public string BeginMissionText { get; set; } = "Ready";

            public List<FakeFormation> FormationsFirstHalf { get; } = new List<FakeFormation>();

            public List<FakeFormation> FormationsSecondHalf { get; } = new List<FakeFormation>();

            public List<OrderOfBattleHeroItemVM> UnassignedHeroes { get; } = new List<OrderOfBattleHeroItemVM>();

            [OnlyInTheFake]
            public int Begins { get; private set; }

            [OnlyInTheFake]
            public int AutoDeploys { get; private set; }

            [OnlyInTheFake]
            public int PoolReturns { get; private set; }

            [OnlyInTheFake]
            public int Clears { get; private set; }

            public void ExecuteBeginMission() => Begins++;

            public void ExecuteAutoDeploy() => AutoDeploys++;

            public void ExecuteAcceptHeroes() => PoolReturns++;

            public void ExecuteClearHeroSelection() => Clears++;
        }

        private static ScreenDescriptor Descriptor()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find("SandBox.ViewModelCollection.SPOrderOfBattleVM")!;
        }

        private static FakeDeployment TwoFormationsTwoHeroes()
        {
            var deployment = new FakeDeployment();
            var first = new FakeFormation("1");
            first.Classes.Add(new OrderOfBattleFormationClassVM("Infantry", 60));
            // The second slot of a single-type formation: the 1.4.8 enum spells the
            // unset value "Unset"; the VM's own IsUnset flag is what hides it.
            first.Classes.Add(new OrderOfBattleFormationClassVM("Unset", 0) { IsUnset = true, IsLocked = true });
            var second = new FakeFormation("2") { HasFormation = false };
            deployment.FormationsFirstHalf.Add(first);
            deployment.FormationsFirstHalf.Add(second);
            deployment.UnassignedHeroes.Add(new OrderOfBattleHeroItemVM("Polmarc", isMainHero: true));
            deployment.UnassignedHeroes.Add(new OrderOfBattleHeroItemVM("Gudra the Shieldmaiden"));
            return deployment;
        }

        // Layout: [0] status, [1] selected heroes, [2] formation 1, [3] its infantry
        // share, [4] formation 2 (not in use), [5] heroes header, [6] Polmarc,
        // [7] Gudra, [8] auto deploy, [9] begin. Every control ends with a short
        // live hint; the unset second slot never appears.
        [Fact]
        public void DeploymentReadsFormationsSharesHeroesAndActions_WithQuickHints()
        {
            var source = KnownScreens.CreateOrderOfBattleSource(TwoFormationsTwoHeroes(), Log)!;

            Assert.Equal(10, source.Count());
            Assert.Equal("You command this battle.", source.TextAt(0));
            Assert.Equal("Selected heroes: none", source.TextAt(1));
            Assert.Equal(
                "Formation 1: Infantry, 24 troops, captain none. Left and Right pick its troop types. "
                + "Select a hero below, then Space here makes them its captain",
                source.TextAt(2));
            Assert.Equal(
                "Infantry: 60 percent, 12 of 30 troops. Left and Right move this share of your infantry by five. Space locks it",
                source.TextAt(3));
            Assert.Equal("Formation 2: not in use", source.TextAt(4));
            Assert.True(source.IsDisabledAt(4));
            Assert.Equal("Heroes to assign: 2", source.TextAt(5));
            Assert.Equal("Polmarc, you. Space selects", source.TextAt(6));
            Assert.Equal("Gudra the Shieldmaiden. Space selects", source.TextAt(7));
            Assert.Equal("Auto Deploy. Resets every formation to the game's automatic arrangement", source.TextAt(8));
            Assert.Equal("Ready. Begins the battle", source.TextAt(9));

            // Round 95: a formation heads its share rows (a stop for the heading key,
            // read as before), and the hero pool has a heading of its own.
            Assert.Equal(RowMarks.SectionStart, source.MarksAt!(2));
            Assert.Equal(RowMarks.Scale, source.MarksAt!(3)); // a share, and no heading
            Assert.Equal(RowMarks.SectionStart, source.MarksAt!(4));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(5));
            Assert.Equal(RowMarks.None, source.MarksAt!(6));
        }

        /// <summary>
        /// Round 152, from the owner's log: Space on Auto-Deploy took a captain off and put the
        /// hero back among those to assign. A row came in above, the cursor kept its number, and
        /// it stood on the hero. Every row is someone's now, and the cursor stays on its own.
        /// </summary>
        [Fact]
        public void After_Auto_Deploy_brings_a_hero_back_the_cursor_stays_on_Auto_Deploy()
        {
            FakeDeployment deployment = TwoFormationsTwoHeroes();
            var source = KnownScreens.CreateOrderOfBattleSource(deployment, Log)!;
            var list = new ListNavigator(source);
            Assert.True(list.TryFocusIndex(8));

            deployment.UnassignedHeroes.Insert(0, new OrderOfBattleHeroItemVM("Furenhard"));

            Assert.Equal("Auto Deploy. Resets every formation to the game's automatic arrangement, 10 of 11", list.ReadCurrent());
            AssertEveryRowHasAnIdentityOfItsOwn(source);
        }

        /// <summary>Round 150, from the owner's log: "Formation 3: Cavalry, 1 troops".</summary>
        [Fact]
        public void AFormationOfOneSaysOneTroop()
        {
            FakeDeployment deployment = TwoFormationsTwoHeroes();
            deployment.FormationsFirstHalf[0].TroopCount = 1;

            var source = KnownScreens.CreateOrderOfBattleSource(deployment, Log)!;

            Assert.StartsWith("Formation 1: Infantry, 1 troop, captain none.", source.TextAt(2));
        }

        [Fact]
        public void FormationAndHeroHintsFollowTheLiveSelection()
        {
            var deployment = TwoFormationsTwoHeroes();
            var formation = deployment.FormationsFirstHalf[0];
            var gudra = deployment.UnassignedHeroes[1];
            var source = KnownScreens.CreateOrderOfBattleSource(deployment, Log)!;

            deployment.SelectedHeroCount = 1;
            deployment.LastSelectedHeroItem = gudra;
            gudra.IsSelected = true;
            Assert.Equal("Selected heroes: 1, Gudra the Shieldmaiden. Space clears the selection", source.TextAt(1));
            Assert.Equal(
                "Formation 1: Infantry, 24 troops, captain none. Space makes Gudra the Shieldmaiden its captain; "
                + "Ctrl plus Space adds them as a hero troop",
                source.TextAt(2));
            Assert.Equal("Gudra the Shieldmaiden, selected. Space deselects", source.TextAt(7));

            deployment.SelectedHeroCount = 2;
            Assert.Equal(
                "Formation 1: Infantry, 24 troops, captain none. Ctrl plus Space adds the 2 selected heroes as hero troops",
                source.TextAt(2));

            deployment.SelectedHeroCount = 0;
            formation.HasCaptain = true;
            formation.Captain = gudra;
            Assert.Equal(
                "Formation 1: Infantry, 24 troops, captain Gudra the Shieldmaiden. Left and Right pick its troop types. "
                + "Ctrl plus Space removes its captain",
                source.TextAt(2));
        }

        [Fact]
        public void ANonGeneralHearsHowToPickTheirOwnFormation()
        {
            var deployment = TwoFormationsTwoHeroes();
            deployment.IsPlayerGeneral = false;
            var source = KnownScreens.CreateOrderOfBattleSource(deployment, Log)!;

            Assert.Equal(
                "Formation 1: Infantry, 24 troops, captain none. Select yourself below, then Space here places you in this formation",
                source.TextAt(2));
            Assert.Equal("Infantry: 60 percent, 12 of 30 troops. Only the general can change shares", source.TextAt(3));
            Assert.Equal("Only the general can change shares.", source.AdjustAt!(3, +1));

            deployment.SelectedHeroCount = 1;
            deployment.LastSelectedHeroItem = deployment.UnassignedHeroes[0];
            Assert.Equal(
                "Formation 1: Infantry, 24 troops, captain none. Space places you in this formation",
                source.TextAt(2));
        }

        [Fact]
        public void SpaceOnAHeroSelectsIt_AndSpaceOnAFormationMakesTheSingleSelectionCaptain()
        {
            var deployment = TwoFormationsTwoHeroes();
            var source = KnownScreens.CreateOrderOfBattleSource(deployment, Log)!;

            new ListNavigator(source).Activate(7); // Gudra
            Assert.Equal(1, deployment.UnassignedHeroes[1].Selections);

            new ListNavigator(source).Activate(2); // nothing selected yet in the fake host: skipped
            Assert.Equal(0, deployment.FormationsFirstHalf[0].CaptainAccepts);

            deployment.SelectedHeroCount = 1;
            new ListNavigator(source).Activate(2);
            Assert.Equal(1, deployment.FormationsFirstHalf[0].CaptainAccepts);
        }

        [Fact]
        public void TheAlternateActionAddsSelectedHeroesAsHeroTroops_OrRemovesTheCaptain()
        {
            var deployment = TwoFormationsTwoHeroes();
            var formation = deployment.FormationsFirstHalf[0];
            var source = KnownScreens.CreateOrderOfBattleSource(deployment, Log)!;

            Assert.Equal(
                "Select heroes below first: Ctrl plus Space adds them as hero troops, Space makes one the captain.",
                source.AlternateAt!(2));

            deployment.SelectedHeroCount = 2;
            Assert.Equal("Added 2 hero troops.", source.AlternateAt!(2));
            Assert.Equal(1, formation.HeroTroopAccepts);

            deployment.SelectedHeroCount = 0;
            formation.HasCaptain = true;
            formation.Captain = new OrderOfBattleHeroItemVM("Gudra the Shieldmaiden");
            Assert.Equal("Gudra the Shieldmaiden no longer leads formation 1.", source.AlternateAt!(2));
            Assert.Equal(1, formation.Captain.Selections);
            Assert.Equal(1, deployment.PoolReturns);
        }

        [Fact]
        public void LeftRightCycleTheClassSelector_AndMoveAShareInStepsOfFive()
        {
            var deployment = TwoFormationsTwoHeroes();
            var formation = deployment.FormationsFirstHalf[0];
            var source = KnownScreens.CreateOrderOfBattleSource(deployment, Log)!;

            Assert.Equal("Formation 1: Ranged", source.AdjustAt!(2, +1));
            Assert.Equal(1, formation.FormationClassSelector.NextCalls);

            // Adjust results stay short: the state, without the hint.
            Assert.Equal("Infantry: 65 percent, 12 of 30 troops", source.AdjustAt!(3, +1));
            Assert.Equal(65, formation.Classes[0].Weight);
        }

        /// <summary>Round 149: a share goes on while the key is held. A formation's class goes round its choices, a press each.</summary>
        [Fact]
        public void TheSharesGoOnWhileHeld_AndNoOtherRow()
        {
            ListSource source = KnownScreens.CreateOrderOfBattleSource(TwoFormationsTwoHeroes(), Log)!;

            Assert.Equal(Spoken(source).Where(row => row.Contains(" percent, ")), RowsThatGoOn(source));
            Assert.NotEmpty(RowsThatGoOn(source));
        }

        [Fact]
        public void ALockedShareSaysSo_AndRefusesToMove()
        {
            var deployment = TwoFormationsTwoHeroes();
            var share = deployment.FormationsFirstHalf[0].Classes[0];
            share.IsLocked = true;
            var source = KnownScreens.CreateOrderOfBattleSource(deployment, Log)!;

            Assert.Equal(
                "Infantry: 60 percent, 12 of 30 troops, locked. It keeps its value while other shares move. Space unlocks it",
                source.TextAt(3));
            Assert.Equal("This share is locked. Space unlocks it.", source.AdjustAt!(3, +1));
            Assert.Equal(60, share.Weight);
        }

        [Fact]
        public void ASingleHolderShareExplainsItself_AndOutranksTheLock()
        {
            var deployment = TwoFormationsTwoHeroes();
            var share = deployment.FormationsFirstHalf[0].Classes[0];
            share.IsAdjustable = false;
            share.IsLocked = true; // the field case: a share that was locked
            var source = KnownScreens.CreateOrderOfBattleSource(deployment, Log)!;

            Assert.Equal(
                "Infantry: 60 percent, 12 of 30 troops, locked. Only this formation is set to infantry. "
                + "Give another formation infantry with Left and Right on its row to split them",
                source.TextAt(3));
            Assert.Equal(
                "Only this formation is set to infantry, so there is no share to move. "
                + "Give another formation infantry with Left and Right on its row, and the shares become adjustable.",
                source.AdjustAt!(3, +1));
            Assert.Equal(60, share.Weight);
        }

        /// <summary>
        /// Round 158, from a siege's log: a formation set to Ranged held 119 troops, none of them
        /// ranged, and the row said "0 of 0 troops. All your ranged are here."
        /// </summary>
        [Fact]
        public void AShareOfAKindThatNobodyIs_SaysThatThereAreNone()
        {
            var deployment = TwoFormationsTwoHeroes();
            var share = deployment.FormationsFirstHalf[0].Classes[0];
            share.IsAdjustable = false;
            share.Weight = 0;
            share.TroopCountText = "0 / 0";
            var source = KnownScreens.CreateOrderOfBattleSource(deployment, Log)!;

            Assert.Equal(
                "Infantry: 0 percent, 0 of 0 troops. You have no infantry troops in this battle",
                source.TextAt(3));
            Assert.Equal(
                "You have no infantry troops in this battle, so there is no share to move.",
                source.AdjustAt!(3, +1));
            Assert.Equal(0, share.Weight);
        }

        [Fact]
        public void SpaceOnAShareTogglesTheLock_AndSaysWhatItMeans()
        {
            var deployment = TwoFormationsTwoHeroes();
            var share = deployment.FormationsFirstHalf[0].Classes[0];
            var source = KnownScreens.CreateOrderOfBattleSource(deployment, Log)!;

            Assert.Equal("Locked. It keeps its value while other shares move.", source.ActivateForResultAt!(3));
            Assert.True(share.IsLocked);

            Assert.Equal("Unlocked.", source.ActivateForResultAt!(3));
            Assert.False(share.IsLocked);
        }

        /// <summary>The translation's fifth family (round 139): in German, Space on a share says in German what it did.</summary>
        [Fact]
        public void In_German_Space_on_a_share_says_what_it_did_in_German()
        {
            var deployment = TwoFormationsTwoHeroes();
            var share = deployment.FormationsFirstHalf[0].Classes[0];
            var source = KnownScreens.CreateOrderOfBattleSource(deployment, Log)!;

            using (SpokenLanguage.German())
            {
                Assert.Equal("Gesperrt. Diese Quote behält ihren Wert, während sich die anderen ändern.", source.ActivateForResultAt!(3));
                Assert.True(share.IsLocked);

                Assert.Equal("Freigegeben.", source.ActivateForResultAt!(3));
                Assert.False(share.IsLocked);
            }
        }

        /// <summary>
        /// Period says what the pointer shows over a row: a formation's troops, a captain's skills,
        /// and over a share of a troop type its lock's hint, which is all that has one there.
        /// </summary>
        [Fact]
        public void PeriodReadsWhatThePointerShowsOverARow()
        {
            FakeDeployment deployment = TwoFormationsTwoHeroes();
            deployment.FormationsFirstHalf[0].Tooltip = new FakeBasicTooltip(() => new List<object>
            {
                new FakeTooltipRow("Imperial Recruit", "14"),
                new FakeTooltipRow("Imperial Infantryman", "10"),
            });
            deployment.UnassignedHeroes[0].Tooltip = new FakeBasicTooltip(() => new List<object>
            {
                new FakeTooltipRow("One Handed", "120"),
                new FakeTooltipRow("Leadership", "85"),
            });
            var play = new ScreenInPlay(Descriptor(), deployment, Log);

            play.SaidAt(Key.Down);
            play.SaidAt(Key.Down);
            Assert.StartsWith("Formation 1", Assert.Single(play.SaidAt(Key.Down)));
            Assert.Equal(new[] { "Imperial Recruit: 14. Imperial Infantryman: 10" }, play.SaidAt(Key.Period));

            Assert.StartsWith("Infantry: 60 percent", Assert.Single(play.SaidAt(Key.Down)));
            Assert.Equal(new[] { "Lock troop percentage from relative changes." }, play.SaidAt(Key.Period));

            play.SaidAt(Key.Down);
            play.SaidAt(Key.Down);
            Assert.StartsWith("Polmarc", Assert.Single(play.SaidAt(Key.Down)));
            Assert.Equal(new[] { "One Handed: 120. Leadership: 85" }, play.SaidAt(Key.Period));
        }

        /// <summary>
        /// With Ctrl, Period opens the page of a hero, which the game keeps on the character behind
        /// them. A formation has none.
        /// </summary>
        [Fact]
        public void CtrlPeriodOpensTheHeroesPage()
        {
            FakeDeployment deployment = TwoFormationsTwoHeroes();
            var play = new ScreenInPlay(Descriptor(), deployment, Log);

            play.SaidAt(Key.Down);
            play.SaidAt(Key.Down);
            Assert.StartsWith("Formation 1", Assert.Single(play.SaidAt(Key.Down)));
            Assert.Equal(new[] { "No encyclopedia entry here." }, play.SaidAt(Key.Period, Key.LeftControl));

            foreach (string row in new[] { "Infantry: 60 percent", "Formation 2", "Heroes to assign", "Polmarc" })
            {
                Assert.StartsWith(row, Assert.Single(play.SaidAt(Key.Down)));
            }

            Assert.Equal(new[] { "Page of Polmarc" }, play.SaidAt(Key.Period, Key.LeftControl));
        }

        [Fact]
        public void TheBeginRowObeysCanStartMission_WithTheGamesReason()
        {
            var deployment = TwoFormationsTwoHeroes();
            var source = KnownScreens.CreateOrderOfBattleSource(deployment, Log)!;

            new ListNavigator(source).Activate(9);
            Assert.Equal(1, deployment.Begins);

            deployment.CanStartMission = false;
            Assert.True(source.IsDisabledAt(9));
            Assert.Equal("Assign a troop type to every formation.", source.DisabledReasonAt!(9));
        }

        [Fact]
        public void ANonGeneralHearsWhyOtherHeroesAreDisabled()
        {
            var deployment = TwoFormationsTwoHeroes();
            deployment.IsPlayerGeneral = false;
            deployment.UnassignedHeroes[1].IsDisabled = true;
            var source = KnownScreens.CreateOrderOfBattleSource(deployment, Log)!;

            Assert.StartsWith("You are not the general", source.TextAt(0));
            Assert.True(source.IsDisabledAt(7));
            Assert.Equal("Only the general can assign other heroes.", source.DisabledReasonAt!(7));
        }
    }
}
