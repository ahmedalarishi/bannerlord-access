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

        private void Enter(bool shift = false)
        {
            _smithing.NoteEnterPressed(shift);
            _smithing.NoteEnterReleased();
        }

        [Fact]
        public void TheSmithy_OpensWithItsTabAndTheWorkOnTheAnvil()
        {
            string line = Said(Open).Single();

            Assert.StartsWith("Smithy. Forge tab, 2 of 3. One Handed Sword. The top row switches tabs", line);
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

        [Fact]
        public void ASmith_IsChosenInTheirWindow_WithEnter()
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
                    "Weapon Crafted! Balanced Crafted One Handed Sword. Up and down browse. Space on the name changes it. "
                        + "Enter or Escape finishes.",
                },
                Said(() => Enter(shift: true)));
            Assert.Equal(new[] { "event:/ui/crafting/craft_success" }, _sounds);

            Assert.Equal(new[] { "Now: One Handed Sword, stamina 100%" }, Said(() => Enter()));
            Assert.Equal(new[] { "Left and Right change the piece." }, Said(() => Enter()));
            Assert.Equal(1, Smithy.Forged);
        }

        /// <summary>
        /// Tab and Slash went to the smithy under the window (found by the review of round
        /// 122): the next Shift plus Enter forged a second weapon, and said nothing of it.
        /// </summary>
        [Fact]
        public void TheFinishedWeaponsWindow_KeepsTheKeys_OnTabAndSlash()
        {
            Smithy.WeaponForged = () =>
            {
                Design.IsInFinalCraftingStage = true;
                Design.CraftingResultPopup = Finished("Falchion");
                Changed("CraftingResultPopup");
            };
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
