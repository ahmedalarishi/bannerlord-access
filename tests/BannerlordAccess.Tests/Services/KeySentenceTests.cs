using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Words of the mod's that name keys a player can change (round 153): as written while each
    /// key is the one it came with, and otherwise with the player's own, so that no hint names a
    /// key the player moved.
    /// </summary>
    public class KeySentenceTests
    {
        private static readonly KeySentence Targets =
            KeySentence.OfEach("Brackets cycle targets.", null, SceneActions.NextTarget, SceneActions.PreviousTarget);

        private static readonly KeySentence ChooseFirst = KeySentence.OfEach(
            "Choose a target with the brackets first.", "Choose a target first.", SceneActions.NextTarget, SceneActions.PreviousTarget);

        private static readonly KeySentence TurnToPath = KeySentence.Of(SceneActions.TurnToPath, "{0} snaps you onto the walking path.");

        private static readonly KeySentence Forge = KeySentence.Of(
            SmithyActions.MainRow, "{0} forges, smelts or refines at once.", asWritten: "Shift plus Enter forges, smelts or refines at once.");

        private static readonly KeySentence Pause = KeySentence.OfTheGames("Space pauses or runs time.", "{0} pauses or runs time.", GameKeyId.TimeTogglePause);

        private static readonly KeySentence Formations = KeySentence.OfTheGames("Digits select formations.", "Each formation's key selects it.", GameKeyId.Hearers);

        private static readonly KeySentence StopAndPlay = KeySentence.OfTheGames("1 stops, 2 plays.", "{0} stops, {1} plays.", GameKeyId.TimeStop, GameKeyId.TimeNormal);

        private readonly KeyBindings _keys = new KeyBindings(KeyActions.All);

        private void Give(KeyAction action, KeyChord key) => _keys.Choose(_keys.Choices.With(action.Slots[0], key));

        private void Take(KeyAction action) => _keys.Choose(_keys.Choices.WithNoKey(action.Slots[0]));

        /// <summary>Round 156: a key of the game's that the player moved, on the Controls tab or in the game's own options, is named as the game binds it now.</summary>
        [Fact]
        public void AKeyOfTheGames_IsAsWrittenAtItsDefault_AndOtherwiseNamedAsTheGameSaysIt()
        {
            var game = new Fakes.FakeGameKeyBindings();
            var keys = new KeyBindings(KeyActions.All, game);
            Assert.Equal("Space pauses or runs time.", Pause.In(keys));

            game.Keys[GameKeyId.TimeTogglePause] = Key.P;
            game.KeyTexts[Key.P] = "P";
            Assert.Equal("P pauses or runs time.", Pause.In(keys));

            game.Keys[GameKeyId.TimeTogglePause] = null;
            Assert.Equal(string.Empty, Pause.In(keys));
        }

        /// <summary>Round 156: words about several keys of the game's stand while each is at its default, and the other words once one moved.</summary>
        [Fact]
        public void SeveralKeysOfTheGames_AreAsWrittenWhileEachIsAtItsDefault()
        {
            var game = new Fakes.FakeGameKeyBindings();
            var keys = new KeyBindings(KeyActions.All, game);
            Assert.Equal("Digits select formations.", Formations.In(keys));

            game.Keys[GameKeyId.Hearers[3]] = Key.V;
            Assert.Equal("Each formation's key selects it.", Formations.In(keys));

            // These words name no key: they hold where the game binds none to one of them.
            game.Keys[GameKeyId.Hearers[0]] = null;
            Assert.Equal("Each formation's key selects it.", Formations.In(keys));
        }

        /// <summary>Round 158: words can name several keys of the game's, each in its place; with one of them gone they say nothing.</summary>
        [Fact]
        public void WordsWithAPlaceForEachKey_NameEachAsTheGameBindsItNow()
        {
            var game = new Fakes.FakeGameKeyBindings();
            var keys = new KeyBindings(KeyActions.All, game);
            Assert.Equal("1 stops, 2 plays.", StopAndPlay.In(keys));

            game.Keys[GameKeyId.TimeNormal] = Key.P;
            Assert.Equal("1 stops, P plays.", StopAndPlay.In(keys));

            game.Keys[GameKeyId.TimeNormal] = null;
            Assert.Equal(string.Empty, StopAndPlay.In(keys));
        }

        [Fact]
        public void WhileEachKeyIsTheOneItCameWith_TheWordsAreAsWritten()
        {
            Assert.Equal("Brackets cycle targets.", Targets.In(_keys));
            Assert.Equal("Choose a target with the brackets first.", ChooseFirst.In(_keys));
            Assert.Equal("M snaps you onto the walking path.", TurnToPath.In(_keys));
            Assert.Equal("Shift plus Enter forges, smelts or refines at once.", Forge.In(_keys));
        }

        [Fact]
        public void ASentenceAboutSeveral_SaysTheRowOfEach_OnceOneOfTheirKeysMoved()
        {
            Give(SceneActions.NextTarget, Key.F10);

            Assert.Equal("Next target: F10. Previous target: left bracket.", Targets.In(_keys));
            Assert.Equal("Choose a target first. Next target: F10. Previous target: left bracket.", ChooseFirst.In(_keys));
        }

        [Fact]
        public void AnActionWithoutAKey_IsLeftOut()
        {
            Take(SceneActions.NextTarget);
            Assert.Equal("Previous target: left bracket.", Targets.In(_keys));

            Take(SceneActions.PreviousTarget);
            Assert.Equal(string.Empty, Targets.In(_keys));
            Assert.Equal("Choose a target first.", ChooseFirst.In(_keys));

            Take(SceneActions.TurnToPath);
            Assert.Equal(string.Empty, TurnToPath.In(_keys));
        }

        [Fact]
        public void ASentenceAboutOne_PutsThePlayersKeyInItsPlace()
        {
            Give(SceneActions.TurnToPath, KeyChord.Ctrl(Key.K));
            Give(SmithyActions.MainRow, Key.F10);

            Assert.Equal("Ctrl plus K snaps you onto the walking path.", TurnToPath.In(_keys));
            Assert.Equal("F10 forges, smelts or refines at once.", Forge.In(_keys));
        }

        [Fact]
        public void ASentenceThatBeginsWithASign_BeginsWithACapital()
        {
            Give(SceneActions.TurnToPath, Key.CloseBraces);

            Assert.Equal("Right bracket snaps you onto the walking path.", TurnToPath.In(_keys));
        }

        [Fact]
        public void SentencesAreSaidOneAfterAnother_ThoseThatSayNothingLeftOut()
        {
            Take(SceneActions.TurnToPath);

            Assert.Equal(
                "Navigation available. Brackets cycle targets.",
                KeySentence.Say(_keys, new[] { KeySentence.Plain("Navigation available."), TurnToPath, Targets }));
        }

        /// <summary>A hint is never said in a mode: an action with a key in the combat mode is named by its key outside it.</summary>
        [Fact]
        public void AnActionWithAKeyInAMode_IsNamedByItsKeyOutsideTheMode()
        {
            KeySentence thrust = KeySentence.Of(SceneActions.Thrust, "{0} thrusts.");

            Assert.Equal("Numpad 5 thrusts.", thrust.In(_keys));
        }
    }
}
