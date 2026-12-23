using System;
using System.Collections.Generic;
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
    /// The Controls tab on a keyboard that is not a US one (round 164, stage six of
    /// docs/INPUT-SYSTEM.md): a row of the mod's, the question about a key that another action
    /// has, the answer and a refusal all say the key as that keyboard has it. A row of the game's
    /// keys keeps the word of the game's own options, also where that is another sign.
    /// </summary>
    [Collection(PlayersKeyboardCollection.Name)]
    public sealed class ControlsTabOnAnotherKeyboardTests : IDisposable
    {
        private readonly PlayersKeyboard _keyboard = new PlayersKeyboard(FakeKeyboardLayout.German());
        private readonly FakeGameKeyBindings _game = new FakeGameKeyBindings();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly ControlsTab _tab;

        public ControlsTabOnAnotherKeyboardTests()
        {
            var options = new FakeGameKeyOptions(_game);
            options.GroupNames["ActionCategory"] = "Action";
            GameKeyId drop = GameKeyId.DropWeapon;
            options.Add("ActionCategory", drop.Category, drop.Number, drop.Name, drop.AtStart!.Value, "Drop Weapon");
            _tab = new ControlsTab(
                new KeyBindings(KeyActions.All, _game), new KeyModes(), _input, _speech, new LogService(new FakeLogSink()),
                theGames: options, gameKeyName: id => _game.Names[id]);
        }

        public void Dispose() => _keyboard.Dispose();

        private IEnumerable<string> Rows => _tab.Rows().Select(row => row.Text());

        private string Activate(string begins) =>
            _tab.Rows().First(row => row.Text().StartsWith(begins, StringComparison.Ordinal)).ActivateForResult!()!;

        /// <summary>A key goes down and comes up again: what the tab said then.</summary>
        private string Pressed(Key key)
        {
            _input.Press(key);
            _tab.Tick();
            _input.Press();
            _tab.Tick();
            return _speech.Announced.Last().Text;
        }

        [Fact]
        public void ARow_TheQuestionAboutAClash_AndTheAnswer_SayAKeyTheSameWay()
        {
            Assert.Contains("Previous target: Ü", Rows);

            Activate("Next target");
            Assert.Equal(
                "Ü is Previous target's. Enter gives it to Next target, and Previous target then has no key. Escape cancels.",
                Pressed(Key.OpenBraces));
            Assert.Equal("Next target: Ü.", Pressed(Key.Enter));
            Assert.Contains("Next target: Ü", Rows);
        }

        [Fact]
        public void ARefusal_SaysTheKeySoToo()
        {
            _keyboard.Layout = FakeKeyboardLayout.French();
            Activate("Sound check");

            Assert.Equal("Colon stays the key of Details of the row, on any menu or screen.", Pressed(Key.Period));
        }

        /// <summary>What a German player sees on the game's own options for the key Ü is a semicolon. The owner has not said yet which of the two the row should say.</summary>
        [Fact]
        public void ARowOfTheGamesKeys_KeepsTheWordOfTheGamesOwnOptions()
        {
            _game.KeyTexts[Key.OpenBraces] = ";";
            _game.Keys[GameKeyId.DropWeapon] = Key.OpenBraces;

            Assert.Contains("Drop Weapon: semicolon", Rows);
        }
    }
}
