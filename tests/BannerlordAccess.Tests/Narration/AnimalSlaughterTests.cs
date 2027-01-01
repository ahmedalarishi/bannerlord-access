using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// U on an animal of yours in the inventory (round 165, the owner's choice): the first press
    /// says what the game warns of over its button, and the next one slaughters. The game asks
    /// nothing and takes nothing back, so most of these tests hold that nothing dies unheard.
    ///
    /// It is switched off, by the owner's word (round 166): a slaughter makes final all that was
    /// done on the screen before it. It stays off until U only marks an animal and Enter slaughters
    /// it (round 168). So these tests switch it on, but for the ones under the first heading, which
    /// hold that nobody comes to it who did not write the line into the settings file.
    /// </summary>
    public class AnimalSlaughterTests : ScreenBuilderTests
    {
        private const string Asked = "Slaughter. You will not be able to undo this action. U again does it.";

        private const string NotConfirmed = "First confirm what you moved, then it can be slaughtered.";

        private const string SixHogs = "Hog, Value: 50, you have 6";

        /// <summary>The inventory as the map opens it: the other side is the pile that is destroyed.</summary>
        private static FakeTrade Inventory() => new FakeTrade(InventoryMode.Default, withAnotherParty: false);

        private static ScreenDescriptor Descriptor(string settings)
        {
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(registry, ModSettings.Parse(settings), noGame, noGame, noGame, noGame);
            return registry.Find("TaleWorlds.CampaignSystem.ViewModelCollection.Inventory.SPInventoryVM")!;
        }

        /// <summary>The screen in play, with the cursor on the row that reads so, before its place in the list.</summary>
        private ScreenInPlay On(FakeTrade screen, string row, string settings = "AnimalSlaughter=true\n")
        {
            var play = new ScreenInPlay(Descriptor(settings), screen, Log);
            var rows = new List<string>();
            while (rows.Count < 20)
            {
                rows.Add(play.SaidAt(Key.Down).Single());
                if (rows[rows.Count - 1].StartsWith(row + ", ", StringComparison.Ordinal))
                {
                    return play;
                }
            }

            throw new InvalidOperationException($"No row reads '{row}'. The rows: {string.Join(" | ", rows)}");
        }

        /// <summary>Everything said at U, alone or with Shift or Ctrl, which the game takes for five and for all there are.</summary>
        private static string[] SaidAtU(FakeTrade screen, ScreenInPlay play, params Key[] held)
        {
            screen.AtOnce = held.Contains(Key.LeftShift) ? 5 : held.Contains(Key.LeftControl) ? int.MaxValue : 1;
            string[] said = play.SaidAt(Key.U, held);
            screen.AtOnce = 1;
            return said;
        }

        private static string[] Yours(FakeTrade screen) => screen.RightItemListVM.Select(row => $"{row.ItemDescription} {row.ItemCount}").ToArray();

        // ---- switched off, unless the settings file has the line ----

        /// <summary>U is then what it is on every thing that nobody wears, however often it is pressed and whatever is held with it.</summary>
        [Theory]
        [InlineData("")]
        [InlineData("AnimalSlaughter=false\n")]
        [InlineData("AnimalSlaughter=\n")]
        public void SwitchedOff_NothingIsSlaughtered_AndUIsAsOnGoods(string settings)
        {
            FakeTrade inventory = Inventory();
            FakeTradeItem hogs = inventory.AddYours("Hog", 50, 6, "Animal");
            ScreenInPlay play = On(inventory, SixHogs, settings);
            Assert.True(hogs.CanBeSlaughtered);

            foreach (Key[] held in new[] { new Key[0], new Key[0], new[] { Key.LeftShift }, new[] { Key.LeftShift }, new[] { Key.LeftControl }, new[] { Key.LeftControl } })
            {
                Assert.Equal(new[] { "Hog cannot be equipped." }, SaidAtU(inventory, play, held));
            }

            Assert.Equal(new[] { "Hog 6" }, Yours(inventory));
        }

        /// <summary>On the trader's side it is no other word, and everything else on the row goes on as it did.</summary>
        [Fact]
        public void SwitchedOff_AnAnimalIsBoughtAndMovedAsAnythingElse()
        {
            var trade = new FakeTrade();
            trade.AddTheirs("Hog", 50, 6, "Animal");
            ScreenInPlay play = On(trade, "Hog, cost 50, stock 6", string.Empty);

            Assert.Equal(new[] { "Hog cannot be equipped." }, play.SaidAt(Key.U));
            Assert.Equal(new[] { "Moved one Hog." }, play.SaidAt(Key.Space));
            Assert.Equal(new[] { "Hog 1" }, Yours(trade));
        }

        // ---- asked first, and done at the second press ----

        [Fact]
        public void TheFirstU_SaysWhatTheGameWarnsOf_AndTheNextOneSlaughters()
        {
            FakeTrade inventory = Inventory();
            inventory.AddYours("Hog", 50, 6, "Animal");
            ScreenInPlay play = On(inventory, SixHogs);

            Assert.Equal(new[] { Asked }, play.SaidAt(Key.U));
            Assert.Equal(new[] { "Hog 6" }, Yours(inventory));

            Assert.Equal(new[] { "Slaughtered one Hog." }, play.SaidAt(Key.U));
            Assert.Equal(new[] { "Hog 5", "Meat 2" }, Yours(inventory));
        }

        /// <summary>
        /// A key pressed once too often may not cost another one. A sheep leaves one of meat, so
        /// you have as many things then as when it asked, and it asks again all the same.
        /// </summary>
        [Theory]
        [InlineData("Hog", new[] { "Hog 5", "Meat 2" })]
        [InlineData("Sheep", new[] { "Sheep 5", "Meat 1" })]
        public void AfterEachOne_ItAsksAgain(string animal, string[] yours)
        {
            FakeTrade inventory = Inventory();
            inventory.AddYours(animal, 50, 6, "Animal");
            ScreenInPlay play = On(inventory, $"{animal}, Value: 50, you have 6");
            play.SaidAt(Key.U);
            play.SaidAt(Key.U);

            Assert.Equal(new[] { Asked }, play.SaidAt(Key.U));
            Assert.Equal(yours, Yours(inventory));
        }

        /// <summary>Who comes back to a row may not remember what they heard there.</summary>
        [Fact]
        public void WhatWasHeard_CountsOnThatRowAlone_AndWhileTheCursorStaysThere()
        {
            FakeTrade inventory = Inventory();
            inventory.AddYours("Hog", 50, 6, "Animal");
            inventory.AddYours("Sheep", 60, 2, "Animal");
            ScreenInPlay play = On(inventory, SixHogs);

            Assert.Equal(new[] { Asked }, play.SaidAt(Key.U));
            play.SaidAt(Key.Down);
            play.SaidAt(Key.Up);
            Assert.Equal(new[] { Asked }, play.SaidAt(Key.U));
            play.SaidAt(Key.Down);
            Assert.Equal(new[] { Asked }, play.SaidAt(Key.U));

            Assert.Equal(new[] { "Hog 6", "Sheep 2" }, Yours(inventory));
        }

        /// <summary>
        /// "U again" is the very next thing. A slaughter makes final what was moved before it, so
        /// what lies on the discard pile by then is gone for good.
        /// </summary>
        [Theory]
        [InlineData(Key.Space, "Moved one Hog to the discard pile.")]
        [InlineData(Key.Left, "Hog, Value: 50, you have 5")]
        public void AMoveBetweenTheTwo_MakesItAskAnew(Key key, string moved)
        {
            FakeTrade inventory = Inventory();
            inventory.AddYours("Hog", 50, 6, "Animal");
            ScreenInPlay play = On(inventory, SixHogs);
            play.SaidAt(Key.U);

            Assert.Equal(new[] { moved }, play.SaidAt(key));
            Assert.Equal(new[] { Asked }, play.SaidAt(Key.U));
            Assert.Equal(new[] { "Hog 5" }, Yours(inventory));
        }

        /// <summary>It was moved all the same where it came back since, as with the game's A, which takes all that lies on the pile.</summary>
        [Theory]
        [InlineData(Key.Space)]
        [InlineData(Key.Left)]
        public void AMoveThatCameBack_MakesItAskAnewToo(Key key)
        {
            FakeTrade inventory = Inventory();
            inventory.AddYours("Hog", 50, 6, "Animal");
            ScreenInPlay play = On(inventory, SixHogs);
            play.SaidAt(Key.U);

            play.SaidAt(key);
            inventory.ExecuteBuyAllItems();

            Assert.Equal(new[] { Asked }, play.SaidAt(Key.U));
            Assert.Equal(new[] { "Hog 6" }, Yours(inventory));
        }

        /// <summary>
        /// The game's own keys move everything while the cursor stays on its row: A takes what lies
        /// on the pile, and D puts there all that is not locked. A slaughter would make it final
        /// that all of that is gone.
        /// </summary>
        [Theory]
        [InlineData(nameof(FakeTrade.ExecuteBuyAllItems), new[] { "Hog 6", "Grain 3", "Hides 2" })]
        [InlineData(nameof(FakeTrade.ExecuteSellAllItems), new[] { "Hog 6" })]
        public void WhatTheGamesOwnKeysMoved_MakesItAskAnew(string method, string[] yours)
        {
            FakeTrade inventory = Inventory();
            inventory.AddTheirs("Hides", 30, 2, "Goods");
            inventory.AddYours("Hog", 50, 6, "Animal").IsLocked = true;
            inventory.AddYours("Grain", 12, 3, "Goods");
            ScreenInPlay play = On(inventory, SixHogs);
            Assert.Equal(new[] { Asked }, play.SaidAt(Key.U));

            typeof(FakeTrade).GetMethod(method)!.Invoke(inventory, null);

            Assert.Equal(new[] { Asked }, play.SaidAt(Key.U));
            Assert.Equal(yours, Yours(inventory));
            Assert.Equal(new[] { "Slaughtered one Hog." }, play.SaidAt(Key.U));
        }

        /// <summary>The row goes with its last one, as at a move, and the cursor stays in the gap: a third U finds nothing there.</summary>
        [Fact]
        public void TheLastOne_TakesItsRowWithIt()
        {
            FakeTrade inventory = Inventory();
            inventory.AddYours("Hog", 50, 1, "Animal");
            inventory.AddYours("Grain", 12, 3, "Goods");
            ScreenInPlay play = On(inventory, "Hog, Value: 50, you have 1");
            play.SaidAt(Key.U);

            Assert.Equal(new[] { "Slaughtered one Hog." }, play.SaidAt(Key.U));
            Assert.Empty(play.SaidAt(Key.U));
            Assert.StartsWith("Grain, ", play.SaidAt(Key.Down).Single());
            Assert.Equal(new[] { "Grain 3", "Meat 2" }, Yours(inventory));
        }

        // ---- several at a press ----

        /// <summary>What a press takes is the game's to say: five with Shift, all of them with Ctrl, and never more than there are.</summary>
        [Theory]
        [InlineData(Key.LeftShift, 12, "Slaughter 5. You will not be able to undo this action. Shift plus U again does it.", "Slaughtered 5 Hog.")]
        [InlineData(Key.LeftShift, 3, "Slaughter 3. You will not be able to undo this action. Shift plus U again does it.", "Slaughtered 3 Hog.")]
        [InlineData(Key.LeftControl, 12, "Slaughter 12. You will not be able to undo this action. Ctrl plus U again does it.", "Slaughtered 12 Hog.")]
        [InlineData(Key.LeftShift, 1, Asked, "Slaughtered one Hog.")]
        [InlineData(Key.LeftControl, 1, Asked, "Slaughtered one Hog.")]
        public void WithShiftOrCtrl_TheFirstPressSaysHowMany_AndTheNextOneTakesThem(Key held, int count, string asked, string done)
        {
            FakeTrade inventory = Inventory();
            inventory.AddYours("Hog", 50, count, "Animal");
            ScreenInPlay play = On(inventory, $"Hog, Value: 50, you have {count}");

            Assert.Equal(new[] { asked }, SaidAtU(inventory, play, held));
            Assert.Equal(new[] { $"Hog {count}" }, Yours(inventory));
            Assert.Equal(new[] { done }, SaidAtU(inventory, play, held));
        }

        /// <summary>Who heard of one has not heard of twelve.</summary>
        [Fact]
        public void ASecondPressForAnotherNumber_AsksAnew()
        {
            FakeTrade inventory = Inventory();
            inventory.AddYours("Hog", 50, 12, "Animal");
            ScreenInPlay play = On(inventory, "Hog, Value: 50, you have 12");

            Assert.Equal(new[] { Asked }, SaidAtU(inventory, play));
            Assert.StartsWith("Slaughter 12. ", SaidAtU(inventory, play, Key.LeftControl).Single());
            Assert.StartsWith("Slaughter 5. ", SaidAtU(inventory, play, Key.LeftShift).Single());
            Assert.Equal(new[] { Asked }, SaidAtU(inventory, play));

            Assert.Equal(new[] { "Hog 12" }, Yours(inventory));
        }

        /// <summary>Ctrl plus Space is the other key of a second action elsewhere. Here it moves the whole stack, and that is all it does.</summary>
        [Fact]
        public void CtrlPlusSpace_MovesTheStack_AndSlaughtersNone()
        {
            FakeTrade inventory = Inventory();
            inventory.AddYours("Hog", 50, 6, "Animal");
            ScreenInPlay play = On(inventory, SixHogs);
            play.SaidAt(Key.U);

            inventory.AtOnce = int.MaxValue;
            Assert.Equal(new[] { "Moved 6 Hog to the discard pile." }, play.SaidAt(Key.Space, Key.LeftControl));

            Assert.Empty(Yours(inventory));
            Assert.Equal(6, inventory.LeftItemListVM.Single().ItemCount);
        }

        // ---- where it cannot be done just now ----

        /// <summary>
        /// Once something has moved in a trade the game slaughters nothing. The rows that did not
        /// move still say that they can be, until the mouse comes over them, and the game's own
        /// function does not ask again: what was bought would then be yours for nothing, for a
        /// slaughter makes all that was done so far the state that Escape goes back to.
        /// </summary>
        [Fact]
        public void InATrade_OnceSomethingHasMoved_ItSaysToConfirmFirst()
        {
            var trade = new FakeTrade();
            trade.AddTheirs("Grain", 12, 40, "Goods");
            FakeTradeItem hogs = trade.AddYours("Hog", 50, 6, "Animal");
            ScreenInPlay play = On(trade, "Hog, price 50, you have 6");
            Assert.Equal(new[] { Asked }, play.SaidAt(Key.U));

            play.SaidAtTheGames(nameof(FakeTrade.ExecuteBuyAllItems));
            Assert.True(hogs.CanBeSlaughtered);
            Assert.Equal(new[] { NotConfirmed }, play.SaidAt(Key.U));
            Assert.Equal(new[] { NotConfirmed }, play.SaidAt(Key.U));

            Assert.Equal(new[] { "Hog 6", "Grain 40" }, Yours(trade));
        }

        /// <summary>Some of the same kind that were taken from the other side just now keep all of them alive, and once they lie there again nothing does.</summary>
        [Fact]
        public void WhereSomeOfThemWereTakenJustNow_ItSaysToConfirmFirst()
        {
            var loot = new FakeTrade(InventoryMode.Loot, withAnotherParty: false);
            loot.AddTheirs("Hog", 50, 2, "Animal");
            loot.AddYours("Hog", 50, 6, "Animal");
            ScreenInPlay play = On(loot, SixHogs);

            play.SaidAt(Key.Right);
            Assert.Equal(new[] { NotConfirmed }, play.SaidAt(Key.U));
            play.SaidAt(Key.Left);
            Assert.Equal(new[] { Asked }, play.SaidAt(Key.U));
        }

        /// <summary>A stash, a warehouse and another party of yours: the game slaughters nothing on such a screen (InventoryScreenHelper, read from the game's code, v1.5.7).</summary>
        [Theory]
        [InlineData("Stash", false)]
        [InlineData("Warehouse", false)]
        [InlineData("Default", true)]
        public void WhereTheScreenIsForStoringAlone_ItSaysSo(string usage, bool withAnotherParty)
        {
            var screen = new FakeTrade((InventoryMode)Enum.Parse(typeof(InventoryMode), usage), withAnotherParty);
            screen.AddYours("Hog", 50, 6, "Animal");

            Assert.Equal(new[] { "Nothing can be slaughtered here." }, On(screen, SixHogs).SaidAt(Key.U));
        }

        [Fact]
        public void WhereTheGameHasAnotherReason_ItSaysNoMoreThanItKnows()
        {
            FakeTrade inventory = Inventory();
            inventory.AddYours("Hog", 50, 6, "Animal").IsKept = true;

            Assert.Equal(new[] { "It cannot be slaughtered now." }, On(inventory, SixHogs).SaidAt(Key.U));
        }

        /// <summary>It said to move it over and put it on, which nobody can.</summary>
        [Fact]
        public void AnAnimalOfTheOtherSides_IsNotYoursToSlaughter()
        {
            var trade = new FakeTrade();
            trade.AddTheirs("Hog", 50, 6, "Animal");

            Assert.Equal(new[] { "Only your own animals can be slaughtered." }, On(trade, "Hog, cost 50, stock 6").SaidAt(Key.U));
        }

        /// <summary>The game says that it can and then does nothing: nothing is claimed, and the log has it.</summary>
        [Fact]
        public void WhereTheGameTakesNone_ItIsNotSaidToBeDone()
        {
            FakeTrade inventory = Inventory();
            inventory.DoesNotSlaughter = true;
            inventory.AddYours("Hog", 50, 6, "Animal");
            ScreenInPlay play = On(inventory, SixHogs);
            play.SaidAt(Key.U);

            Assert.Equal(new[] { "That did not work." }, play.SaidAt(Key.U));
            Assert.Contains("'Hog'", TakeWarnings().Single());
        }

        // ---- what else U does here ----

        /// <summary>The game would slaughter a horse too, a pack horse among them. U puts it on, and that stays so.</summary>
        [Fact]
        public void AHorse_IsPutOn_AndNeverSlaughtered()
        {
            FakeTrade inventory = Inventory();
            FakeTradeItem horse = inventory.AddYours("Sumpter Horse", 90, 2, "Horse");
            ScreenInPlay play = On(inventory, "Sumpter Horse, Value: 90, you have 2");
            Assert.True(horse.CanBeSlaughtered);

            Assert.Equal(new[] { "Equipped Sumpter Horse." }, play.SaidAt(Key.U));
            Assert.Equal(new[] { "Equipped Sumpter Horse." }, play.SaidAt(Key.U));
            Assert.Equal(2, horse.PutOn);
            Assert.Empty(Yours(inventory));
        }

        /// <summary>An animal goes into no set of equipment, so which one is chosen makes no difference.</summary>
        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void TheChosenSet_IsNoReasonAgainstIt(bool civilian, bool stealth)
        {
            FakeTrade inventory = Inventory();
            inventory.IsCivilianMode = civilian;
            inventory.IsStealthMode = stealth;
            inventory.AddYours("Hog", 50, 6, "Animal");

            Assert.Equal(new[] { Asked }, On(inventory, SixHogs).SaidAt(Key.U));
        }
    }
}
