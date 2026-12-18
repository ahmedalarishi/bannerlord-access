using System;
using System.IO;
using System.Reflection;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Abstractions.Adapters
{
    /// <summary>
    /// The reader of the game's text field, held to the game (round 150). It cannot run
    /// offline: it reads the game's screens, and the check start's console check reads it in the
    /// game. Its one name written as text is the field that holds the cursor, a protected field
    /// of the game's widget; the compiler checks the rest, and so the public calls of the jump to
    /// an end as well (round 151). A field of another type would leave every cursor unsaid
    /// without a word.
    /// </summary>
    public sealed class TextCaretAdapterTests : IDisposable
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private readonly GameMetadata _game = new GameMetadata();

        public void Dispose() => _game.Dispose();

        [Fact]
        public void The_cursor_stands_in_a_field_of_the_widgets_that_holds_the_games_text()
        {
            FieldInfo? field = _game.Find("TaleWorlds.GauntletUI.BaseTypes.EditableTextWidget")
                .GetField("_editableText", BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.NotNull(field);
            Assert.Equal("TaleWorlds.TwoDimension.EditableText", field!.FieldType.FullName);
            Assert.Contains(
                "GetField(\"_editableText\"",
                File.ReadAllText(Path.Combine(Root, "src", "BannerlordAccess", "Abstractions", "Adapters", "TextCaretAdapter.cs")));
        }
    }
}
