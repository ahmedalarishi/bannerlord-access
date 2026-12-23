using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The "Manage Troops" popup (round 86) over a fake ViewModel with the game's member
    /// names: rows read chosen-of-available, Right and Space add one, Left removes one,
    /// every change re-reads the crew against its limit, locked rows refuse, and the
    /// clear-selection row empties the crew but for its locked rows.
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class TroopSelectionSourceTests : ScreenBuilderTests
    {
        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TroopSelection.TroopSelectionItemVM")]
        private sealed class FakeTroop
        {
            [OnlyInTheFake]
            private readonly FakeSelection _host;

            public FakeTroop(FakeSelection host, string name, int max, bool hero = false)
            {
                _host = host;
                Name = name;
                MaxAmount = max;
                IsTroopHero = hero;
                HeroHealthPercent = hero ? 80 : 0;
            }

            public string Name { get; }

            public int CurrentAmount { get; set; }

            public int MaxAmount { get; }

            public bool IsLocked { get; set; }

            public bool IsTroopHero { get; }

            public int HeroHealthPercent { get; }

            public void ExecuteAdd() => _host.Add(this);

            public void ExecuteRemove() => _host.Remove(this);
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TroopSelection.GameMenuTroopSelectionVM")]
        private sealed class FakeSelection
        {
            // The real VM keeps its limits in these private fields (decompile-verified).
#pragma warning disable IDE0044, CS0414
            private int _currentTotalSelectedTroopCount;
            private int _maxSelectableTroopCount = 15;
#pragma warning restore IDE0044, CS0414

            public List<FakeTroop> Troops { get; } = new List<FakeTroop>();

            public string ClearSelectionText { get; } = "Clear Selection";

            public bool IsDoneEnabled { get; set; } = true;

            public string DoneText => "Done";

            public FakeHint DoneHint { get; } = new FakeHint();

            [OnlyInTheFake]
            public int Total => _currentTotalSelectedTroopCount;

            /// <summary>
            /// How many go at one press: five while Shift is held, and with Ctrl as many as there are
            /// and the crew has room for (GameMenuTroopSelectionVM.OnAddTroop and OnRemoveTroop, read
            /// from the game's code, v1.5.7).
            /// </summary>
            [OnlyInTheFake]
            public int AtOnce { get; set; } = 1;

            [OnlyInTheFake]
            public void Add(FakeTroop troop) => Change(
                troop,
                Math.Min(AtOnce, Math.Min(troop.MaxAmount - troop.CurrentAmount, _maxSelectableTroopCount - _currentTotalSelectedTroopCount)));

            [OnlyInTheFake]
            public void Remove(FakeTroop troop) => Change(troop, -Math.Min(AtOnce, troop.CurrentAmount));

            private void Change(FakeTroop troop, int by)
            {
                troop.CurrentAmount += by;
                _currentTotalSelectedTroopCount += by;
            }

            // As the game's: a stack whose status may not change stays, and those are the locked
            // ones, such as yourself at a hideout (GameMenuTroopSelectionVM.ExecuteClearSelection
            // and InitList, read from the game's code, v1.5.7).
            public void ExecuteClearSelection()
            {
                foreach (FakeTroop troop in Troops.Where(troop => !troop.IsLocked))
                {
                    while (troop.CurrentAmount > 0)
                    {
                        Remove(troop);
                    }
                }
            }

            [OnlyInTheFake]
            public void Preselect(FakeTroop troop, int amount)
            {
                for (int i = 0; i < amount; i++)
                {
                    Add(troop);
                }
            }
        }

        private static FakeSelection HideoutAssault()
        {
            var selection = new FakeSelection();
            var you = new FakeTroop(selection, "Polmarc", 1, hero: true) { IsLocked = true };
            var archers = new FakeTroop(selection, "Imperial Archer", 6);
            var recruits = new FakeTroop(selection, "Imperial Recruit", 20);
            selection.Troops.Add(you);
            selection.Troops.Add(archers);
            selection.Troops.Add(recruits);
            selection.Preselect(you, 1);
            selection.Preselect(archers, 6);
            selection.Preselect(recruits, 8);
            return selection;
        }

        private static ScreenDescriptor Descriptor()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(
                "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TroopSelection.GameMenuTroopSelectionVM")!;
        }

        /// <summary>
        /// Round 164: the popup reads the same Ctrl as the party screen and a trade
        /// (GauntletMenuTroopSelectionView.OnFrameTick, read from the game's code, v1.5.7), and with
        /// the mouse a whole stack goes. Ctrl plus Space was the key of a second action there, which
        /// no row has, and so it did nothing and said nothing.
        /// </summary>
        [Fact]
        public void CtrlSpaceAddsTheWholeStack_AsManyAsTheCrewHasRoomFor()
        {
            FakeSelection selection = HideoutAssault();
            var play = new ScreenInPlay(Descriptor(), selection, Log);
            Assert.StartsWith("Clear Selection", play.SaidAt(Key.Down).Single());
            Assert.Equal(new[] { "Selection cleared. Chosen crew 1 of 15." }, play.SaidAt(Key.Space));

            selection.AtOnce = int.MaxValue;
            Assert.StartsWith("Imperial Recruit, 0 of 20", play.SaidAt(Key.End).Single());
            Assert.Equal(new[] { "Imperial Recruit, 14 of 20. Chosen crew 15 of 15." }, play.SaidAt(Key.Space, Key.LeftControl));
            Assert.Equal(new[] { "The crew is full. Chosen crew 15 of 15." }, play.SaidAt(Key.Space, Key.LeftControl));
        }

        /// <summary>
        /// Round 147, the owner's choice: with too few troops chosen the game's Enter does
        /// nothing, and the reason that stood in the opening words is said at Enter itself.
        /// </summary>
        [Fact]
        public void WithTooFewChosen_EnterSaysTheGamesReason()
        {
            ScreenDescriptor screen = Descriptor();
            FakeSelection selection = HideoutAssault();
            var play = new ScreenInPlay(screen, selection, Log);
            Assert.Empty(play.SaidAtEnter());
            string keys = screen.DynamicAttachHint!(selection, Log)!;
            Assert.EndsWith("Enter confirms, Escape cancels.", keys);

            selection.IsDoneEnabled = false;
            selection.DoneHint.HintText = "You must select at least 2 troops";

            Assert.Equal(new[] { "You must select at least 2 troops" }, play.SaidAtEnter());
            Assert.Equal(keys + " You must select at least 2 troops", screen.DynamicAttachHint!(selection, Log));
        }

        [Fact]
        public void RowsReadChosenOfAvailable_WithTheClearRowFirst()
        {
            var source = KnownScreens.CreateTroopSelectionSource(HideoutAssault(), Log)!;

            Assert.Equal(4, source.Count());
            Assert.Equal("Clear Selection", source.TextAt(0));
            Assert.Equal("Polmarc, 1 of 1, health 80 percent", source.TextAt(1));
            Assert.True(source.IsDisabledAt(1));
            Assert.Equal("locked, cannot be changed", source.DisabledReasonAt!(1));
            Assert.Equal("Imperial Archer, 6 of 6", source.TextAt(2));
            Assert.Equal("Imperial Recruit, 8 of 20", source.TextAt(3));
        }

        /// <summary>
        /// The translation's fifth family (round 139): in German the locked row says why in German,
        /// after the row's own German word for a row that cannot be used. The row's count and
        /// health stay the mod's English until a family takes them on.
        /// </summary>
        [Fact]
        public void In_German_a_locked_row_says_why_in_German()
        {
            var source = KnownScreens.CreateTroopSelectionSource(HideoutAssault(), Log)!;

            using (SpokenLanguage.German())
            {
                Assert.Equal("gesperrt, kann nicht geändert werden", source.DisabledReasonAt!(1));
                Assert.Equal(
                    "Polmarc, 1 of 1, health 80 percent, deaktiviert: gesperrt, kann nicht geändert werden, 2 von 4",
                    new ListNavigator(source).Read(1));
            }
        }

        [Fact]
        public void RightAndSpaceAddOne_LeftRemovesOne_EachReadingTheCrew()
        {
            var selection = HideoutAssault();
            var source = KnownScreens.CreateTroopSelectionSource(selection, Log)!;

            Assert.Equal("Imperial Recruit, 7 of 20. Chosen crew 14 of 15.", source.AdjustAt!(3, -1));
            Assert.Equal("Imperial Recruit, 8 of 20. Chosen crew 15 of 15.", source.AdjustAt!(3, +1));
            Assert.Equal("The crew is full. Chosen crew 15 of 15.", source.ActivateForResultAt!(3));
            Assert.Equal(15, selection.Total);
        }

        /// <summary>The stacks of troops, and not the row that clears the choice.</summary>
        [Fact]
        public void EveryStackGoesOnWhileHeld()
        {
            ListSource source = KnownScreens.CreateTroopSelectionSource(HideoutAssault(), Log)!;

            Assert.Equal(Spoken(source).Skip(1), RowsThatGoOn(source));
        }

        [Fact]
        public void AFullStackAndAnEmptyStackSaySo()
        {
            var selection = HideoutAssault();
            var source = KnownScreens.CreateTroopSelectionSource(selection, Log)!;

            source.AdjustAt!(3, -1); // make room in the crew
            Assert.Equal("All 6 chosen already. Chosen crew 14 of 15.", source.AdjustAt!(2, +1));

            for (int i = 0; i < 7; i++)
            {
                source.AdjustAt!(3, -1);
            }

            Assert.Equal("None chosen. Chosen crew 7 of 15.", source.AdjustAt!(3, -1));
        }

        /// <summary>
        /// The clear row empties every stack that may change; a locked one, such as yourself at a
        /// hideout, stays in the crew, as in the game (round 131).
        /// </summary>
        [Fact]
        public void LockedRowsRefuse_AndTheClearRowEmptiesTheOthers()
        {
            var selection = HideoutAssault();
            var source = KnownScreens.CreateTroopSelectionSource(selection, Log)!;

            Assert.Equal("Polmarc cannot be changed.", source.AdjustAt!(1, -1));
            Assert.Equal(15, selection.Total);

            Assert.Equal("Selection cleared. Chosen crew 1 of 15.", source.ActivateForResultAt!(0));
            Assert.Equal("Polmarc, 1 of 1, health 80 percent", source.TextAt(1));
            Assert.Equal("Imperial Archer, 0 of 6", source.TextAt(2));
        }
    }
}
