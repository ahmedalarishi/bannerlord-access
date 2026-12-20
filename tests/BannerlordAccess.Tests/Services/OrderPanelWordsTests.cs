using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The battle order panel in words (round 111, the user's ask: Backspace reads the
    /// formation cards, and the whole panel is generally accessible).
    ///
    /// A sighted player who opens the panel sees a card for each formation: the digit
    /// that selects it, its troops by kind, a morale bar, an ammunition bar for
    /// formations that shoot, the captain's portrait, and a highlight on the selected
    /// ones (the prefab OrderTroopItem.xml, v1.5.7). Under them the order sets with
    /// their keys, each named after what the selected formations are doing now.
    /// </summary>
    public class OrderPanelWordsTests
    {
        private static FormationCard Card(
            string key, int troops, int? morale = 60, int? ammunition = null, string? captain = null, bool selected = true,
            params (string Kind, int Count)[] kinds)
        {
            return new FormationCard(key, kinds.Length == 0 ? new[] { ("Infantry", troops) } : kinds, troops, morale, ammunition, captain, selected);
        }

        // ---- one card ------------------------------------------------------------------------------

        [Fact]
        public void ACardSaysItsDigit_ItsTroops_AndItsMorale()
        {
            Assert.Equal("1: Infantry 24, morale 62", OrderPanelWords.Card(Card("1", 24, morale: 62)));
        }

        /// <summary>The card prints a number beside each kind's icon, and no total (round 149).</summary>
        [Fact]
        public void AFormationOfOneKindSaysTheNumberOfThatKind_AsTheCardPrintsIt()
        {
            FormationCard oneWithoutAKind = Card("1", 26, morale: 62, kinds: new[] { ("Infantry", 25) });

            Assert.Equal("1: Infantry 25, morale 62", OrderPanelWords.Card(oneWithoutAKind));
        }

        [Fact]
        public void AFormationThatShootsSaysItsAmmunition()
        {
            FormationCard archers = Card("2", 12, morale: 55, ammunition: 80, kinds: new[] { ("Archers", 12) });

            Assert.Equal("2: Archers 12, morale 55, ammunition 80 percent", OrderPanelWords.Card(archers));
        }

        [Fact]
        public void AMixedFormationNamesEachKindWithItsOwnCount()
        {
            FormationCard mixed = Card("1", 24, morale: 61, kinds: new[] { ("Infantry", 20), ("Archers", 4) });

            Assert.Equal("1: Infantry 20, Archers 4, morale 61", OrderPanelWords.Card(mixed));
        }

        [Fact]
        public void ACaptainIsNamed()
        {
            Assert.Equal("3: Cavalry 8, morale 70, captain Gudra", OrderPanelWords.Card(
                Card("3", 8, morale: 70, captain: "Gudra", kinds: new[] { ("Cavalry", 8) })));
        }

        [Fact]
        public void WhatIsNotKnownIsLeftOut_NeverGuessed()
        {
            FormationCard bare = new FormationCard("4", new (string, int)[0], 5, null, null, null, true);

            Assert.Equal("4: 5 troops", OrderPanelWords.Card(bare));
        }

        /// <summary>Round 150: "1 troops" in the owner's log, on the deployment screen; the card counts the same way.</summary>
        [Fact]
        public void OneTroopIsOneTroop()
        {
            FormationCard bare = new FormationCard("4", new (string, int)[0], 1, null, null, null, true);

            Assert.Equal("4: 1 troop", OrderPanelWords.Card(bare));
        }

        // ---- the cards together --------------------------------------------------------------------

        [Fact]
        public void TheCardsAreSentences_AndWhoIsSelectedIsSaidOnce_AtTheEnd()
        {
            var cards = new[] { Card("1", 24, 62), Card("2", 12, 55, kinds: new[] { ("Archers", 12) }) };

            Assert.Equal("1: Infantry 24, morale 62. 2: Archers 12, morale 55. All selected.", OrderPanelWords.Cards(cards));
        }

        [Theory]
        [InlineData(true, false, false, "Selected: 1.")]
        [InlineData(true, false, true, "Selected: 1 and 3.")]
        [InlineData(false, false, false, "None selected.")]
        [InlineData(true, true, true, "All selected.")]
        public void TheSelectionIsNamedByDigits(bool first, bool second, bool third, string expected)
        {
            var cards = new[] { Card("1", 10, selected: first), Card("2", 10, selected: second), Card("3", 10, selected: third) };

            Assert.EndsWith(expected, OrderPanelWords.Cards(cards));
        }

        [Fact]
        public void ASingleFormationNeedsNoWordAboutSelection_WhenItIsSelected()
        {
            Assert.Equal("1: Infantry 24, morale 62.", OrderPanelWords.Cards(new[] { Card("1", 24, 62) }));
        }

        [Fact]
        public void WithNoFormationsItSaysSo()
        {
            Assert.Equal("No troops to command.", OrderPanelWords.Cards(new FormationCard[0]));
        }

        // ---- keys and sets --------------------------------------------------------------------------

        [Fact]
        public void TheSetsAreNamedWithTheirKeys()
        {
            var sets = new[] { ("F1", "Charge"), ("F2", "Line"), ("F3", "Toggle") };

            Assert.Equal("F1 Charge, F2 Line, F3 Toggle", OrderPanelWords.Sets(sets));
        }

        [Fact]
        public void AnOpenedSetNamesItsOrders_AndMarksWhatTheSelectedFormationsAreDoing()
        {
            var orders = new[]
            {
                ("F1", "Move", "Default"),
                ("F2", "Follow Me", "Default"),
                ("F3", "Charge", "Active"),
                ("F4", "Fall Back", "PartiallyActive"),
                ("F5", "Stop", "Disabled"),
                ("F9", "Return", "Default"),
            };

            Assert.Equal(
                "Movement. F1 Move, F2 Follow Me, F3 Charge, active, F4 Fall Back, partly active, F5 Stop, not available, F9 Return.",
                OrderPanelWords.SetOpened("Movement", orders));
        }

        // ---- the panel as a whole -------------------------------------------------------------------

        [Fact]
        public void OpenedByItsKey_ThePanelSaysSo_ThenItsCards_ThenItsSets()
        {
            var cards = new[] { Card("1", 24, 62) };
            var sets = new[] { ("F1", "Charge"), ("F2", "Line") };

            Assert.Equal(
                "Orders open. 1: Infantry 24, morale 62. F1 Charge, F2 Line.",
                OrderPanelWords.PanelOpened(cards, sets));
        }

        /// <summary>Round 156: the panel's own keys are named as the game binds them now, once one moved.</summary>
        [Fact]
        public void TheOverviewNamesThePanelsKeys_AsTheGameBindsThemNow()
        {
            var game = new Fakes.FakeGameKeyBindings();
            game.Keys[GameKeyId.ViewOrders] = Key.V;
            game.Keys[GameKeyId.Hearers[1]] = Key.N;
            game.Keys[GameKeyId.Orders[8]] = Key.F10;
            game.KeyTexts[Key.V] = "V";
            game.KeyTexts[Key.F10] = "F10";

            Assert.Equal(
                "Battle orders. N: Infantry 24, morale 62. F1 Charge. "
                + "V opens and closes the order panel. Each formation's key selects it. F10 goes back inside a set.",
                OrderPanelWords.Overview(new[] { Card("N", 24, 62) }, new[] { ("F1", "Charge") }, new KeyBindings(KeyActions.All, game)));
        }

        /// <summary>Round 156: a formation's key on its card is its Select Group key as the game binds it now (OrderTroopItemVM, v1.5.7).</summary>
        [Fact]
        public void AFormationsKey_IsItsSelectGroupKey_AsTheGameBindsItNow()
        {
            var game = new Fakes.FakeGameKeyBindings();
            Assert.Equal("1", OrderPanelWords.FormationKey(game, 0));

            game.Keys[GameKeyId.Hearers[1]] = Key.N;
            Assert.Equal("N", OrderPanelWords.FormationKey(game, 0));

            game.Keys[GameKeyId.Hearers[2]] = null;
            Assert.Equal("2", OrderPanelWords.FormationKey(game, 1));
            Assert.Equal("9", OrderPanelWords.FormationKey(game, 8));
        }

        /// <summary>Round 156: a set's or an order's key is the one the game's panel shows, said as the game says it; where it shows none, the key of its place in the list.</summary>
        [Fact]
        public void AnOrdersKey_IsTheOneThePanelShows_SaidAsTheGameSaysIt()
        {
            var game = new Fakes.FakeGameKeyBindings();
            game.KeyTexts[Key.OpenBraces] = "[";

            Assert.Equal("F1", OrderPanelWords.KeyNow(game, Key.F1, 0));
            Assert.Equal("1", OrderPanelWords.KeyNow(game, Key.D1, 0));
            Assert.Equal("left bracket", OrderPanelWords.KeyNow(game, Key.OpenBraces, 0));
            Assert.Equal("F3", OrderPanelWords.KeyNow(game, null, 2));
            Assert.Equal("F9", OrderPanelWords.KeyNow(game, null, OrderPanelWords.ReturnIndex));

            game.Keys[GameKeyId.Orders[2]] = null;
            Assert.Equal(string.Empty, OrderPanelWords.KeyNow(game, null, 2));
        }

        [Fact]
        public void AnOrderWithoutAKey_IsSaidByItsName()
        {
            Assert.Equal(
                "Movement. F1 Move, Return.",
                OrderPanelWords.SetOpened("Movement", new[] { ("F1", "Move", "Default"), (string.Empty, "Return", "Default") }));
        }

        [Fact]
        public void TheOverviewOnDemand_SaysTheSame_AndHowToGetThere()
        {
            var cards = new[] { Card("1", 24, 62) };
            var sets = new[] { ("F1", "Charge") };

            Assert.Equal(
                "Battle orders. 1: Infantry 24, morale 62. F1 Charge. "
                + "Backspace opens and closes the order panel. Digits select formations. F9 goes back inside a set.",
                OrderPanelWords.Overview(cards, sets));
        }

        [Fact]
        public void AnExecutedOrderWithNoFormationNamed_IsStillSaid()
        {
            Assert.Equal("Ordered: Charge.", OrderPanelWords.Executed(null, "Charge"));
            Assert.Equal("Infantry, Archers: Charge", OrderPanelWords.Executed("Infantry, Archers: Charge", "Charge"));
        }

        [Theory]
        [InlineData(0, "Infantry")]
        [InlineData(1, "Archers")]
        [InlineData(2, "Cavalry")]
        [InlineData(3, "Horse archers")]
        public void TheFourKindsOfTroopsHaveWords(int formationClass, string expected)
        {
            Assert.Equal(expected, OrderPanelWords.KindWord(formationClass));
        }

        [Fact]
        public void AKindTheGameAddsLaterHasNoWord_AndIsLeftOut()
        {
            Assert.Null(OrderPanelWords.KindWord(9));
        }

        // ---- which formations have a card, and the selection readout (round 134) --------------------
        // The game's panel (MissionOrderTroopControllerVM.UpdateTroops, v1.5.7) gives no card to
        // a formation that holds only the player while the player steers their own body. The
        // owner chose that "Commanding:" goes by the cards. Their number counts the player
        // (round 149): until then the mod said the game's number without the player, which no
        // screen prints.

        [Theory]
        [InlineData(12, true, true, true)]
        [InlineData(5, false, true, true)]
        [InlineData(1, true, true, false)]
        [InlineData(0, false, true, false)]
        [InlineData(1, true, false, true)]
        public void AFormationHasACardAsOnTheGamesPanel(int units, bool playerInIt, bool playerSteers, bool expected)
        {
            Assert.Equal(expected, OrderPanelWords.HasCard(units, playerInIt, playerSteers));
        }

        [Fact]
        public void CommandingCountsAsTheCardDoes_WithThePlayer()
        {
            Assert.Equal(
                "Commanding: Infantry 14, Cavalry 12.",
                OrderPanelWords.Commanding(new[] { ("Infantry", 14, false), ("Cavalry", 12, true) }, playerSteers: true));
        }

        [Fact]
        public void CommandingLeavesOutAFormationThatHoldsOnlyThePlayer()
        {
            Assert.Equal(
                "Commanding: Infantry 14.",
                OrderPanelWords.Commanding(new[] { ("Infantry", 14, false), ("Ranged", 1, true) }, playerSteers: true));
        }

        [Fact]
        public void CommandingWithNothingThatHasACard_SaysNoFormationIsSelected()
        {
            Assert.Equal("No formation selected.", OrderPanelWords.Commanding(new[] { ("Ranged", 1, true) }, playerSteers: true));
            Assert.Equal("No formation selected.", OrderPanelWords.Commanding(new (string, int, bool)[0], playerSteers: true));
        }

        [Fact]
        public void AnOrderKeyWhereTheSceneHasNoOrders_SaysSo()
        {
            Assert.Equal("No battle orders here.", OrderPanelWords.NoBattleOrders);
        }
    }
}
