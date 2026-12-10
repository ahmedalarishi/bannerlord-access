using System;
using System.Linq;
using BannerlordAccess.Services;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What is said after a change on the smithy's Forge tab (round 122). The owner chose to
    /// hear each number that changed with its difference. The numbers of the sword are the
    /// game's own, worked out with its compiled code, v1.5.7.
    /// </summary>
    public class WeaponDesignLineTests
    {
        private const string Locked = "Forge, disabled: You haven't unlocked some of the selected pieces.";

        private static readonly string[] SwordNumbers =
        {
            "Weight: =1.25", "Weapon Reach: =101", "Thrust Speed: =93", "Swing Speed: =94",
            "Thrust Pierce Damage: =36", "Swing Cut Damage: =50", "Handling: =96",
        };

        private static WeaponDesignState Sword(Action<WeaponDesignState>? change = null)
        {
            var state = new WeaponDesignState
            {
                WeaponType = "One Handed Sword",
                Usage = "One Handed",
                Difficulty = DesignNumber.Parse("Difficulty: 50"),
                Smithing = DesignNumber.Parse("Smithing: 35"),
                ForgeLabel = "Forge",
            };
            state.Pieces.Add(new DesignPiece("Blade", "simple_warsword", "Simple Warsword Blade, tier 1"));
            state.Pieces.Add(new DesignPiece("Guard", "ridged", "Ridged Northern Guard, tier 1"));
            state.Flags.AddRange(new[] { "Civillian", "One Handed" });
            SetNumbers(state, SwordNumbers);
            change?.Invoke(state);
            return state;
        }

        private static void SetNumbers(WeaponDesignState state, params string[] numbers)
        {
            foreach (string[] pair in numbers.Select(number => number.Split('=')))
            {
                int place = state.Numbers.FindIndex(number => number.Label == pair[0].Trim().TrimEnd(':'));
                var changed = new DesignNumber(pair[0], pair[1]);
                if (place < 0)
                {
                    state.Numbers.Add(changed);
                }
                else
                {
                    state.Numbers[place] = changed;
                }
            }
        }

        private static WeaponDesignState WithTournamentBlade() => Sword(state =>
        {
            state.Pieces[0] = new DesignPiece("Blade", "tournament_flat", "Tournament Flat Blade, tier 1");
            SetNumbers(
                state, "Weight: =1.15", "Weapon Reach: =91", "Swing Speed: =100", "Thrust Pierce Damage: =35",
                "Swing Cut Damage: =46", "Handling: =101");
        });

        [Fact]
        public void ANewPieceSaysEachChangedNumberWithItsDifference()
        {
            Assert.Equal(
                "Tournament Flat Blade, tier 1. Weight 1.15, minus 0.10. Weapon Reach 91, minus 10. Swing Speed 100, plus 6. "
                + "Thrust Pierce Damage 35, minus 1. Swing Cut Damage 46, minus 4. Handling 101, plus 5.",
                WeaponDesignLine.Change(Sword(), WithTournamentBlade(), "Blade"));
        }

        [Fact]
        public void ASizeSaysItsPercentageFirst()
        {
            WeaponDesignState after = Sword(state =>
            {
                state.Pieces[0] = new DesignPiece("Blade", "simple_warsword", "Simple Warsword Blade, tier 1", 101);
                SetNumbers(state, "Weight: =1.26", "Weapon Reach: =102");
            });

            Assert.Equal(
                "101 percent. Weight 1.26, plus 0.01. Weapon Reach 102, plus 1.", WeaponDesignLine.Change(Sword(), after, "Blade"));
        }

        /// <summary>The game puts a new piece back to its normal size, which the player set by hand for the one before.</summary>
        [Fact]
        public void ASizeThatANewPieceLoses_IsSaidAfterThePiece()
        {
            WeaponDesignState before = Sword(state =>
                state.Pieces[0] = new DesignPiece("Blade", "simple_warsword", "Simple Warsword Blade, tier 1", 105));
            WeaponDesignState after = Sword(state =>
                state.Pieces[0] = new DesignPiece("Blade", "tournament_flat", "Tournament Flat Blade, tier 1"));

            Assert.Equal(
                "Tournament Flat Blade, tier 1. Blade size 100 percent.", WeaponDesignLine.Change(before, after, "Blade"));
        }

        /// <summary>The card "None" has no slider, so it has no size to say, whatever the piece before it was set to.</summary>
        [Fact]
        public void AnEmptyPlace_HasNoSize()
        {
            WeaponDesignState With(DesignPiece guard) => Sword(state => state.Pieces[1] = guard);
            WeaponDesignState small = With(new DesignPiece("Guard", "ridged", "Ridged Northern Guard, tier 1", 94));
            WeaponDesignState none = With(new DesignPiece("Guard", "none", "None", size: null));

            Assert.Equal("None.", WeaponDesignLine.Change(small, none, "Guard"));
            Assert.Equal("Ridged Northern Guard, tier 1. Guard size 94 percent.", WeaponDesignLine.Change(none, small, "Guard"));
            Assert.Equal("Ridged Northern Guard, tier 1.", WeaponDesignLine.Change(none, Sword(), "Guard"));
            none.WeaponType = "Dagger";
            Assert.Contains("Guard: None. Weight", WeaponDesignLine.Change(Sword(), none, null));
        }

        /// <summary>Randomize, Undo, Redo and the history change several pieces: each is named with its kind.</summary>
        [Fact]
        public void SeveralChangedPiecesAreNamedWithTheirKind()
        {
            WeaponDesignState after = WithTournamentBlade();
            after.Pieces[1] = new DesignPiece("Guard", "disc", "Disc Guard, tier 2", 94);
            after.Numbers.Clear();
            SetNumbers(after, SwordNumbers);

            Assert.Equal(
                "Blade: Tournament Flat Blade, tier 1. Guard: Disc Guard, tier 2. Guard size 94 percent.",
                WeaponDesignLine.Change(Sword(), after, null));
        }

        [Fact]
        public void NumbersThatComeAndGo_FlagsAndTheUsageAreSaid()
        {
            WeaponDesignState after = Sword(state =>
            {
                state.Usage = "Two Handed";
                state.Numbers.RemoveAll(number => number.Label != "Weight");
                SetNumbers(state, "Swing Blunt Damage: =12");
                state.Flags.Clear();
                state.Flags.AddRange(new[] { "One Handed", "Can Knockdown" });
                state.Difficulty = DesignNumber.Parse("Difficulty: 75");
            });

            Assert.Equal(
                "Two Handed, selected. Swing Blunt Damage 12, new. Weapon Reach, gone. Thrust Speed, gone. Swing Speed, gone. "
                + "Thrust Pierce Damage, gone. Swing Cut Damage, gone. Handling, gone. Can Knockdown, new. Civillian, gone. "
                + "Difficulty 75, plus 25.",
                WeaponDesignLine.Change(Sword(), after, "Handle"));
        }

        /// <summary>With an order, a number that changed says whether the client's is met, as its color does.</summary>
        [Fact]
        public void WithAnOrder_AChangedNumberSaysWhetherItIsMet()
        {
            WeaponDesignState before = Sword(state => state.Numbers[3] = new DesignNumber("Swing Speed: ", "94", "100", isMet: false));
            WeaponDesignState after = Sword(state =>
            {
                state.Numbers[3] = new DesignNumber("Swing Speed: ", "100", "100", isMet: true);
                state.Warning = "Weapon should have Swing Cut Damage";
            });

            Assert.Equal(
                "Swing Speed 100, plus 6, met. Weapon should have Swing Cut Damage.", WeaponDesignLine.Change(before, after, "Blade"));
        }

        [Fact]
        public void TheForgeGoingOffOrOnIsSaidWithTheGamesReason()
        {
            WeaponDesignState off = Sword(state => state.ForgeOff = Locked);
            WeaponDesignState otherwise = Sword(state => state.ForgeOff = "Forge, disabled: You don't have all required materials!");

            Assert.Equal(Locked, WeaponDesignLine.Change(Sword(), off, null));
            Assert.Equal("Forge, disabled: You don't have all required materials!", WeaponDesignLine.Change(off, otherwise, null));
            Assert.Equal("Nothing changed.", WeaponDesignLine.Change(off, off, null));
            Assert.Equal("Forge, enabled.", WeaponDesignLine.Change(off, Sword(), null));
        }

        /// <summary>
        /// Round 132: a line that ends in the game's reason keeps the game's own mark at its end,
        /// as it keeps a period or an exclamation mark, and gets no period after it. The game's
        /// Chinese ends one reason in its own full stop and writes the exclamation mark wide.
        /// </summary>
        [Theory]
        [InlineData(PiecesLocked + FullStop)]
        [InlineData(MaterialsMissing + ExclamationMark)]
        public void TheForgeGoingOffInChinese_EndsInTheGamesOwnMark(string reason)
        {
            string forgeOff = Forge + ", disabled: " + reason;
            WeaponDesignState off = Sword(state =>
            {
                state.ForgeLabel = Forge;
                state.ForgeOff = forgeOff;
            });

            Assert.Equal(forgeOff, WeaponDesignLine.Change(Sword(state => state.ForgeLabel = Forge), off, null));
        }

        /// <summary>Whether it can be forged at all is heard before the numbers, which a player who steps on cuts off.</summary>
        [Fact]
        public void WhatAPieceDoesToTheForge_ComesRightBehindIt()
        {
            WeaponDesignState after = WithTournamentBlade();
            after.ForgeOff = Locked;

            Assert.StartsWith(
                "Tournament Flat Blade, tier 1. " + Locked + " Weight 1.15, minus 0.10.", WeaponDesignLine.Change(Sword(), after, "Blade"));
        }

        /// <summary>A design that is heard as a whole: there is nothing to compare, so a button that is off is always said.</summary>
        [Fact]
        public void AWholeDesign_AndF1_SayThatItCannotBeForged()
        {
            WeaponDesignState axe = Sword(state =>
            {
                state.WeaponType = "One Handed Axe";
                state.ForgeOff = Locked;
            });

            WeaponDesignState sword = Sword(state => state.ForgeOff = Locked);

            Assert.EndsWith("Difficulty 50, Smithing 35. " + Locked, WeaponDesignLine.Change(sword, axe, null));
            Assert.EndsWith("Difficulty 50, Smithing 35. " + Locked, WeaponDesignLine.AllNumbers(axe));
        }

        [Fact]
        public void WithoutAChangeItSaysSo()
        {
            Assert.Equal("Nothing changed.", WeaponDesignLine.Change(Sword(), Sword(), null));
        }

        [Fact]
        public void F1ReadsTheWeaponAndAllItsNumbers()
        {
            Assert.Equal(
                "One Handed Sword, One Handed. Weight 1.25, Weapon Reach 101, Thrust Speed 93, Swing Speed 94, "
                + "Thrust Pierce Damage 36, Swing Cut Damage 50, Handling 96. Difficulty 50, Smithing 35.",
                WeaponDesignLine.AllNumbers(Sword()));
        }

        [Fact]
        public void F1SaysWhatAnOrderWantsBesideEachNumber()
        {
            WeaponDesignState order = Sword(state =>
            {
                state.Numbers.Clear();
                state.Numbers.Add(new DesignNumber("Weight: ", "1.25", "1.40", isMet: true));
                state.Numbers.Add(new DesignNumber("Swing Speed: ", "94", "100", isMet: false));
                state.OrderDifficulty = DesignNumber.Parse("Order Difficulty: 80");
                state.Warning = "Weapon should have Swing Cut Damage";
            });

            Assert.Equal(
                "One Handed Sword, One Handed. Weight 1.25 of 1.40, met, Swing Speed 94 of 100, not met. "
                + "Difficulty 50, Order Difficulty 80, Smithing 35. Weapon should have Swing Cut Damage.",
                WeaponDesignLine.AllNumbers(order));
        }

        /// <summary>The game's Chinese and Japanese write "Difficulty: 50" with a wide colon and no space.</summary>
        [Theory]
        [InlineData("Difficulty: 50", "Difficulty")]
        [InlineData("\u96E3\u6613\u5EA6\uFF1A50", "\u96E3\u6613\u5EA6")]
        public void ALabelAndItsNumberInOneText_AreTakenApart(string text, string label)
        {
            DesignNumber number = DesignNumber.Parse(text)!;

            Assert.Equal((label, "50"), (number.Label, number.Value));
        }

        /// <summary>A new weapon type throws the old design away, so there is nothing to compare: the whole design is read.</summary>
        [Fact]
        public void AnotherWeaponTypeReadsTheWholeDesign()
        {
            WeaponDesignState axe = Sword(state =>
            {
                state.WeaponType = "One Handed Axe";
                state.Pieces[0] = new DesignPiece("Blade", "axe_head", "Common Wrought Iron Axe Head, tier 1");
                state.Pieces[1] = new DesignPiece("Handle", "gnarled", "Short Gnarled Handle, tier 1");
                state.Numbers.Clear();
                SetNumbers(state, "Weight: =1.05", "Handling: =95");
            });

            Assert.Equal(
                "One Handed Axe, One Handed. Blade: Common Wrought Iron Axe Head, tier 1. Handle: Short Gnarled Handle, tier 1. "
                + "Weight 1.05, Handling 95. Difficulty 50, Smithing 35.",
                WeaponDesignLine.Change(Sword(), axe, null));
        }

        /// <summary>The game writes a number with two decimals under ten, one under a hundred, and none when it is whole.</summary>
        [Theory]
        [InlineData("1.30", "1", "minus 0.30")]
        [InlineData("9.95", "10.2", "plus 0.25")]
        [InlineData("1,25", "1,15", "minus 0.10")]
        [InlineData("91", "101", "plus 10")]
        public void TheDifferenceKeepsTheLongerDecimals(string before, string after, string difference)
        {
            WeaponDesignState From(string value) => Sword(state => SetNumbers(state, "Weight: =" + value));

            Assert.Equal($"Weight {after}, {difference}.", WeaponDesignLine.Change(From(before), From(after), null));
        }
    }
}
