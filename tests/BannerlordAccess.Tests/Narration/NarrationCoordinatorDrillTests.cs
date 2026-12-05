using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 90, the clan screen's drill (user design): browsing a row selects it in the
    /// game, Right opens the row's panel, and Left comes back to the SAME row rather than
    /// the top of the list. Both are generic list-source hooks: FocusAt runs wherever the
    /// cursor lands on a row, FocusIndexAfterRebuild places the cursor after a drill.
    /// Round 118: Space can change what the list shows too (ActivateRebuildsList), the
    /// settlement panel's party popup, and the cursor follows the same way.
    /// </summary>
    public class NarrationCoordinatorDrillTests
    {
        private sealed class DrillHost
        {
        }

        /// <summary>Three rows; Right opens a two-row panel for the focused one, Left closes it.</summary>
        private sealed class TwoLevel
        {
            private readonly string[] _top = { "Alpha", "Bravo", "Charlie" };
            private int _drilled = -1;
            private int _returnTo = -1;

            public List<int> Selected { get; } = new List<int>();

            public ListSource Source() => new ListSource(
                count: () => _drilled < 0 ? _top.Length : 2,
                textAt: index => _drilled < 0 ? _top[index] : $"{_top[_drilled]} detail {index + 1}",
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: _ => { },
                adjustAt: (index, direction) =>
                {
                    if (_drilled < 0)
                    {
                        if (direction > 0 && index >= 0)
                        {
                            _drilled = index;
                            return $"{_top[index]}. Left goes back.";
                        }

                        return null;
                    }

                    if (direction < 0)
                    {
                        _returnTo = _drilled;
                        _drilled = -1;
                        return string.Empty;
                    }

                    return null;
                },
                focusAt: index =>
                {
                    if (_drilled < 0)
                    {
                        Selected.Add(index);
                    }
                },
                focusIndexAfterRebuild: previous =>
                {
                    int target = _returnTo;
                    _returnTo = -1;
                    return target;
                });
        }

        /// <summary>One row whose value Left and Right change in place.</summary>
        private sealed class ValueRow
        {
            public int Value { get; private set; } = 500;

            public ListSource Source() => new ListSource(
                count: () => 2,
                textAt: index => index == 0 ? "Name" : $"Wage limit: {Value}",
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: _ => { },
                adjustAt: (index, direction) =>
                {
                    if (index != 1)
                    {
                        return null;
                    }

                    Value += 50 * direction;
                    return $"Wage limit: {Value}";
                },
                focusIndexAfterRebuild: previous => previous);
        }

        /// <summary>
        /// Two parties. Space on one opens its popup in their place: its name, a line, an
        /// action and Close, read down to the action the cursor stands on. The action and
        /// Close both give the place back, on the party's row. Space on the line does
        /// nothing and moves nothing.
        /// </summary>
        private sealed class PartyPopup
        {
            private readonly string[] _parties = { "Alpha", "Bravo" };
            private int _open = -1;
            private int _landOn = -1;

            public int Talks { get; private set; }

            private string[] Rows => _open < 0 ? _parties : new[] { _parties[_open], "Food: 12", "Talk", "Close" };

            private void CloseTo(int party)
            {
                _open = -1;
                _landOn = party;
            }

            public ListSource Source() => new ListSource(
                count: () => Rows.Length,
                textAt: index => Rows[index],
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: index =>
                {
                    if (_open >= 0 && index == 2)
                    {
                        Talks++;
                        CloseTo(_open);
                    }
                },
                activateForResultAt: index =>
                {
                    if (_open < 0)
                    {
                        _open = index;
                        _landOn = 2;
                        return $"{_parties[index]}. Food: 12.";
                    }

                    if (index == 3)
                    {
                        CloseTo(_open);
                        return string.Empty;
                    }

                    return null;
                },
                focusIndexAfterRebuild: previous =>
                {
                    int target = _landOn < 0 ? previous : _landOn;
                    _landOn = -1;
                    return target;
                });
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator Open(TwoLevel model)
        {
            _registry.Register(typeof(DrillHost).FullName!, new ScreenDescriptor("Clan")
            {
                CustomListSource = (_, _) => model.Source(),
                AdjustRebuildsList = true,
            });
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("ClanScreen", new DrillHost());
            return coordinator;
        }

        [Fact]
        public void BrowsingSelectsEachRowTheCursorLandsOn()
        {
            var model = new TwoLevel();
            NarrationCoordinator coordinator = Open(model);

            coordinator.MoveNext();
            coordinator.MoveNext();
            coordinator.FocusLast();

            Assert.Equal(new[] { 0, 1, 2 }, model.Selected);
        }

        [Fact]
        public void LeftOutOfAPanel_ReturnsToTheRowItOpenedFrom()
        {
            var model = new TwoLevel();
            NarrationCoordinator coordinator = Open(model);
            coordinator.MoveNext();
            coordinator.MoveNext(); // Bravo

            coordinator.AdjustCurrent(+1);
            Assert.Equal("Bravo. Left goes back.", _screenReader.Announced.Last().Text);
            coordinator.MoveNext();
            Assert.Equal("Bravo detail 1, 1 of 2", _screenReader.Announced.Last().Text);

            coordinator.AdjustCurrent(-1);
            Assert.Equal("Bravo, 2 of 3", _screenReader.Announced.Last().Text);

            coordinator.MoveNext();
            Assert.Equal("Charlie, 3 of 3", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void AValueChangedInPlace_KeepsTheCursorOnItsRow_AndSpeaksOnlyTheNewValue()
        {
            var model = new ValueRow();
            _registry.Register(typeof(DrillHost).FullName!, new ScreenDescriptor("Clan")
            {
                CustomListSource = (_, _) => model.Source(),
                AdjustRebuildsList = true,
            });
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("ClanScreen", new DrillHost());
            coordinator.MoveNext();
            coordinator.MoveNext();

            coordinator.AdjustCurrent(+1);
            Assert.Equal("Wage limit: 550", _screenReader.Announced.Last().Text);

            coordinator.AdjustCurrent(+1);
            Assert.Equal("Wage limit: 600", _screenReader.Announced.Last().Text);
            Assert.Equal(600, model.Value);
        }

        [Fact]
        public void ADrillThatNamesNoRow_StartsAtTheHeaderAsBefore()
        {
            var model = new TwoLevel();
            NarrationCoordinator coordinator = Open(model);
            coordinator.MoveNext();

            coordinator.AdjustCurrent(+1);
            coordinator.MoveNext();

            Assert.Equal("Alpha detail 1, 1 of 2", _screenReader.Announced.Last().Text);
        }

        /// <summary>The party popup's panel on Bravo's row, with Space rebuilding the list or not.</summary>
        private NarrationCoordinator OpenOnBravo(PartyPopup model, bool activateRebuilds = true)
        {
            _registry.Register(typeof(DrillHost).FullName!, new ScreenDescriptor("Settlement panel")
            {
                CustomListSource = (_, _) => model.Source(),
                ActivateRebuildsList = activateRebuilds,
            });
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("SettlementOverlay", new DrillHost());
            coordinator.MoveNext();
            coordinator.MoveNext();
            return coordinator;
        }

        [Fact]
        public void SpaceThatOpensAPopup_ReadsItDownToTheAction_AndStandsThere()
        {
            NarrationCoordinator coordinator = OpenOnBravo(new PartyPopup());

            coordinator.ActivateCurrentItem();
            Assert.Equal("Bravo. Food: 12. Talk, 3 of 4", _screenReader.Announced.Last().Text);

            coordinator.MovePrevious();
            Assert.Equal("Food: 12, 2 of 4", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void AnActionThatGivesThePlaceBack_ReadsThePartysRow()
        {
            var model = new PartyPopup();
            NarrationCoordinator coordinator = OpenOnBravo(model);
            coordinator.ActivateCurrentItem();

            coordinator.ActivateCurrentItem();

            Assert.Equal(1, model.Talks);
            Assert.Equal("Bravo, 2 of 2", _screenReader.Announced.Last().Text);
            coordinator.MovePrevious();
            Assert.Equal("Alpha, 1 of 2", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void CloseGivesThePlaceBack_OnThePartysRow()
        {
            var model = new PartyPopup();
            NarrationCoordinator coordinator = OpenOnBravo(model);
            coordinator.ActivateCurrentItem();
            coordinator.MoveNext();

            coordinator.ActivateCurrentItem();

            Assert.Equal(0, model.Talks);
            Assert.Equal("Bravo, 2 of 2", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void SpaceThatChangesNothing_StaysSilentAndInPlace()
        {
            NarrationCoordinator coordinator = OpenOnBravo(new PartyPopup());
            coordinator.ActivateCurrentItem();
            coordinator.MovePrevious();
            int spoken = _screenReader.Announced.Count;

            coordinator.ActivateCurrentItem();
            Assert.Equal(spoken, _screenReader.Announced.Count);

            coordinator.MoveNext();
            Assert.Equal("Talk, 3 of 4", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void WithoutTheFlag_SpaceSpeaksOnlyItsOutcome_AndTheCursorKeepsItsIndex()
        {
            NarrationCoordinator coordinator = OpenOnBravo(new PartyPopup(), activateRebuilds: false);

            coordinator.ActivateCurrentItem();
            Assert.Equal("Bravo. Food: 12.", _screenReader.Announced.Last().Text);

            coordinator.MoveNext();
            Assert.Equal("Talk, 3 of 4", _screenReader.Announced.Last().Text);
        }
    }
}
