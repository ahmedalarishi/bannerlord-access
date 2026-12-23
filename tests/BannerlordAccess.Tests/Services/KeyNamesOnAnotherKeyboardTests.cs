using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What a player hears of a key on a keyboard that is not a US one (round 164): the key's word
    /// in a row, in a hint and in the line a scene begins with. What is written down stays with the
    /// key's place: keys.txt and the log.
    /// </summary>
    [Collection(PlayersKeyboardCollection.Name)]
    public sealed class KeyNamesOnAnotherKeyboardTests : IDisposable
    {
        private readonly PlayersKeyboard _keyboard = new PlayersKeyboard(FakeKeyboardLayout.German());
        private readonly KeyBindings _keys = new KeyBindings(KeyActions.All);

        public void Dispose() => _keyboard.Dispose();

        [Fact]
        public void AKeyIsSaidAsThePlayersKeyboardHasIt()
        {
            Assert.Equal("Ü", KeyNames.Of(Key.OpenBraces));
            Assert.Equal("Z", KeyNames.Of(Key.Y));
            Assert.Equal("H", KeyNames.Of(Key.H));
            Assert.Equal("Enter", KeyNames.Of(Key.Enter));
        }

        /// <summary>Windows changes the layout with a key press, also while the game runs.</summary>
        [Fact]
        public void TheLayoutIsAskedAnewEachTime()
        {
            Assert.Equal("Ü", KeyNames.Of(Key.OpenBraces));

            _keyboard.Layout = FakeKeyboardLayout.French();
            Assert.Equal("circumflex", KeyNames.Of(Key.OpenBraces));

            _keyboard.Layout = FakeKeyboardLayout.Us();
            Assert.Equal("left bracket", KeyNames.Of(Key.OpenBraces));
        }

        [Fact]
        public void AChordSaysItsKeySo_AndIsWrittenDownByItsPlace()
        {
            KeyChord chord = KeyChord.CtrlShift(Key.OpenBraces);

            Assert.Equal("Ctrl plus Shift plus Ü", chord.Spoken);
            Assert.Equal("Ctrl+Shift+OpenBraces", chord.ToString());
        }

        [Fact]
        public void ARowOfTheControlsTab_SaysIt()
        {
            KeySlot next = SceneActions.NextTarget.Slots[0];

            Assert.Equal("Next target: plus", KeyChoiceWords.Row(next, _keys.Of(next)));
            Assert.EndsWith("The default is plus.", KeyChoiceWords.Explain(next));
        }

        /// <summary>keys.txt goes with the player to another keyboard, and names a key by its place.</summary>
        [Fact]
        public void WhatIsKeptInKeysTxt_IsTheSameOnEveryKeyboard()
        {
            KeySlot next = SceneActions.NextTarget.Slots[0];
            string kept = KeyFile.Write(KeyChoices.None.With(next, KeyChord.Ctrl(Key.SemiColon)), KeyActions.All);

            Assert.Contains("Scene.NextTarget=Ctrl+SemiColon", kept);
            Assert.Empty(KeyFile.Load(kept, _keys));
            Assert.Equal("Next target: Ctrl plus Ö", KeyChoiceWords.Row(next, _keys.Of(next)));

            _keyboard.Layout = FakeKeyboardLayout.Us();
            Assert.Equal(kept, KeyFile.Write(_keys.Choices, KeyActions.All));
        }

        // ---- the log ----

        /// <summary>The log's readers have another keyboard than the player: a line says which keys are said with another word, each by its place.</summary>
        [Fact]
        public void TheLogSaysWhichKeysHaveAnotherWord()
        {
            Assert.Equal(
                "The keys are said as the player's keyboard has them. Other than on a US one: Minus is ß, EqualsSign is acute, Y is Z, OpenBraces is Ü, "
                + "CloseBraces is plus, SemiColon is Ö, Apostrophe is Ä, Tilde is circumflex, Z is Y, Slash is minus, NumpadPeriod is Numpad comma.",
                KeyNames.Line());

            _keyboard.Layout = FakeKeyboardLayout.Us();
            Assert.Equal("The keys are said as the player's keyboard has them. Other than on a US one: none.", KeyNames.Line());
        }

        /// <summary>"None" says that the keyboard was asked. Where the mod's start sets no layout, the line says that instead.</summary>
        [Fact]
        public void TheLogSaysWhereNoLayoutIsSet()
        {
            KeyNames.Use(null);

            Assert.Equal("No keyboard's layout is set: every key is said as a US keyboard has it.", KeyNames.Line());
        }

        [Fact]
        public void TheLogsCountOfKeysKeptFromTheGame_NamesThemAsOnAUsKeyboard()
        {
            var sink = new FakeLogSink();
            var log = new LogService(sink);
            var input = new FakeInputSource();
            var filter = new FakeKeyboardFilter();
            KeyChord bracket = KeyChord.OnlyIn(KeyMode.Combat, Key.OpenBraces);
            var claims = new KeyClaims(input, new[] { bracket }, log);
            var keeper = new KeyFilterKeeper(filter, claims, new KeyModes(), log) { IsWanted = true };
            void Frames(int count)
            {
                for (int frame = 0; frame < count; frame++)
                {
                    filter.Frame(0);
                    keeper.Tick(inScene: true);
                }
            }

            Frames(3);
            claims.Claim(bracket);
            input.Press(Key.OpenBraces);
            claims.Tell(Key.OpenBraces, keyboardSays: true);
            Frames(3);
            keeper.Close();

            Assert.Contains(sink.Entries, entry => entry.Message.EndsWith("Kept from it: left bracket 1.", StringComparison.Ordinal));
        }

        // ---- the hints ----

        /// <summary>Words that name their keys by hand, such as "Brackets cycle targets", are true of a keyboard that has these keys there. On another one each key is said.</summary>
        [Fact]
        public void WordsThatNameKeysByHand_GiveWayWhereTheKeyboardHasOthersThere()
        {
            KeySentence targets = KeySentence.OfEach("Brackets cycle targets.", null, SceneActions.NextTarget, SceneActions.PreviousTarget);

            Assert.Equal("Next target: plus. Previous target: Ü.", targets.In(_keys));

            _keyboard.Layout = FakeKeyboardLayout.Us();
            Assert.Equal("Brackets cycle targets.", targets.In(_keys));
        }

        /// <summary>A key that stays is named by its place in words as written, and said by the word of this keyboard.</summary>
        [Fact]
        public void AKeyNamedByItsPlace_IsSaidByTheWordOfTheKeyboard()
        {
            KeySentence jumps = KeySentence.Plain("Tab switches tabs, {H} jumps between parts.");

            Assert.Equal("Tab switches tabs, H jumps between parts.", jumps.In(_keys));

            _keyboard.Layout = FakeKeyboardLayout.Dvorak();
            Assert.Equal("Tab switches tabs, D jumps between parts.", jumps.In(_keys));
        }

        [Fact]
        public void WordsAboutKeysThatAreTheSameEverywhere_StandAsWritten()
        {
            KeySentence forge = KeySentence.Of(SmithyActions.MainRow, "{0} forges at once.", asWritten: "Shift plus Enter forges at once.");

            Assert.Equal("Shift plus Enter forges at once.", forge.In(_keys));
        }

        /// <summary>A key of the game's is said by the game's word for it, which follows the layout as well: the engine asks Windows for the key's code.</summary>
        [Fact]
        public void WordsAboutAKeyOfTheGames_NameItAsTheGameSaysIt_WhereTheKeyboardHasAnotherThere()
        {
            var game = new FakeGameKeyBindings();
            game.KeyTexts[Key.G] = "I";
            var keys = new KeyBindings(KeyActions.All, game);
            KeySentence drop = KeySentence.OfTheGames("G drops it.", "{0} drops it.", GameKeyId.DropWeapon);

            Assert.Equal("G drops it.", drop.In(keys));

            _keyboard.Layout = FakeKeyboardLayout.Dvorak();
            Assert.Equal("I drops it.", drop.In(keys));
        }

        /// <summary>A French keyboard writes its digits with Shift, and they are its digits all the same: the game's words about 1 and 2 stand.</summary>
        [Fact]
        public void WordsAboutTheDigits_StandOnAFrenchKeyboard()
        {
            _keyboard.Layout = FakeKeyboardLayout.French();
            KeySentence stopAndPlay = KeySentence.OfTheGames("1 stops, 2 plays.", "{0} stops, {1} plays.", GameKeyId.TimeStop, GameKeyId.TimeNormal);

            Assert.Equal("1 stops, 2 plays.", stopAndPlay.In(_keys));
        }

        [Fact]
        public void TheLineASceneBeginsWith_NamesTheKeysOfThisKeyboard()
        {
            Assert.Equal(
                "Navigation available. Next target: plus. Previous target: Ü. Next category: Shift plus plus. Previous category: Shift plus Ü. "
                + "M snaps you onto the walking path. Comma faces the target directly. Period repeats the directions. "
                + "Sweep: minus. Sweep of enemies: Shift plus minus. Arrows turn the view. "
                + "P picks up. B wields next weapon. Q reads equipment.",
                SceneKeyHint.Line(_keys));
        }
    }
}
