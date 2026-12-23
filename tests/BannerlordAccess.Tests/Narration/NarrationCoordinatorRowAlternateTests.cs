using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 66: a source's own per-row AlternateAt wins over the descriptor's
    /// ItemAlternateAction (rows built in a source closure can consult the host —
    /// the trade screen's equipment-set mode); a null row result falls through. Where neither has
    /// one, the key that is no letter says so (round 164).
    /// </summary>
    public class NarrationCoordinatorRowAlternateTests
    {
        private sealed class FakeScreen
        {
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator Load(bool rowHandles)
        {
            _registry.Register(typeof(FakeScreen).FullName!, new ScreenDescriptor("Screen")
            {
                CustomListSource = (vm, log) => new ListSource(
                    count: () => 1,
                    textAt: _ => "Row",
                    isDisabledAt: _ => false,
                    isHiddenAt: _ => false,
                    activateAt: _ => { },
                    itemAt: _ => vm,
                    alternateAt: _ => rowHandles ? "Handled by the row." : null),
                ItemAlternateAction = (item, log) => "Handled by the descriptor.",
            });
            var coordinator = new NarrationCoordinator(
                _reader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("Movie", new FakeScreen());
            coordinator.MoveNext();
            return coordinator;
        }

        [Fact]
        public void TheRowHandlerWins()
        {
            Load(rowHandles: true).AlternateActivateCurrentItem();

            Assert.Equal("Handled by the row.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void ANullRowResultFallsThroughToTheDescriptor()
        {
            Load(rowHandles: false).AlternateActivateCurrentItem();

            Assert.Equal("Handled by the descriptor.", _reader.Announced.Last().Text);
        }

        private int _clicks;

        private readonly FakeLogSink _log = new FakeLogSink();

        /// <summary>The cursor on a row of a screen, with the row's second action or the screen's for its item, or none.</summary>
        private NarrationCoordinator OnARow(
            Func<string?>? secondAction = null, bool withAnItem = false, Func<object, LogService, string?>? ofTheScreen = null)
        {
            _registry.Register(typeof(FakeScreen).FullName!, new ScreenDescriptor("Screen")
            {
                CustomListSource = (vm, log) => PanelRow.ToSource(
                    () => new List<PanelRow> { new PanelRow(() => "Go to the tavern", alternate: secondAction, item: withAnItem ? () => vm : null) }),
                ItemAlternateAction = ofTheScreen,
            });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(_log), () => _clicks++);
            coordinator.OnMovieLoaded("Movie", new FakeScreen());
            coordinator.MoveNext();
            return coordinator;
        }

        private string[] SaidAtTheKey(NarrationCoordinator coordinator, bool saysIfThereIsNone)
        {
            _reader.Announced.Clear();
            coordinator.AlternateActivateCurrentItem(saysIfThereIsNone);
            return _reader.Announced.Select(said => said.Text).ToArray();
        }

        /// <summary>Round 164: Space on a row without an action says so, and Ctrl plus Space said nothing, in every menu and on every other screen.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ARowWithoutASecondAction_SaysSo(bool withAnItem)
        {
            NarrationCoordinator coordinator = OnARow(withAnItem: withAnItem);

            Assert.Equal(new[] { "No second action here." }, SaidAtTheKey(coordinator, saysIfThereIsNone: true));
            Assert.Equal(0, _clicks);
        }

        /// <summary>A screen that has one for its items has none for this one.</summary>
        [Fact]
        public void AnItemThatTheScreensActionIsNotFor_SaysSo()
        {
            NarrationCoordinator coordinator = OnARow(withAnItem: true, ofTheScreen: (_, _) => null);

            Assert.Equal(new[] { "No second action here." }, SaidAtTheKey(coordinator, saysIfThereIsNone: true));
            Assert.Equal(0, _clicks);
        }

        /// <summary>The letter is typed into text fields as well, and is a key of the game's in a scene: it stays silent where it does nothing.</summary>
        [Fact]
        public void AtTheLetter_SuchARowStaysSilent()
        {
            Assert.Empty(SaidAtTheKey(OnARow(), saysIfThereIsNone: false));
        }

        [Fact]
        public void ThePlaceAboveTheFirstRow_StaysSilent()
        {
            NarrationCoordinator coordinator = OnARow();
            coordinator.FocusHeader();

            Assert.Empty(SaidAtTheKey(coordinator, saysIfThereIsNone: true));
        }

        /// <summary>One that fails is there all the same: it is not said to be missing.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ASecondActionThatFails_IsSaidToHaveFailed(bool atTheKeyThatSaysSo)
        {
            NarrationCoordinator coordinator = OnARow(() => throw new InvalidOperationException("The game has none of it."));

            Assert.Equal(new[] { "That did not work." }, SaidAtTheKey(coordinator, atTheKeyThatSaysSo));
            Assert.Contains(_log.Entries, entry => entry.Message.Contains("row alternate action"));
        }

        /// <summary>The same for the action that a screen has for its items.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AScreensActionThatFails_IsSaidToHaveFailed(bool atTheKeyThatSaysSo)
        {
            NarrationCoordinator coordinator = OnARow(
                withAnItem: true, ofTheScreen: (_, _) => throw new InvalidOperationException("The game has none of it."));

            Assert.Equal(new[] { "That did not work." }, SaidAtTheKey(coordinator, atTheKeyThatSaysSo));
            Assert.Contains(_log.Entries, entry => entry.Message.Contains("alternate item action"));
        }
    }
}
