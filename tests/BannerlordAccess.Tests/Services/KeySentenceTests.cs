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

        private readonly KeyBindings _keys = new KeyBindings(KeyActions.All);

        private void Give(KeyAction action, KeyChord key) => _keys.Choose(_keys.Choices.With(action.Slots[0], key));

        private void Take(KeyAction action) => _keys.Choose(_keys.Choices.WithNoKey(action.Slots[0]));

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
