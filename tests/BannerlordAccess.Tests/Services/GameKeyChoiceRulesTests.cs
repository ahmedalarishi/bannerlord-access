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
    /// as the catalog knows they meet. A Shift or a Ctrl alone is allowed, and the mod's keys
    /// held with it are named (round 157). The keys are the catalog's and the game's own.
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

        private static string[] SetOff(GameKeyChoiceVerdict verdict) => verdict.SetOffBy.Select(clash => clash.ToString()).ToArray();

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
        public void ShiftAlone_IsAllowed_AsTheGamesZoomIsLeftShift_AndTheModsKeysWithShiftThereSetItOff()
        {
            // Q97, round 157: allowed, with a question that names them first.
            GameKeyChoiceVerdict verdict = Judge(_drop, Key.LeftShift);

            Assert.True(verdict.IsAllowed);
            Assert.Empty(verdict.Losing);
            Assert.Null(verdict.Partner);
            Assert.False(verdict.ChangesNothing);
            Assert.Contains("Scene.SweepEnemies on Shift+Slash holds LeftShift, which sets off CombatHotKeyCategory DropWeapon in Scene", SetOff(verdict));
            Assert.All(verdict.SetOffBy, clash => Assert.Equal(GameKeyId.DropWeapon, clash.Read.GameKey));
        }

        [Fact]
        public void CtrlAlone_IsSetOffByTheModsKeysWithCtrl_AndAFixedOneRefusesNothing_ItsCtrlStillReachesTheMod()
        {
            // Ctrl plus F11 opens the mod's options whatever the game does with Left Control.
            GameKeyChoiceVerdict verdict = Judge(_drop, Key.LeftControl);

            Assert.Equal(GameKeyRefusal.None, verdict.Refusal);
            Assert.Contains("Anywhere.Objectives on Ctrl+O holds LeftControl, which sets off CombatHotKeyCategory DropWeapon in Scene", SetOff(verdict));
            Assert.Contains("Anywhere.Options on Ctrl+F11 holds LeftControl, which sets off CombatHotKeyCategory DropWeapon in Scene", SetOff(verdict));
            Assert.DoesNotContain(SetOff(verdict), clash => clash.Contains("Shift+Slash"));
        }

        [Fact]
        public void AltAlone_IsSetOffByNothing_NoKeyOfTheModsHoldsAlt()
        {
            GameKeyChoiceVerdict verdict = Judge(_drop, Key.LeftAlt);

            Assert.True(verdict.IsAllowed);
            Assert.Empty(verdict.SetOffBy);
            Assert.Empty(verdict.Losing);
        }

        [Fact]
        public void TheShiftAKeyStartsOn_SetsOffNothingBeyondWhatTheCatalogKnows()
        {
            // The game's zoom starts on Left Shift: putting it back asks nothing.
            GameKeyOption zoom = _options.Add("CameraCategory", GameKeyId.Zoom.Category, GameKeyId.Zoom.Number, GameKeyId.Zoom.Name, Key.LeftShift, "Zoom");
            _game.Keys[GameKeyId.Zoom] = Key.Z;

            GameKeyChoiceVerdict verdict = Judge(zoom, Key.LeftShift);

            Assert.True(verdict.PutsBack);
            Assert.Empty(verdict.SetOffBy);
            Assert.False(verdict.ChangesNothing);
        }

        [Fact]
        public void TheKeyItHas_OnAShiftTheModsKeysHold_IsAskedAgain_AsAKeyTheyMeet()
        {
            // Moved in the game's own options, where nothing asked.
            _game.Keys[GameKeyId.DropWeapon] = Key.LeftShift;

            GameKeyChoiceVerdict verdict = Judge(_drop, Key.LeftShift);

            Assert.False(verdict.ChangesNothing);
            Assert.NotEmpty(verdict.SetOffBy);
        }

        [Fact]
        public void TheSwappedKey_OnAShiftThen_IsJudgedOnItToo_AfterTheChosenOne()
        {
            // Drop Weapon on Left Shift, moved in the game's own options: E for it gives Kick
            // Left Shift.
            _game.Keys[GameKeyId.DropWeapon] = Key.LeftShift;

            GameKeyChoiceVerdict verdict = Judge(_drop, Key.E);

            Assert.Equal(GameKeyId.Kick, verdict.Partner?.Id);
            Assert.Contains("Scene.SweepEnemies on Shift+Slash holds LeftShift, which sets off CombatHotKeyCategory Kick in Scene", SetOff(verdict));
            Assert.DoesNotContain(SetOff(verdict), clash => clash.Contains("DropWeapon"));
        }

        [Fact]
        public void BothOnAShiftOrACtrl_TheChosenOnesComeFirst()
        {
            // Drop Weapon on Left Control and Kick on Left Shift: Left Shift for Drop Weapon
            // swaps them. In the catalog's order Kick is set off first, by Ctrl plus O.
            _game.Keys[GameKeyId.DropWeapon] = Key.LeftControl;
            _game.Keys[GameKeyId.Kick] = Key.LeftShift;

            GameKeyChoiceVerdict verdict = Judge(_drop, Key.LeftShift);

            Assert.Equal(GameKeyId.Kick, verdict.Partner?.Id);
            GameKeyId?[] order = verdict.SetOffBy.Select(clash => clash.Read.GameKey).Distinct().ToArray();
            Assert.Equal(new GameKeyId?[] { GameKeyId.DropWeapon, GameKeyId.Kick }, order);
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
            // P, the mod's pick up, is also the game's party screen in a scene: the catalog knows
            // it. The party screen put back on P takes nothing from it; Drop Weapon on P would.
            GameKeyOption party = Listed(GameKeyId.PartyWindow, "Party");
            _game.Keys[GameKeyId.PartyWindow] = Key.V;

            GameKeyChoiceVerdict back = Judge(party, Key.P);
            GameKeyChoiceVerdict drop = Judge(_drop, Key.P);

            Assert.True(back.IsAllowed);
            Assert.True(back.PutsBack);
            Assert.Empty(back.Losing);
            Assert.Equal(new[] { "Scene.PickUp on P" }, Losers(drop));
        }

        /// <summary>Round 155: Ctrl plus O is the mod's alone, so a key of the game's on O leaves it as it is.</summary>
        [Fact]
        public void AKeyTheModTakesWithCtrl_LosesNothingToTheGamesPlainKey()
        {
            _game.Keys[GameKeyId.Cheer] = Key.V;

            GameKeyChoiceVerdict verdict = Judge(_drop, Key.O);

            Assert.True(verdict.IsAllowed);
            Assert.Empty(verdict.Losing);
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
