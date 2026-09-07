using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The "Manage Troops" popup (round 86) over a fake ViewModel with the game's member
    /// names: rows read chosen-of-available, Right and Space add one, Left removes one,
    /// every change re-reads the crew against its limit, locked rows refuse, and the
    /// clear-selection row empties the crew.
    /// </summary>
    public class TroopSelectionSourceTests
    {
        private sealed class FakeTroop
        {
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

            public int Total => _currentTotalSelectedTroopCount;

            public void Add(FakeTroop troop)
            {
                if (troop.CurrentAmount < troop.MaxAmount && _currentTotalSelectedTroopCount < _maxSelectableTroopCount)
                {
                    troop.CurrentAmount++;
                    _currentTotalSelectedTroopCount++;
                }
            }

            public void Remove(FakeTroop troop)
            {
                if (troop.CurrentAmount > 0)
                {
                    troop.CurrentAmount--;
                    _currentTotalSelectedTroopCount--;
                }
            }

            public void ExecuteClearSelection()
            {
                foreach (FakeTroop troop in Troops)
                {
                    while (troop.CurrentAmount > 0)
                    {
                        Remove(troop);
                    }
                }
            }

            public void Preselect(FakeTroop troop, int amount)
            {
                for (int i = 0; i < amount; i++)
                {
                    Add(troop);
                }
            }
        }

        private readonly LogService _log = new LogService(new FakeLogSink());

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

        [Fact]
        public void RowsReadChosenOfAvailable_WithTheClearRowFirst()
        {
            var source = KnownScreens.CreateTroopSelectionSource(HideoutAssault(), _log)!;

            Assert.Equal(4, source.Count());
            Assert.Equal("Clear Selection", source.TextAt(0));
            Assert.Equal("Polmarc, 1 of 1, health 80 percent", source.TextAt(1));
            Assert.True(source.IsDisabledAt(1));
            Assert.Equal("locked, cannot be changed", source.DisabledReasonAt!(1));
            Assert.Equal("Imperial Archer, 6 of 6", source.TextAt(2));
            Assert.Equal("Imperial Recruit, 8 of 20", source.TextAt(3));
        }

        [Fact]
        public void RightAndSpaceAddOne_LeftRemovesOne_EachReadingTheCrew()
        {
            var selection = HideoutAssault();
            var source = KnownScreens.CreateTroopSelectionSource(selection, _log)!;

            Assert.Equal("Imperial Recruit, 7 of 20. Chosen crew 14 of 15.", source.AdjustAt!(3, -1));
            Assert.Equal("Imperial Recruit, 8 of 20. Chosen crew 15 of 15.", source.AdjustAt!(3, +1));
            Assert.Equal("The crew is full. Chosen crew 15 of 15.", source.ActivateForResultAt!(3));
            Assert.Equal(15, selection.Total);
        }

        [Fact]
        public void AFullStackAndAnEmptyStackSaySo()
        {
            var selection = HideoutAssault();
            var source = KnownScreens.CreateTroopSelectionSource(selection, _log)!;

            source.AdjustAt!(3, -1); // make room in the crew
            Assert.Equal("All 6 chosen already. Chosen crew 14 of 15.", source.AdjustAt!(2, +1));

            for (int i = 0; i < 7; i++)
            {
                source.AdjustAt!(3, -1);
            }

            Assert.Equal("None chosen. Chosen crew 7 of 15.", source.AdjustAt!(3, -1));
        }

        [Fact]
        public void LockedRowsRefuseAndTheClearRowEmptiesTheCrew()
        {
            var selection = HideoutAssault();
            var source = KnownScreens.CreateTroopSelectionSource(selection, _log)!;

            Assert.Equal("Polmarc cannot be changed.", source.AdjustAt!(1, -1));
            Assert.Equal(15, selection.Total);

            Assert.Equal("Selection cleared. Chosen crew 0 of 15.", source.ActivateForResultAt!(0));
            Assert.Equal("Imperial Archer, 0 of 6", source.TextAt(2));
        }
    }
}
