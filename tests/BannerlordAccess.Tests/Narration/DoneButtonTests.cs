using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What the game's Done button has to say while it is grey (round 147, the owner's choice):
    /// the reason the game keeps in the button's tooltip, where a blind player cannot rest the
    /// pointer. A button the game gives no reason for is said as it stands there.
    /// </summary>
    public class DoneButtonTests : ScreenBuilderTests
    {
        private sealed class FakeScreen
        {
            public bool IsDoneEnabled { get; set; }

            public bool IsDoneDisabled => !IsDoneEnabled;

            public bool IsAnyPopUpOpen { get; set; }

            public string DoneText => "Done";

            public FakeHint DoneHint { get; } = new FakeHint("You don't have enough money.");

            public string ChooseText { get; set; } = "Choose a Talent";

            public FakeScreen? Inner { get; set; }
        }

        private readonly FakeScreen _screen = new FakeScreen();

        [Fact]
        public void WhileItIsGrey_TheGamesReasonIsSaid()
        {
            var done = new DoneButton { EnabledProperty = "IsDoneEnabled" };

            Assert.Equal("You don't have enough money.", done.Refusal(_screen, Log));
            Assert.Equal("Enter confirms. You don't have enough money.", done.HintWithReason("Enter confirms.", _screen, Log));
        }

        [Fact]
        public void WhileItCanBePressed_NothingIsSaid()
        {
            var done = new DoneButton { EnabledProperty = "IsDoneEnabled" };
            _screen.IsDoneEnabled = true;

            Assert.Null(done.Refusal(_screen, Log));
            Assert.Equal("Enter confirms.", done.HintWithReason("Enter confirms.", _screen, Log));
        }

        /// <summary>The party screen has the flag the other way round.</summary>
        [Fact]
        public void AFlagThatSaysItIsGrey_ServesTheSame()
        {
            var done = new DoneButton { DisabledProperty = "IsDoneDisabled" };

            Assert.Equal("You don't have enough money.", done.Refusal(_screen, Log));
            _screen.IsDoneEnabled = true;
            Assert.Null(done.Refusal(_screen, Log));
        }

        [Fact]
        public void WithoutAReasonOfTheGames_TheButtonIsSaidAsItStands()
        {
            var done = new DoneButton { EnabledProperty = "IsDoneEnabled" };
            _screen.DoneHint.HintText = string.Empty;

            Assert.Equal("Done, disabled", done.Refusal(_screen, Log));
            Assert.Equal("Enter confirms.", done.HintWithReason("Enter confirms.", _screen, Log));
        }

        /// <summary>Round 164: most of the game's buttons have no tooltip at all, and none is looked for then.</summary>
        [Fact]
        public void AButtonWithoutATooltip_IsSaidAsItStands()
        {
            var done = new DoneButton { EnabledProperty = "IsDoneEnabled", HintProperty = null };

            Assert.Equal("Done, disabled", done.Refusal(_screen, Log));
            Assert.Equal("Enter confirms.", done.HintWithReason("Enter confirms.", _screen, Log));
        }

        /// <summary>Round 164: where a row of the screen's says in the mod's words what to do first, Enter says it too, behind the button. The game's own reason goes before it.</summary>
        [Fact]
        public void WhereTheGameHasNoReason_TheModsOwnFollowsTheButton()
        {
            var done = new DoneButton { EnabledProperty = "IsDoneEnabled", OwnReason = "Choose a formation first" };

            Assert.Equal("You don't have enough money.", done.Refusal(_screen, Log));
            _screen.DoneHint.HintText = string.Empty;
            Assert.Equal("Done, disabled: Choose a formation first", done.Refusal(_screen, Log));
        }

        /// <summary>Round 160: a child's education asks for a choice on the screen itself, and its button has no tooltip.</summary>
        [Fact]
        public void AReasonThatStandsOnTheScreen_IsSaidInPlaceOfATooltips()
        {
            var done = new DoneButton { EnabledProperty = "IsDoneEnabled", ReasonProperty = "ChooseText" };

            Assert.Equal("Choose a Talent", done.Refusal(_screen, Log));
            _screen.ChooseText = string.Empty;
            Assert.Equal("Done, disabled", done.Refusal(_screen, Log));
            _screen.IsDoneEnabled = true;
            Assert.Null(done.Refusal(_screen, Log));
        }

        /// <summary>While one of the game's popups lies over the screen, Enter closes the popup and has nothing to do with Done.</summary>
        [Fact]
        public void WhileAPopupCoversTheScreen_EnterIsThePopups()
        {
            var done = new DoneButton { EnabledProperty = "IsDoneEnabled", CoveredProperty = "IsAnyPopUpOpen" };
            _screen.IsAnyPopUpOpen = true;

            Assert.Null(done.Refusal(_screen, Log));
            _screen.IsAnyPopUpOpen = false;
            Assert.Equal("You don't have enough money.", done.Refusal(_screen, Log));
        }

        /// <summary>A part of the screen that is not there has no button, grey or not.</summary>
        [Fact]
        public void WhereThePartWithTheButtonIsNotThere_NothingIsClaimed()
        {
            var done = new DoneButton
            {
                EnabledProperty = "Inner.IsDoneEnabled", HintProperty = "Inner.DoneHint", TextProperty = "Inner.DoneText",
            };

            Assert.Null(done.Refusal(_screen, Log));
            _screen.Inner = new FakeScreen();
            Assert.Equal("You don't have enough money.", done.Refusal(_screen, Log));
        }
    }
}
