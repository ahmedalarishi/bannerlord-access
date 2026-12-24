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
    /// The smithy as a player meets it (round 122): the real registration in the real
    /// coordinator, with the game's change events in the game's order.
    /// </summary>
    public class SmithyPlayTests : SmithyTests
    {
        private const string ChoiceKeys = "Up and down browse. Space or Enter chooses. Escape closes.";

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly List<string> _sounds = new List<string>();
        private readonly NarrationCoordinator _smithing;

        public SmithyPlayTests()
        {
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeSmithy).FullName!, Screen);
            _smithing = new NarrationCoordinator(
                _screenReader, registry, Log, playActivationSound: () => _sounds.Add("click"), playGameSound: _sounds.Add);
            Design.AddPieces("Blade", "Simple Warsword Blade", "Tournament Flat Blade");
            Design.SetNumber("Weight: ", "1.25");
        }

        private FakeWeaponDesign Design => Smithy.WeaponDesign;

        /// <summary>Everything said during this, in order.</summary>
        private string[] Said(Action action)
        {
            int before = _screenReader.Announced.Count;
            action();
            return _screenReader.Announced.Skip(before).Select(line => line.Text).ToArray();
        }

        private void Open() => _smithing.OnMovieLoaded("Crafting", Smithy);

        /// <summary>The game tells of a change on the smithy or on one of the parts it is made of.</summary>
        private void Changed(string property) => _smithing.OnViewModelPropertyChanged(Smithy, property);

        private void GoTo(string start)
        {
            for (int row = 0; row < 60; row++)
            {
                if (Said(_smithing.MoveNext).Single().StartsWith(start, StringComparison.Ordinal))
                {
                    return;
                }
            }

            Assert.Fail($"No row starts with '{start}'.");
        }

        /// <summary>Enter, pressed and let go, and the upkeep of the frame after it.</summary>
        private void Enter(bool shift = false)
        {
            _smithing.NoteEnterPressed(shift);
            _smithing.NoteEnterReleased();
            _smithing.Tick();
        }

        [Fact]
        public void TheSmithy_OpensWithItsTabAndTheWorkOnTheAnvil()
        {
            Assert.Equal(
                new[]
                {
                    "Smithy. Forge tab, 2 of 3. One Handed Sword. Tab switches tabs, H jumps between parts. Space or Enter acts on the row. "
                        + "Shift plus Enter forges, smelts or refines at once. F1 reads the numbers. Escape leaves.",
                },
                Said(Open));
        }

        /// <summary>Round 153: the key that forges at once is the player's. While it is the one it came with, the hint says Shift plus Enter, as before.</summary>
        [Fact]
        public void TheHint_NamesThePlayersKeyToForgeAtOnce()
        {
            var keys = new KeyBindings(KeyActions.All);
            keys.Choose(keys.Choices.With(SmithyActions.MainRow.Slots[0], KeyChord.Ctrl(Key.F10)));

            Assert.Equal(
                "Tab switches tabs, H jumps between parts. Space or Enter acts on the row. "
                    + "Ctrl plus F10 forges, smelts or refines at once. F1 reads the numbers. Escape leaves.",
                ScreenWith(new FakeSmithyGame(), keys: keys).DynamicAttachHint!(Smithy, Log));
        }

        [Fact]
        public void ATab_IsSaidOnce_WhenTheGameHasSwitched()
        {
            Open();
            GoTo("Forge tab");

            Assert.Empty(Said(() => _smithing.AdjustCurrent(-1)));
            Assert.Equal(new[] { "Smelt tab, 1 of 3. Select an item to smelt" }, Said(() =>
            {
                Changed("MainActionText");
                _smithing.Tick();
                _smithing.Tick();
            }));
        }

        /// <summary>Enter chooses the smith in their window. An Escape right before it that the game did not take is forgotten.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ASmith_IsChosenInTheirWindow_WithEnter(bool escapeBefore)
        {
            var gudra = new FakeSmith("Gudra the Shieldmaiden", "85%", 62);
            FakeSmithPopup window = Smithy.CraftingHeroPopup;
            window.CraftingHeroes.AddRange(new[] { Smithy.CurrentCraftingHero, gudra });
            gudra.Chosen = () =>
            {
                window.IsVisible = false;
                Changed("IsVisible");
                Smithy.CurrentCraftingHero = gudra;
            };
            Open();
            GoTo("Smith:");

            Assert.Empty(Said(_smithing.ActivateCurrentItem));
            Assert.Equal(new[] { "Select character for smithing. " + ChoiceKeys }, Said(() => Changed("IsVisible")));
            GoTo("Gudra");
            if (escapeBefore)
            {
                _smithing.NoteEscapePressed();
            }

            Assert.Equal(new[] { "Smith: Gudra the Shieldmaiden, stamina 85%, skill 62" }, Said(() => Enter()));
            Assert.Equal(0, Smithy.Forged);
        }

        [Fact]
        public void Escape_InAWindow_SaysThatNothingWasChosen()
        {
            Open();
            GoTo("One Handed Sword");
            _smithing.ActivateCurrentItem();
            Assert.Equal(new[] { "Choose What to Craft. " + ChoiceKeys }, Said(() => Changed("IsVisible")));

            Assert.Equal(new[] { "Canceled." }, Said(() =>
            {
                _smithing.NoteEscapePressed();
                Design.WeaponClassSelectionPopup.IsVisible = false;
                Changed("IsVisible");
            }));
        }

        /// <summary>
        /// The whole of a forging. Enter on a piece spends nothing; Shift plus Enter forges
        /// from there. What the game says on the way is heard before the finished weapon.
        /// Enter then leaves the window, and the next Enter is back on the piece.
        /// </summary>
        [Fact]
        public void AWeapon_IsForgedWithShiftEnter_AndLeftWithEnter()
        {
            Smithy.WeaponForged = () =>
            {
                _screenReader.Announce("New Smithing Part Unlocked", AnnouncementPriority.High);
                Design.IsInFinalCraftingStage = true;
                Changed("IsInFinalCraftingStage");
                Design.CraftingResultPopup = Finished("Balanced Crafted One Handed Sword");
                Changed("CraftingResultPopup");
            };
            Open();
            GoTo("Blade:");

            Assert.Equal(new[] { "Left and Right change the piece." }, Said(() => Enter()));
            Assert.Equal(0, Smithy.Forged);

            _sounds.Clear();
            Assert.Equal(
                new[]
                {
                    "New Smithing Part Unlocked",
                    "Weapon Crafted! Balanced Crafted One Handed Sword. Up and down browse, H jumps to the name. Space there changes it. "
                        + "Enter or Escape finishes.",
                },
                Said(() => Enter(shift: true)));
            Assert.Equal(new[] { "event:/ui/crafting/craft_success" }, _sounds);

            Assert.Equal(new[] { "Now: One Handed Sword, stamina 100%" }, Said(() => Enter()));
            Assert.Equal(new[] { "Left and Right change the piece." }, Said(() => Enter()));
            Assert.Equal(1, Smithy.Forged);
        }

        /// <summary>
        /// Forged from the Forge row, and left with Enter: the cursor stands on the work, which
        /// is what the line names. One Enter too many opens the weapon types, and costs nothing.
        /// </summary>
        [Fact]
        public void AfterTheFinishedWeapon_OneEnterTooMany_ForgesNothing()
        {
            TheForgeMakes("Falchion");
            Open();
            Assert.StartsWith("Forge, ", Said(_smithing.FocusLast).Single());
            Enter();

            Assert.Equal(new[] { "Now: One Handed Sword, stamina 100%" }, Said(() => Enter()));
            Enter();

            Assert.Equal(1, Smithy.Forged);
            Assert.True(Design.WeaponClassSelectionPopup.IsVisible);
        }

        /// <summary>Enter goes down on one weapon, and End is pressed before it comes up: that weapon is chosen, none is smelted.</summary>
        [Fact]
        public void Enter_ActsOnTheWeaponItWentDownOn()
        {
            Smithy.ExecuteSwitchToSmelting();
            Smithy.Smelting.Add("Falchion", 1);
            Smithy.Smelting.Add("Heirloom Sword", 1);
            Smithy.Material("Charcoal").ResourceAmount = 5;
            Open();
            GoTo("Heirloom Sword");
            _smithing.ActivateCurrentItem();
            _smithing.MovePrevious();

            _smithing.NoteEnterPressed();
            Assert.Equal("Smelt: Heirloom Sword, 15 of 15", Said(_smithing.FocusLast).Single());
            Assert.Equal(new[] { "Falchion, selected" }, Said(() => _smithing.NoteEnterReleased()));

            Assert.Equal(2, Smithy.Smelting.SmeltableItemList.Count);
        }

        /// <summary>Shift plus Enter goes down on the Smelt tab and comes up on the Forge tab: nothing is smelted, nothing is forged.</summary>
        [Fact]
        public void ShiftEnter_IsForTheTabItWentDownOn()
        {
            Smithy.ExecuteSwitchToSmelting();
            Smithy.Smelting.Add("Falchion", 1);
            Smithy.Material("Charcoal").ResourceAmount = 5;
            Open();
            GoTo("Falchion");
            _smithing.ActivateCurrentItem();

            _smithing.NoteEnterPressed(shift: true);
            Smithy.ExecuteSwitchToCrafting();
            _smithing.NoteEnterReleased();

            Assert.Equal(0, Smithy.Forged);
            Assert.Single(Smithy.Smelting.SmeltableItemList);
        }

        /// <summary>
        /// Tab and Slash went to the smithy under the window (found by the review of round
        /// 122): the next Shift plus Enter forged a second weapon, and said nothing of it.
        /// </summary>
        [Fact]
        public void TheFinishedWeaponsWindow_KeepsTheKeys_OnTabAndSlash()
        {
            TheForgeMakes("Falchion");
            Open();
            Enter(shift: true);

            Assert.Empty(Said(() =>
            {
                _smithing.NextTab();
                _smithing.PreviousTab();
                _smithing.CyclePanelFocus(+1);
                _smithing.Tick();
            }));
            Assert.StartsWith("Name: Falchion", Said(_smithing.MoveNext).Single());
            Assert.Equal(new[] { "Now: One Handed Sword, stamina 100%" }, Said(() => Enter(shift: true)));
            Assert.Equal(1, Smithy.Forged);
        }

        /// <summary>
        /// The game's Q under the window with the finished weapon turns the tab. After Done
        /// the player stands on the Smelt tab, and what is on the anvil is not its business.
        /// </summary>
        [Fact]
        public void ATabTurnedUnderTheFinishedWeapon_IsWhatIsSaidAfterDone()
        {
            TheForgeMakes("Falchion");
            Open();
            Enter(shift: true);
            Smithy.ExecuteSwitchToSmelting();
            Changed("MainActionText");
            Assert.Empty(Said(_smithing.Tick));

            Assert.Equal(new[] { "Smelt tab, 1 of 3. Select an item to smelt" }, Said(() => Enter()));
        }

        /// <summary>At the second forging of a visit the flag goes up while the window still holds the weapon before.</summary>
        [Fact]
        public void TheSecondWeapon_IsNotToldAsTheFirst()
        {
            Design.CraftingResultPopup = Finished("First");
            Open();

            Design.IsInFinalCraftingStage = true;
            Assert.Empty(Said(() => Changed("IsInFinalCraftingStage")));
            Design.CraftingResultPopup = Finished("Second");
            Assert.StartsWith("Weapon Crafted! Second.", Said(() => Changed("CraftingResultPopup")).Single());
        }

        /// <summary>The next press of Forge opens the window with this weapon.</summary>
        private void TheForgeMakes(string weapon) => Smithy.WeaponForged = () =>
        {
            Design.IsInFinalCraftingStage = true;
            Design.CraftingResultPopup = Finished(weapon);
            Changed("CraftingResultPopup");
        };

        private FakeCraftingResult Finished(string name) => new FakeCraftingResult
        {
            ItemName = name,
            WindowLeft = () =>
            {
                Design.IsInFinalCraftingStage = false;
                Changed("IsInFinalCraftingStage");
            },
        };

        [Fact]
        public void F1_ReadsTheNumbers_AndTheCursorStays()
        {
            Open();
            GoTo("Blade:");

            Assert.Equal(new[] { "One Handed Sword. Weight 1.25. Difficulty 50, Smithing 35." }, Said(_smithing.ReadSummary));
            Assert.Equal(new[] { "Tournament Flat Blade, tier 1." }, Said(() => _smithing.AdjustCurrent(1)));
        }
    }
}
