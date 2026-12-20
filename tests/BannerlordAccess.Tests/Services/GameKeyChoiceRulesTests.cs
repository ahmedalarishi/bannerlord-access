using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The rules for a key a player chooses for one of the game's own keys on the Controls tab
    /// (round 156, stage three): a key with Shift or Ctrl is refused, a key of the same group of
    /// the game's is swapped, a key of the mod's that would meet it where the game reads it is
    /// named and then has no key, a fixed one refuses it, and a default meets the mod's keys only
    /// as the catalog knows they meet. The keys are the catalog's and the game's own.
    /// </summary>
    public class GameKeyChoiceRulesTests
    {
        private const string Action = "ActionCategory";

        private readonly FakeGameKeyBindings _game = new FakeGameKeyBindings();
        private readonly FakeGameKeyOptions _options;
        private readonly KeyBindings _bindings;
        private readonly GameKeyOption _drop;
        private readonly GameKeyOption _kick;
        private readonly GameKeyOption _cheer;

        public GameKeyChoiceRulesTests()
        {
            _options = new FakeGameKeyOptions(_game);
            _bindings = new KeyBindings(KeyActions.All, _game);
            _drop = Listed(GameKeyId.DropWeapon, "Drop Weapon");
            _kick = Listed(GameKeyId.Kick, "Kick");
            _cheer = Listed(GameKeyId.Cheer, "Cheer");
            Listed(GameKeyId.Jump, "Jump");
        }

        private GameKeyOption Listed(GameKeyId id, string name) =>
            _options.Add(Action, id.Category, id.Number, id.Name, id.AtStart!.Value, name);

        private GameKeyChoiceVerdict Judge(GameKeyOption option, KeyChord chosen) =>
            GameKeyChoiceRules.Judge(_bindings, option, chosen, _options.Keys());

        private static string[] Losers(GameKeyChoiceVerdict verdict) => verdict.Losing.Select(loss => loss.Slot.Id + " on " + loss.Chord).ToArray();

        [Fact]
        public void AKeyNobodyHasThere_HoldsAsItIs()
        {
            GameKeyChoiceVerdict verdict = Judge(_drop, Key.V);

            Assert.True(verdict.IsAllowed);
            Assert.Null(verdict.Partner);
            Assert.Empty(verdict.Losing);
            Assert.Equal(Key.G, verdict.Before);
            Assert.False(verdict.ChangesNothing);
            Assert.False(verdict.PutsBack);
        }

        [Fact]
        public void AKeyOfTheSameGroup_IsSwapped_AsTheGamesOwnTabSwapsIt()
        {
            GameKeyChoiceVerdict verdict = Judge(_drop, Key.E);

            Assert.True(verdict.IsAllowed);
            Assert.Equal(GameKeyId.Kick, verdict.Partner?.Id);
            Assert.Empty(verdict.Losing);
        }

        [Fact]
        public void AKeyOfAnotherGroup_IsNoPartner_TheGameKeepsTheSameKeyInTwoGroups()
        {
            _options.Add("CampaignMapCategory", "MapHotKeyCategory", 99, "Elsewhere", Key.V, "Elsewhere");

            GameKeyChoiceVerdict verdict = Judge(_drop, Key.V);

            Assert.True(verdict.IsAllowed);
            Assert.Null(verdict.Partner);
        }

        [Fact]
        public void KeysOfTheModsThatWouldMeetItWhereTheGameReadsIt_AreNamed_AndLoseTheirKeys()
        {
            // M turns to the path in a scene, and with Ctrl switches the beacon: the game takes
            // no notice of Ctrl, so Drop Weapon on M would drop at both.
            GameKeyChoiceVerdict verdict = Judge(_drop, Key.M);

            Assert.True(verdict.IsAllowed);
            Assert.Equal(new[] { "Scene.TurnToPath on M", "Scene.ToggleBeacon on Ctrl+M" }, Losers(verdict));
        }

        [Fact]
        public void OnlyTheSlotWhoseKeyMeetsIt_LosesIt()
        {
            // Block is H in the combat mode and Numpad 0 everywhere: two slots, and only the
            // combat mode's meets Drop Weapon on H.
            GameKeyChoiceVerdict verdict = Judge(_drop, Key.H);

            Assert.Equal(new[] { "Scene.Block.Combat on H" }, Losers(verdict));
        }

        [Fact]
        public void AFixedKeyOfTheModsThere_RefusesIt()
        {
            GameKeyChoiceVerdict verdict = Judge(_drop, Key.Up);

            Assert.False(verdict.IsAllowed);
            Assert.Equal(GameKeyRefusal.Fixed, verdict.Refusal);
            Assert.Equal("Scene.TiltUp", verdict.FixedBy?.Action.Id);
        }

        [Fact]
        public void F11_IsRefused_CtrlPlusF11OpensTheModsOptions_AndTheGameWouldActOnItToo()
        {
            GameKeyChoiceVerdict verdict = Judge(_drop, Key.F11);

            Assert.Equal(GameKeyRefusal.Fixed, verdict.Refusal);
            Assert.Equal("Anywhere.Options", verdict.FixedBy?.Action.Id);
            Assert.Equal("Ctrl+F11", verdict.FixedBy?.Chord.ToString());
        }

        [Theory]
        [InlineData("Ctrl")]
        [InlineData("Shift")]
        [InlineData("Ctrl, Shift")]
        public void AKeyWithShiftOrCtrlHeld_IsRefused_TheGamesKeysTakeNoNoticeOfThem(string held)
        {
            var modifiers = (KeyModifiers)System.Enum.Parse(typeof(KeyModifiers), held);

            GameKeyChoiceVerdict verdict = Judge(_drop, new KeyChord(Key.V, modifiers));

            Assert.Equal(GameKeyRefusal.HeldWith, verdict.Refusal);
        }

        [Fact]
        public void ShiftAlone_IsAKeyLikeAnyOther_AsTheGamesZoomIsLeftShift()
        {
            GameKeyChoiceVerdict verdict = Judge(_drop, Key.LeftShift);

            Assert.True(verdict.IsAllowed);
            Assert.Empty(verdict.Losing);
        }

        [Fact]
        public void TheKeyItHas_WithNobodyMeetingIt_ChangesNothing()
        {
            GameKeyChoiceVerdict verdict = Judge(_drop, Key.G);

            Assert.True(verdict.IsAllowed);
            Assert.True(verdict.ChangesNothing);
            Assert.True(verdict.PutsBack);
        }

        [Fact]
        public void ADefaultMeetsTheModsKeys_OnlyAsTheCatalogKnowsTheyMeet()
        {
            // Ctrl plus O, the objectives, also cheers in a scene: the catalog knows it. Cheer
            // put back on O takes nothing from them; Drop Weapon on O would.
            _game.Keys[GameKeyId.Cheer] = Key.V;

            GameKeyChoiceVerdict back = Judge(_cheer, Key.O);
            GameKeyChoiceVerdict drop = Judge(_drop, Key.O);

            Assert.True(back.IsAllowed);
            Assert.True(back.PutsBack);
            Assert.Empty(back.Losing);
            Assert.Equal(new[] { "Anywhere.Objectives on Ctrl+O" }, Losers(drop));
        }

        [Fact]
        public void AKeyAPlayerChoseForTheMod_ThatTheGamesKeyWouldMeet_IsNamed_AndLosesIt()
        {
            _bindings.Choose(KeyChoices.None.With(SceneActions.NextTarget.Slots[0], Key.V));

            GameKeyChoiceVerdict verdict = Judge(_drop, Key.V);

            Assert.Equal(new[] { "Scene.NextTarget on V" }, Losers(verdict));
        }

        [Fact]
        public void TheKeyItHas_TakenByAKeyOfTheMods_IsGivenBack_TheModsLosesIt()
        {
            _bindings.Choose(KeyChoices.None.With(SceneActions.NextTarget.Slots[0], Key.G));

            GameKeyChoiceVerdict verdict = Judge(_drop, Key.G);

            Assert.False(verdict.ChangesNothing);
            Assert.Equal(new[] { "Scene.NextTarget on G" }, Losers(verdict));
        }

        [Fact]
        public void TheSwappedKeysNewKey_IsJudgedToo()
        {
            // Next target took G from Drop Weapon. Drop Weapon on E sends Kick to G, where Next
            // target would take Kick's press.
            _bindings.Choose(KeyChoices.None.With(SceneActions.NextTarget.Slots[0], Key.G));

            GameKeyChoiceVerdict verdict = Judge(_drop, Key.E);

            Assert.Equal(GameKeyId.Kick, verdict.Partner?.Id);
            Assert.Equal(new[] { "Scene.NextTarget on G" }, Losers(verdict));
        }

        [Fact]
        public void AKeyNoReadOfTheGamesListsIsFree_ItMeetsNothingOfTheMods()
        {
            GameKeyOption photo = _options.Add("PhotoModeCategory", "PhotoModeHotKeyCategory", 90, "TakePicture", Key.Enter, "Take Picture");

            GameKeyChoiceVerdict verdict = Judge(photo, Key.M);

            Assert.True(verdict.IsAllowed);
            Assert.Empty(verdict.Losing);
        }

        [Fact]
        public void Applied_TheLosersHaveNoKey_AndTheOtherChoicesStay()
        {
            KeySlot sweep = SceneActions.Sweep.Slots[0];
            _bindings.Choose(KeyChoices.None.With(sweep, Key.N));

            GameKeyChoiceVerdict verdict = Judge(_drop, Key.M);
            _bindings.Choose(verdict.Apply(_bindings.Choices));

            Assert.Empty(_bindings.Of(SceneActions.TurnToPath.Slots[0]));
            Assert.Empty(_bindings.Of(SceneActions.ToggleBeacon.Slots[0]));
            Assert.Equal("N", string.Join(", ", _bindings.Of(sweep)));
        }
    }
}
