using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Text-input popups (family name, save name): the game's field updates its
    /// InputText property per keystroke, the routing layer reports the change, and the
    /// coordinator echoes what was typed at Interrupt priority. The game's reason against a
    /// text (a HintViewModel whose HintText is a public FIELD holding a TextObject) is
    /// spoken once when it appears. Two things come a frame late in the game, and round 122
    /// keeps to its order: the letter of the key that opened the popup, and that reason.
    /// </summary>
    public class NarrationCoordinatorTextEchoTests
    {
        private sealed class FakeHintHolder
        {
            // A public FIELD, like the game's HintViewModel.HintText.
            public object HintText = new FakeTextObject(string.Empty);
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

        /// <summary>The popup is up, and the frame in which it came up is over.</summary>
        private NarrationCoordinator Open(FakeTextPopup popup)
        {
            RegisterTextPopup();
            NarrationCoordinator coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TextQueryPopup", popup);
            coordinator.Tick();
            return coordinator;
        }

        /// <summary>A key in the game's order: the text, the change that tells of it, then the rule about names.</summary>
        private static void Type(NarrationCoordinator coordinator, FakeTextPopup popup, string text, string reason = "")
        {
            popup.InputText = text;
            coordinator.OnViewModelPropertyChanged(popup, "InputText");
            popup.DoneButtonDisabledReasonHint.HintText = new FakeTextObject(reason);
        }

        private string[] SaidSince(int before) => _screenReader.Announced.Skip(before).Select(said => said.Text).ToArray();

        /// <summary>
        /// The field takes the keyboard while the popup loads, and the letter of the very
        /// key that opened it arrives after that (seen in round 41 with the encyclopedia's
        /// search). A name dialog opened with Space began with a space, which its rule
        /// refuses. The letter goes in the next frame: while the field is still putting it
        /// in, it counts its cursor from it.
        /// </summary>
        [Fact]
        public void TheKeyThatOpenedThePopup_LeavesNoLetterInTheField()
        {
            RegisterTextPopup();
            var popup = new FakeTextPopup { InputText = "Sara" };
            NarrationCoordinator coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TextQueryPopup", popup);
            int before = _screenReader.Announced.Count;

            Type(coordinator, popup, "Sara ", reason: "Name cannot end with a white space.");
            Assert.Equal("Sara ", popup.InputText);
            coordinator.Tick();
            coordinator.OnViewModelPropertyChanged(popup, "InputText");
            coordinator.Tick();

            Assert.Equal("Sara", popup.InputText);
            Assert.Empty(SaidSince(before));
            Type(coordinator, popup, "Sara ");
            coordinator.Tick();
            Assert.Equal("Sara ", popup.InputText);
            Assert.Equal(new[] { "space" }, SaidSince(before));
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
            var popup = new FakeTextPopup();

            Type(Open(popup), popup, "DefaultA");

            var announcement = _screenReader.Announced.Last();
            Assert.Equal("A", announcement.Text);
            Assert.Equal(AnnouncementPriority.Interrupt, announcement.Priority);
        }

        [Fact]
        public void EchoDiffsFromTheSeededInitialText_NotFromEmpty()
        {
            // The field arrives pre-filled (the current clan name); the first keystroke
            // must echo one character, not replay the whole default.
            var popup = new FakeTextPopup { InputText = "Default" };

            Type(Open(popup), popup, "Defaults");

            Assert.Equal("s", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void RepeatedCharacters_EchoEveryKeystroke()
        {
            var popup = new FakeTextPopup { InputText = "S" };
            NarrationCoordinator coordinator = Open(popup);
            int before = _screenReader.Announced.Count;

            Type(coordinator, popup, "Sa");
            Type(coordinator, popup, "Saa");

            Assert.Equal(new[] { "a", "a" }, SaidSince(before));
        }

        [Fact]
        public void Backspace_AnnouncesTheDeletion()
        {
            var popup = new FakeTextPopup { InputText = "Sara" };

            Type(Open(popup), popup, "Sar");

            Assert.Equal("a deleted.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void ObfuscatedField_StaysSilentOnTyping()
        {
            var popup = new FakeTextPopup { InputText = "", IsInputObfuscated = true };
            NarrationCoordinator coordinator = Open(popup);
            int before = _screenReader.Announced.Count;

            Type(coordinator, popup, "p", reason: "Too short.");
            Assert.Empty(SaidSince(before));
            coordinator.Tick();
            Assert.Equal(new[] { "Too short." }, SaidSince(before));
        }

        /// <summary>
        /// The game tells of the new text before it runs its rule about it, so a reason read
        /// with the letter was the one for the text before. The letter is heard at once, and
        /// the reason behind it in the next frame, once.
        /// </summary>
        [Fact]
        public void TheGamesReason_IsSaidOnce_BehindTheLetterThatBroughtIt()
        {
            const string reason = "Name contains invalid characters.";
            var popup = new FakeTextPopup { InputText = "Sara" };
            NarrationCoordinator coordinator = Open(popup);
            int before = _screenReader.Announced.Count;

            Type(coordinator, popup, "Sara!", reason);
            Assert.Equal(new[] { "exclamation mark" }, SaidSince(before));
            coordinator.Tick();
            Assert.Equal(new[] { "exclamation mark", reason }, SaidSince(before));
            Assert.Equal(AnnouncementPriority.High, _screenReader.Announced.Last().Priority);

            Type(coordinator, popup, "Sara!!", reason);
            coordinator.Tick();
            Type(coordinator, popup, "Sara!");
            coordinator.Tick();
            Assert.Equal(new[] { "exclamation mark", reason, "exclamation mark", "exclamation mark deleted." }, SaidSince(before));

            Type(coordinator, popup, "Sara!!", reason);
            coordinator.Tick();
            Assert.Equal(reason, _screenReader.Announced.Last().Text);
        }

        /// <summary>
        /// An empty field is refused before anything is typed, and the one popup the game
        /// uses for all its questions can still hold the reason of the last one. The first
        /// letter brings the first reason.
        /// </summary>
        [Fact]
        public void AReasonFromBeforeTheFirstLetter_IsNotTakenAsHeard()
        {
            const string reason = "Item name should be between 3 and 50 characters.";
            var popup = new FakeTextPopup { InputText = string.Empty };
            popup.DoneButtonDisabledReasonHint.HintText = new FakeTextObject(reason);
            NarrationCoordinator coordinator = Open(popup);
            int before = _screenReader.Announced.Count;

            coordinator.Tick();
            Assert.Empty(SaidSince(before));
            Type(coordinator, popup, "O", reason);
            coordinator.Tick();

            Assert.Equal(new[] { "O", reason }, SaidSince(before));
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
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Notice")
            {
                AnnounceProperties = new[] { "NoticeContentText" },
            });
            var popup = new FakeTextPopup();
            NarrationCoordinator coordinator = Open(popup);
            coordinator.OnMovieLoaded("Popup", new FakeNoticeViewModel());
            int before = _screenReader.Announced.Count;

            Type(coordinator, popup, "DefaultX");

            Assert.Empty(SaidSince(before));
        }

        [Fact]
        public void OtherPropertyChanges_DoNotEcho()
        {
            var popup = new FakeTextPopup();
            NarrationCoordinator coordinator = Open(popup);
            int before = _screenReader.Announced.Count;

            popup.TitleText = "Something else";
            coordinator.OnViewModelPropertyChanged(popup, "TitleText");

            Assert.Equal(before, _screenReader.Announced.Count);
        }
    }
}
