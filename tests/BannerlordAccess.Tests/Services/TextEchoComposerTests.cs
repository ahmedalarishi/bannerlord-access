using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Typed-text echo for game text fields (family name, save name). The game's text
    /// popup updates its InputText property per keystroke; the composer turns the
    /// old/new pair into what a screen reader user expects to hear: the typed
    /// character, the deleted character, or the pasted text — never the whole field.
    /// </summary>
    public class TextEchoComposerTests
    {
        [Theory]
        [InlineData("Sar", "Sara", "a")]
        [InlineData("", "S", "S")]
        [InlineData("Sara", "Sara ", "space")]
        [InlineData("Sara", "Sara.", ".")]
        [InlineData("Sara", "Sara,", ",")]
        [InlineData("O", "O'", "'")]
        [InlineData("Al", "Al-", "-")]
        [InlineData("A", "A_", "_")]
        [InlineData("", "\\", "\\")]
        [InlineData("a", "a:", ":")]
        [InlineData("1", "1/", "/")]
        [InlineData("Why", "Why?", "?")]
        public void TypedCharacterAtTheEnd_SpeaksTheCharacter(string oldText, string newText, string expected)
        {
            Assert.Equal(expected, TextEchoComposer.ComposeChange(oldText, newText, isObfuscated: false));
        }

        [Fact]
        public void RepeatedCharacter_IsStillEchoed()
        {
            Assert.Equal("a", TextEchoComposer.ComposeChange("Sa", "Saa", isObfuscated: false));
        }

        [Fact]
        public void MidStringInsertion_SpeaksTheInsertedCharacter()
        {
            // Caret moved into the middle, then a character typed.
            Assert.Equal("r", TextEchoComposer.ComposeChange("Saa", "Sara", isObfuscated: false));
        }

        [Fact]
        public void Backspace_SpeaksTheDeletedCharacter()
        {
            Assert.Equal("a deleted.", TextEchoComposer.ComposeChange("Sara", "Sar", isObfuscated: false));
        }

        /// <summary>
        /// A deleted sign goes to the screen reader as itself, for its own word (round 152, the
        /// owner's answer to note 4); a deleted space is still said "space".
        /// </summary>
        [Fact]
        public void ADeletedSign_IsSaidAsItself()
        {
            Assert.Equal("\\ deleted.", TextEchoComposer.ComposeChange("\\campaign", "campaign", isObfuscated: false));
            Assert.Equal("space deleted.", TextEchoComposer.ComposeChange("a b", "ab", isObfuscated: false));
        }

        [Fact]
        public void MidStringDeletion_SpeaksTheDeletedCharacter()
        {
            Assert.Equal("a deleted.", TextEchoComposer.ComposeChange("Sara", "Sra", isObfuscated: false));
        }

        [Fact]
        public void ClearingTheWholeText_SpeaksWhatWasDeleted()
        {
            Assert.Equal("Sara deleted.", TextEchoComposer.ComposeChange("Sara", "", isObfuscated: false));
        }

        [Fact]
        public void PastedText_IsSpokenWhole()
        {
            Assert.Equal(" name", TextEchoComposer.ComposeChange("My", "My name", isObfuscated: false));
        }

        [Fact]
        public void Replacement_SpeaksTheNewContent()
        {
            Assert.Equal("Bob", TextEchoComposer.ComposeChange("Sara", "Bob", isObfuscated: false));
        }

        [Fact]
        public void NoChange_IsSilent()
        {
            Assert.Null(TextEchoComposer.ComposeChange("Sara", "Sara", isObfuscated: false));
            Assert.Null(TextEchoComposer.ComposeChange(null, null, isObfuscated: false));
            Assert.Null(TextEchoComposer.ComposeChange("", "", isObfuscated: false));
        }

        [Fact]
        public void NullOldText_IsTreatedAsEmpty()
        {
            Assert.Equal("S", TextEchoComposer.ComposeChange(null, "S", isObfuscated: false));
        }

        [Fact]
        public void ObfuscatedInput_IsNeverEchoed()
        {
            // Password-style fields (IsInputObfuscated): the real text lives in the VM,
            // but speaking it would defeat the masking. Silence, not stars.
            Assert.Null(TextEchoComposer.ComposeChange("", "p", isObfuscated: true));
            Assert.Null(TextEchoComposer.ComposeChange("pas", "pa", isObfuscated: true));
        }

        [Fact]
        public void ValidationReason_IsAnnouncedWhenItAppears()
        {
            Assert.Equal(
                "Name is too short.",
                TextEchoComposer.ComposeValidationChange(null, "Name is too short."));
        }

        [Fact]
        public void UnchangedValidationReason_IsNotRepeated()
        {
            Assert.Null(TextEchoComposer.ComposeValidationChange("Name is too short.", "Name is too short."));
        }

        [Fact]
        public void ClearedValidationReason_IsSilent()
        {
            Assert.Null(TextEchoComposer.ComposeValidationChange("Name is too short.", ""));
            Assert.Null(TextEchoComposer.ComposeValidationChange("Name is too short.", null));
        }

        [Fact]
        public void ChangedValidationReason_IsAnnounced()
        {
            Assert.Equal(
                "Name contains invalid characters.",
                TextEchoComposer.ComposeValidationChange(
                    "Name is too short.", "Name contains invalid characters."));
        }
    }
}
