using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The keys of a dialog of the game's, named by its buttons: only those it shows. The real
    /// registration runs here, over a fake of the dialog.
    /// </summary>
    public class DialogButtonsTests : ScreenBuilderTests
    {
        private const string DialogType = "TaleWorlds.MountAndBlade.ViewModelCollection.Inquiries.PopUpBaseVM";

        [StandsFor(DialogType)]
        private sealed class FakeDialog
        {
            public bool IsButtonOkShown { get; set; }

            public bool IsButtonCancelShown { get; set; }

            public string? ButtonOkLabel { get; set; }

            public string? ButtonCancelLabel { get; set; }
        }

        private string? Keys(string? ok, string? cancel)
        {
            var screens = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(screens);
            return screens.Find(DialogType)!.DynamicAttachHint!(
                new FakeDialog
                {
                    IsButtonOkShown = ok != null,
                    ButtonOkLabel = ok,
                    IsButtonCancelShown = cancel != null,
                    ButtonCancelLabel = cancel,
                },
                Log);
        }

        [Theory]
        [InlineData("Yes", "No", "Press Enter for Yes, or Escape for No.")]
        [InlineData("Continue", null, "Press Enter for Continue.")]
        [InlineData(null, "Back", "Press Escape for Back.")]
        [InlineData("", "", "Press Enter for confirm, or Escape for cancel.")]
        [InlineData(null, null, null)]
        // Round 149, from a log: "Press Enter for Let's go..".
        [InlineData("Let's go.", null, "Press Enter for Let's go.")]
        [InlineData("Fight.", "Not now.", "Press Enter for Fight, or Escape for Not now.")]
        public void The_keys_are_named_by_the_buttons_that_are_shown(string? ok, string? cancel, string? said)
        {
            Assert.Equal(said, Keys(ok, cancel));
        }
    }
}
