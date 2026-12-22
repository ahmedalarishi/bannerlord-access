using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>What counts as an amount that the player types (round 158): digits alone, however many.</summary>
    public class TypedAmountTests
    {
        [Theory]
        [InlineData("5")]
        [InlineData("43125")]
        [InlineData("007")]
        [InlineData("0")]
        [InlineData("99999999999999999999")]
        public void DigitsAreAnAmount(string typed)
        {
            Assert.Null(TypedAmount.Refusal(typed));
        }

        /// <summary>The box opens empty, and an empty one may be confirmed: nothing changes then.</summary>
        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void AnEmptyBoxIsNoMistake_AndNoAmount(string? typed)
        {
            Assert.Null(TypedAmount.Refusal(typed));
            Assert.Null(TypedAmount.Read(typed));
        }

        [Theory]
        [InlineData("5a")]
        [InlineData("a")]
        [InlineData(" ")]
        [InlineData("5 ")]
        [InlineData("1,500")]
        [InlineData("1.500")]
        [InlineData("-5")]
        [InlineData("+5")]
        [InlineData("\u0665")] // a digit of the Arabic script, which the number is not read from
        public void AnythingElseIsRefused_AndGivesNoAmount(string typed)
        {
            Assert.Equal("Digits only.", TypedAmount.Refusal(typed));
            Assert.Null(TypedAmount.Read(typed));
        }

        [Theory]
        [InlineData("5", 5)]
        [InlineData("43125", 43125)]
        [InlineData("007", 7)]
        [InlineData("0", 0)]
        [InlineData("2147483647", int.MaxValue)]
        public void TheAmountIsTheNumber(string typed, int amount)
        {
            Assert.Equal(amount, TypedAmount.Read(typed));
        }

        /// <summary>A number too long to hold is more than there is of anything, and not a mistake.</summary>
        [Theory]
        [InlineData("2147483648")]
        [InlineData("99999999999999999999")]
        public void ANumberTooLongToHold_IsTheMostThatCanBeHeld(string typed)
        {
            Assert.Equal(int.MaxValue, TypedAmount.Read(typed));
        }
    }
}
