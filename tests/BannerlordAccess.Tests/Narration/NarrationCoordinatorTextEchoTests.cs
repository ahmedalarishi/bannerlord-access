using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Text-input popups (family name, save name): the game's field updates its
    /// InputText property per keystroke, the routing layer reports the change, and the
    /// coordinator echoes what was typed at Interrupt priority. The validator's failure
    /// reason (a HintViewModel whose HintText is a public FIELD holding a TextObject)
    /// is spoken once when it appears — mirrored here by the fake's shapes.
    /// </summary>
    public class NarrationCoordinatorTextEchoTests
    {
        private sealed class FakeTextValue
        {
            private readonly string _value;

            public FakeTextValue(string value)
            {
                _value = value;
            }

            public override string ToString() => _value;
        }

        private sealed class FakeHintHolder
        {
            // A public FIELD, like the game's HintViewModel.HintText.
            public object HintText = new FakeTextValue(string.Empty);
        }

        private sealed class FakeTextPopup
        {
            public string TitleText { get; set; } = "Select your family name: ";

            public string PopUpLabel { get; set; } = string.Empty;

            public string InputText { get; set; } = "Default";

            public bool IsInputObfuscated { get; set; }

            public FakeHintHolder DoneButtonDisabledReasonHint { get; } = new FakeHintHolder();
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator CreateCoordinator()
        {
            return new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
        }

        private void RegisterTextPopup()
        {
            _registry.Register(typeof(FakeTextPopup).FullName!, new ScreenDescriptor("Dialog")
            {
                AnnounceProperties = new[] { "TitleText", "PopUpLabel", "InputText" },
                AttachHint = "Type to edit.",
                TextEchoProperty = "InputText",
                TextEchoObfuscatedProperty = "IsInputObfuscated",
                TextEchoValidationProperty = "DoneButtonDisabledReasonHint.HintText",
            });
        }

        [Fact]
        public void Attach_AnnouncesTheCurrentText()
        {
            RegisterTextPopup();
            var popup = new FakeTextPopup();
            CreateCoordinator().OnMovieLoaded("TextQueryPopup", popup);

            Assert.Equal(
                "Dialog. Select your family name: Default. Type to edit.",
                _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void TypingACharacter_EchoesItAtInterruptPriority()
        {
            RegisterTextPopup();
            var popup = new FakeTextPopup();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TextQueryPopup", popup);

            popup.InputText = "DefaultA";
            coordinator.OnViewModelPropertyChanged(popup, "InputText");

            var announcement = _screenReader.Announced.Last();
            Assert.Equal("A", announcement.Text);
            Assert.Equal(AnnouncementPriority.Interrupt, announcement.Priority);
        }

        [Fact]
        public void EchoDiffsFromTheSeededInitialText_NotFromEmpty()
        {
            // The field arrives pre-filled (the current clan name); the first keystroke
            // must echo one character, not replay the whole default.
            RegisterTextPopup();
            var popup = new FakeTextPopup { InputText = "Default" };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TextQueryPopup", popup);

            popup.InputText = "Defaults";
            coordinator.OnViewModelPropertyChanged(popup, "InputText");

            Assert.Equal("s", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void RepeatedCharacters_EchoEveryKeystroke()
        {
            RegisterTextPopup();
            var popup = new FakeTextPopup { InputText = "S" };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TextQueryPopup", popup);
            int before = _screenReader.Announced.Count;

            popup.InputText = "Sa";
            coordinator.OnViewModelPropertyChanged(popup, "InputText");
            popup.InputText = "Saa";
            coordinator.OnViewModelPropertyChanged(popup, "InputText");

            Assert.Equal(before + 2, _screenReader.Announced.Count);
            Assert.Equal("a", _screenReader.Announced[_screenReader.Announced.Count - 2].Text);
            Assert.Equal("a", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void Backspace_AnnouncesTheDeletion()
        {
            RegisterTextPopup();
            var popup = new FakeTextPopup { InputText = "Sara" };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TextQueryPopup", popup);

            popup.InputText = "Sar";
            coordinator.OnViewModelPropertyChanged(popup, "InputText");

            Assert.Equal("a deleted.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void ObfuscatedField_StaysSilentOnTyping()
        {
            RegisterTextPopup();
            var popup = new FakeTextPopup { InputText = "", IsInputObfuscated = true };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TextQueryPopup", popup);
            int before = _screenReader.Announced.Count;

            popup.InputText = "p";
            coordinator.OnViewModelPropertyChanged(popup, "InputText");

            Assert.Equal(before, _screenReader.Announced.Count);
        }

        [Fact]
        public void ValidationReason_IsAppendedOnceWhenItAppears()
        {
            RegisterTextPopup();
            var popup = new FakeTextPopup { InputText = "Sara" };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TextQueryPopup", popup);

            popup.InputText = "Sara!";
            popup.DoneButtonDisabledReasonHint.HintText = new FakeTextValue("Name contains invalid characters.");
            coordinator.OnViewModelPropertyChanged(popup, "InputText");
            // The echo ends in terminal punctuation, so the part joiner uses a space.
            Assert.Equal("! Name contains invalid characters.", _screenReader.Announced.Last().Text);

            // The reason is unchanged on the next keystroke: only the character speaks.
            popup.InputText = "Sara!!";
            coordinator.OnViewModelPropertyChanged(popup, "InputText");
            Assert.Equal("!", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void WantsPropertyChanges_TrueForEchoOnlyDescriptors()
        {
            RegisterTextPopup();
            Assert.True(CreateCoordinator().WantsPropertyChanges(new FakeTextPopup()));
        }

        [Fact]
        public void BuriedTextField_DoesNotEcho()
        {
            RegisterTextPopup();
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Notice")
            {
                AnnounceProperties = new[] { "NoticeContentText" },
            });
            var popup = new FakeTextPopup();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TextQueryPopup", popup);
            coordinator.OnMovieLoaded("Popup", new FakeNoticeViewModel());
            int before = _screenReader.Announced.Count;

            popup.InputText = "DefaultX";
            coordinator.OnViewModelPropertyChanged(popup, "InputText");

            Assert.Equal(before, _screenReader.Announced.Count);
        }

        [Fact]
        public void OtherPropertyChanges_DoNotEcho()
        {
            RegisterTextPopup();
            var popup = new FakeTextPopup();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TextQueryPopup", popup);
            int before = _screenReader.Announced.Count;

            popup.TitleText = "Something else";
            coordinator.OnViewModelPropertyChanged(popup, "TitleText");

            Assert.Equal(before, _screenReader.Announced.Count);
        }
    }
}
