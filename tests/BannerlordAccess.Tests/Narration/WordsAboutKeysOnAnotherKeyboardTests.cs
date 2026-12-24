using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Services;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The mod's words about keys that no player can change, on a keyboard that is not a US one
    /// (round 164): a screen's hint, an option's explanation and a refusal say each key as that
    /// keyboard has it, as the Controls tab does.
    /// </summary>
    [Collection(PlayersKeyboardCollection.Name)]
    public sealed class WordsAboutKeysOnAnotherKeyboardTests : IDisposable
    {
        private readonly PlayersKeyboard _keyboard = new PlayersKeyboard(FakeKeyboardLayout.German());
        private readonly ScreenDescriptorRegistry _screens = new ScreenDescriptorRegistry();

        public WordsAboutKeysOnAnotherKeyboardTests() => KnownScreens.RegisterAll(_screens);

        public void Dispose() => _keyboard.Dispose();

        [Fact]
        public void AScreensHint_NamesItsKeysAsTheKeyboardHasThemNow()
        {
            string Hint() => _screens.Find("TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.EncyclopediaHomeVM")!.AttachHint!;

            Assert.Equal("Up and down browse categories, Enter or Right opens one. Left goes back a page, minus searches, Escape closes.", Hint());

            _keyboard.Layout = FakeKeyboardLayout.French();
            Assert.Equal("Up and down browse categories, Enter or Right opens one. Left goes back a page, exclamation mark searches, Escape closes.", Hint());
        }

        /// <summary>A hint that a screen works out as it opens, and one in parts, name a key by its place as a fixed one does: whoever writes one needs no call for it.</summary>
        [Fact]
        public void AHintThatAScreenWorksOut_NamesItsKeysSoByItself()
        {
            var log = new LogService(new FakeLogSink());
            ScreenDescriptor Screen(string? hint) => new ScreenDescriptor("A screen")
            {
                DynamicAttachHint = (viewModel, _) => hint,
                AttachHintParts = (viewModel, _) => new[] { "Up and down browse.", "{Slash} opens the panel." },
            };

            Assert.Equal("Your gold: 5. Minus reads details, Ctrl and minus more.", Screen("Your gold: 5. {Slash} reads details, Ctrl and {Slash} more.").DynamicAttachHint!(this, log));
            Assert.Null(Screen(null).DynamicAttachHint!(this, log));
            Assert.Equal(new[] { "Up and down browse.", "Minus opens the panel." }, Screen(null).AttachHintParts!(this, log));
        }

        [Fact]
        public void AKeyThatBeginsASentence_HasACapital()
        {
            _keyboard.Layout = FakeKeyboardLayout.French();

            Assert.EndsWith(
                "Colon reads more. Every change holds at once; Escape closes.",
                _screens.Find("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TownManagement.TownManagementVM")!.AttachHint);
        }

        [Fact]
        public void AnOptionsExplanation_AndAPanelsWayBack_SayTheKeysSo()
        {
            Assert.StartsWith("Alt plus circumflex opens a console of the mod's own", ModOptions.SpeakingConsole.Explanation);
            Assert.Equal("Minus returns to the menu.", MenuHint.FromThePanel(null));
            Assert.Equal("Minus opens the notices.", MenuHint.FromThePanel("notices"));
        }

        /// <summary>A letter's key has another letter on a Dvorak keyboard, also one that is the game's.</summary>
        [Fact]
        public void ALettersKey_IsSaidByTheLetterThatIsOnIt()
        {
            _keyboard.Layout = FakeKeyboardLayout.Dvorak();

            Assert.Equal("You are sitting. U stands you up.", SeatedMoveNotice.Line);
            Assert.Equal("Talk or Remove: choose with Left and Right, then G does it.", HeroCardWords.ChooseFirst(new[] { "Talk", "Remove" }));
            Assert.Equal("Up and Down browse. Space opens a notice, G puts it away. Escape closes.", MapNoticeWords.Hint(2));
            Assert.Equal("Slaughter 5. This cannot be undone. Shift plus G again does it.", SlaughterWords.Ask(null, 5, "Shift plus {U}"));
        }

        [Fact]
        public void TheControlsTabsOwnKeys_AreNamedSoToo()
        {
            _keyboard.Layout = FakeKeyboardLayout.French();
            var tab = new ControlsTab(new KeyBindings(KeyActions.All), new KeyModes(), new FakeInputSource(), new FakeScreenReader(), new LogService(new FakeLogSink()));

            Assert.Contains("Backspace puts the default back. Colon explains the key.", tab.Hint);
        }

        /// <summary>No fixed hint leaves a name in its braces, on any keyboard.</summary>
        [Fact]
        public void NoHintKeepsAKeysPlace()
        {
            string[] hints = _screens.RegisteredTypeNames.Select(name => _screens.Find(name)!.AttachHint).Where(hint => hint != null).ToArray()!;

            Assert.True(hints.Length > 20, $"Only {hints.Length} screens have a hint.");
            Assert.DoesNotContain(hints, hint => hint.Contains("{"));
        }
    }
}
