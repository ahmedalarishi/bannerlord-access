using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// The keys of a scene through the input seam (round 135, step 6 of the plan): which key,
    /// with which modifier, asks for what; one key of the mod's a frame, and one of the
    /// game's; the arrows' turn and tilt, tapped and held; and the keys that answer a player
    /// who is down. The scene's own work is a fake that writes down what was asked. The tests
    /// that name no mode hold what the keys do where the modes are not in use (round 148).
    /// </summary>
    public class SceneHotkeysTests
    {
        private const float Frame = 1f / 60f;

        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeSceneKeyActions _actions = new FakeSceneKeyActions();
        private readonly ArrowTurn _arrowTurn = new ArrowTurn();
        private readonly SceneHotkeys _keys;

        public SceneHotkeysTests()
            : this(null)
        {
        }

        /// <param name="combat">The combat mode on or off; null: the modes are not in use.</param>
        private SceneHotkeysTests(bool? combat)
        {
            KeyModes? modes = null;
            if (combat != null)
            {
                modes = new KeyModes { Use = KeyModeUse.InUse };
                modes.Set(KeyMode.Combat, combat.Value);
            }

            _keys = KeyTables.Scene(_input, _actions, _arrowTurn, modes);
        }

        private string Done => string.Join(", ", _actions.Done);

        private void Tick(params Key[] keys)
        {
            _input.Press(keys);
            _keys.Tick(Frame);
        }

        private void TickHeld(float dt)
        {
            _input.Press();
            _keys.Tick(dt);
        }

        /// <summary>The keys held stay down for so many tenths of a second, a frame for each tenth.</summary>
        private void TickHeldForTenths(int tenths)
        {
            for (int tenth = 0; tenth < tenths; tenth++)
            {
                TickHeld(0.1f);
            }
        }

        /// <summary>A key goes down, then stays down for two more frames: it acts once, as it goes down.</summary>
        private void PressAndHold(Key key)
        {
            Tick(key);
            _input.Hold(key);
            TickHeld(Frame);
            TickHeld(Frame);
        }

        // ---- the mod's keys ----

        [Theory]
        [InlineData(Key.CloseBraces, null, "NextTarget, BracketListUsed")]
        [InlineData(Key.CloseBraces, Key.LeftShift, "NextCategory, BracketListUsed")]
        [InlineData(Key.CloseBraces, Key.RightShift, "NextCategory, BracketListUsed")]
        [InlineData(Key.OpenBraces, null, "PreviousTarget, BracketListUsed")]
        [InlineData(Key.OpenBraces, Key.LeftShift, "PreviousCategory, BracketListUsed")]
        [InlineData(Key.M, null, "TurnToPath, BracketListUsed")]
        [InlineData(Key.M, Key.LeftShift, "TurnToPath, BracketListUsed")]
        [InlineData(Key.M, Key.LeftControl, "ToggleBeacon")]
        [InlineData(Key.M, Key.RightControl, "ToggleBeacon")]
        [InlineData(Key.Comma, null, "TurnToTarget, BracketListUsed")]
        [InlineData(Key.Period, null, "RepeatTarget, BracketListUsed")]
        [InlineData(Key.EqualsSign, null, "ToggleTracking, BracketListUsed")]
        [InlineData(Key.EqualsSign, Key.LeftShift, "SelectTracked, BracketListUsed")]
        [InlineData(Key.Slash, null, "Sweep everything")]
        [InlineData(Key.Slash, Key.RightShift, "Sweep enemies")]
        [InlineData(Key.P, null, "PickUp")]
        [InlineData(Key.Q, null, "ReadEquipment")]
        [InlineData(Key.B, null, "WieldNextWeapon")]
        [InlineData(Key.Apostrophe, null, "NextInteractable")]
        [InlineData(Key.SemiColon, null, "PreviousInteractable")]
        [InlineData(Key.Tilde, Key.LeftControl, "ToggleCombatMode")]
        [InlineData(Key.Tilde, Key.RightControl, "ToggleCombatMode")]
        [InlineData(Key.Tilde, null, "")]
        public void AKeyOfTheModAsksForItsAction_OnceAsItGoesDown(Key key, Key? modifier, string expected)
        {
            if (modifier.HasValue)
            {
                _input.Hold(modifier.Value);
            }

            PressAndHold(key);

            Assert.Equal(expected, Done);
        }

        [Theory]
        [InlineData(Key.CloseBraces, Key.M, "NextTarget, BracketListUsed")]
        [InlineData(Key.M, Key.Comma, "TurnToPath, BracketListUsed")]
        [InlineData(Key.EqualsSign, Key.Slash, "ToggleTracking, BracketListUsed")]
        [InlineData(Key.Slash, Key.P, "Sweep everything")]
        [InlineData(Key.P, Key.Q, "PickUp")]
        [InlineData(Key.B, Key.Apostrophe, "WieldNextWeapon")]
        [InlineData(Key.Apostrophe, Key.SemiColon, "NextInteractable")]
        public void OneKeyOfTheModsAFrame_TheFirstInTheTable(Key first, Key second, string expected)
        {
            Tick(second, first);

            Assert.Equal(expected, Done);
        }

        // ---- the game's keys, given a voice ----

        [Theory]
        [InlineData(Key.F, "InteractKey")]
        [InlineData(Key.X, "WeaponModeKey")]
        [InlineData(Key.U, "WeaponModeKey")]
        [InlineData(Key.G, "DropKey")]
        [InlineData(Key.Z, "StanceKey")]
        [InlineData(Key.CapsLock, "StanceKey")]
        [InlineData(Key.R, "ViewKey")]
        [InlineData(Key.F1, "OrderKey")]
        [InlineData(Key.F5, "OrderKey")]
        [InlineData(Key.F9, "OrderKey")]
        [InlineData(Key.F11, "")]
        [InlineData(Key.W, "")]
        public void AKeyOfTheGameIsHandedOn_OnceAsItGoesDown(Key key, string expected)
        {
            PressAndHold(key);

            Assert.Equal(expected, Done);
        }

        [Theory]
        [InlineData(Key.F, Key.G, "InteractKey")]
        [InlineData(Key.X, Key.Z, "WeaponModeKey")]
        [InlineData(Key.G, Key.R, "DropKey")]
        [InlineData(Key.R, Key.F1, "ViewKey")]
        public void OneKeyOfTheGamesAFrame_TheFirstInTheTable(Key first, Key second, string expected)
        {
            Tick(second, first);

            Assert.Equal(expected, Done);
        }

        [Theory]
        [InlineData(Key.F, true)]
        [InlineData(Key.G, false)]
        [InlineData(Key.Apostrophe, false)]
        public void TheFocusPatch_AsksTheTableWhetherFWentDown(Key key, bool expected)
        {
            _input.Press(key);

            Assert.Equal(expected, KeyTables.InteractKeyPressed(_input));
        }

        [Fact]
        public void TheFocusPatch_HearsFOnlyInTheFrameItWentDown()
        {
            _input.Press(Key.F);
            Assert.True(KeyTables.InteractKeyPressed(_input));

            _input.Hold(Key.F);
            _input.Press();
            Assert.False(KeyTables.InteractKeyPressed(_input));
        }

        [Fact]
        public void AKeyOfTheModAndOneOfTheGamesInOneFrame_BothAct_TheModsFirst()
        {
            Tick(Key.F, Key.Period);

            Assert.Equal("RepeatTarget, BracketListUsed, InteractKey", Done);
        }

        // ---- the arrows ----

        [Theory]
        [InlineData(Key.Right, null, "Look(-0.2618, 0.0000, False)")]
        [InlineData(Key.Left, null, "Look(0.2618, 0.0000, False)")]
        [InlineData(Key.Right, Key.LeftShift, "Look(-0.0873, 0.0000, False)")]
        [InlineData(Key.Left, Key.RightShift, "Look(0.0873, 0.0000, False)")]
        [InlineData(Key.Up, null, "Look(0.0000, 0.0873, True)")]
        [InlineData(Key.Down, null, "Look(0.0000, -0.0873, True)")]
        [InlineData(Key.Up, Key.LeftShift, "Look(0.0000, 0.0175, True)")]
        [InlineData(Key.Right, Key.LeftControl, "LevelView")]
        [InlineData(Key.Down, Key.RightControl, "LevelView")]
        public void AnArrowTapped_TurnsOrTiltsOneStep(Key arrow, Key? modifier, string expected)
        {
            // Right turns the bearing down: the game's own sign, read from MissionScreen,
            // where a mouse moved right makes the bearing smaller.
            if (modifier.HasValue)
            {
                _input.Hold(modifier.Value);
            }

            Tick(arrow);

            Assert.Equal(expected, Done);
        }

        [Fact]
        public void TheStepIsTheOptionsAtEveryPress()
        {
            Tick(Key.Right);
            _arrowTurn.Use("30", "90");
            Tick();
            Tick(Key.Right);

            Assert.Equal("Look(-0.2618, 0.0000, False), Look(-0.5236, 0.0000, False)", Done);
        }

        [Fact]
        public void AnArrowHeld_KeepsTurningAfterTheDelay_AtTheRate()
        {
            _input.Hold(Key.Right);
            TickHeld(0.1f);
            TickHeld(0.1f);
            TickHeld(0.1f);
            TickHeld(0.1f);
            Assert.Equal("Look(-0.2618, 0.0000, False)", Done);

            // Past a hold of 0.35 seconds: half of this tenth was past it.
            TickHeld(0.1f);
            TickHeld(0.1f);

            Assert.Equal("Look(-0.2618, 0.0000, False), Look(-0.0524, 0.0000, False), Look(-0.1047, 0.0000, False)", Done);
        }

        [Fact]
        public void AnArrowHeldWithShift_KeepsTurningAtTheFineRate()
        {
            // A third of the step and of the rate: 5 degrees, then 20 degrees a second.
            _input.Hold(Key.LeftShift, Key.Right);
            TickHeldForTenths(6);

            Assert.Equal("Look(-0.0873, 0.0000, False), Look(-0.0175, 0.0000, False), Look(-0.0349, 0.0000, False)", Done);
        }

        [Fact]
        public void AnArrowLetGo_AfterATurnHeld_SaysNothing()
        {
            _input.Hold(Key.Left);
            TickHeldForTenths(6);

            int before = _actions.Done.Count;
            _input.ReleaseAll();
            TickHeld(0.1f);

            Assert.Equal(before, _actions.Done.Count);
        }

        [Fact]
        public void UpHeld_TiltsAtTheRate_AndTheTiltIsSaidOnceMoreWhenLetGo()
        {
            _input.Hold(Key.Up);
            TickHeldForTenths(5);

            _input.ReleaseAll();
            TickHeld(0.1f);

            Assert.Equal("Look(0.0000, 0.0873, True), Look(0.0000, 0.0175, False), Look(0.0000, 0.0000, True)", Done);
        }

        [Fact]
        public void UpHeldWithShift_TiltsAtTheFineRate()
        {
            // One degree, then five degrees a second.
            _input.Hold(Key.LeftShift, Key.Up);
            TickHeldForTenths(5);

            _input.ReleaseAll();
            TickHeld(0.1f);

            Assert.Equal("Look(0.0000, 0.0175, True), Look(0.0000, 0.0044, False), Look(0.0000, 0.0000, True)", Done);
        }

        /// <summary>Alone, and with another arrow that stays down.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void UpHeldAndLetGoWithCtrlDown_TheTiltIsSaidOnceMore_AndTheNextTapOnce(bool rightStaysDown)
        {
            _input.Hold(Key.Up);
            TickHeldForTenths(5);
            Key[] staysDown = rightStaysDown ? new[] { Key.LeftControl, Key.Right } : new[] { Key.LeftControl };
            _input.Hold(staysDown);
            TickHeldForTenths(2);
            _actions.Done.Clear();

            _input.ReleaseAll();
            _input.Hold(staysDown);
            TickHeldForTenths(2);

            Assert.Equal("Look(0.0000, 0.0000, True)", Done);

            _input.ReleaseAll();
            TickHeld(0.1f);
            _actions.Done.Clear();
            Tick(Key.Up);
            Tick();

            Assert.Equal("Look(0.0000, 0.0873, True)", Done);
        }

        [Fact]
        public void UpTapped_IsSaidOnce_NotAgainWhenLetGo()
        {
            Tick(Key.Up);
            Tick();

            Assert.Equal("Look(0.0000, 0.0873, True)", Done);
        }

        [Fact]
        public void WithCtrlHeld_AnArrowHeldDoesNothingMore()
        {
            _input.Hold(Key.LeftControl, Key.Left);
            TickHeldForTenths(6);

            Assert.Equal("LevelView", Done);
        }

        [Fact]
        public void TheArrowsWorkBesideTheOtherKeys()
        {
            Tick(Key.Right, Key.Period);

            Assert.Equal("RepeatTarget, BracketListUsed, Look(-0.2618, 0.0000, False)", Done);
        }

        // ---- a player who is down ----

        [Theory]
        [InlineData(Key.CloseBraces)]
        [InlineData(Key.OpenBraces)]
        [InlineData(Key.M)]
        [InlineData(Key.Comma)]
        [InlineData(Key.Period)]
        [InlineData(Key.EqualsSign)]
        [InlineData(Key.Slash)]
        [InlineData(Key.P)]
        [InlineData(Key.B)]
        [InlineData(Key.Q)]
        [InlineData(Key.F)]
        [InlineData(Key.G)]
        [InlineData(Key.X)]
        [InlineData(Key.U)]
        public void AKeyOfAnActionWhileDown_IsAnswered(Key key)
        {
            _input.Press(key);
            _keys.TickWhileDown();

            Assert.Equal("SayYouAreDown", Done);
        }

        [Theory]
        [InlineData(Key.Apostrophe)]
        [InlineData(Key.SemiColon)]
        [InlineData(Key.Z)]
        [InlineData(Key.CapsLock)]
        [InlineData(Key.R)]
        [InlineData(Key.F1)]
        [InlineData(Key.Up)]
        [InlineData(Key.W)]
        [InlineData(Key.J)]
        [InlineData(Key.Numpad7)]
        public void AnyOtherKeyWhileDown_IsLeftAlone(Key key)
        {
            _input.Press(key);
            _keys.TickWhileDown();

            Assert.Equal(string.Empty, Done);
        }

        /// <summary>The fight's letters go nowhere else in the combat mode: without an answer a press would be silent.</summary>
        [Fact]
        public void InTheCombatMode_AKeyOfTheFightWhileDown_IsAnsweredTooAndOnce()
        {
            var scene = new SceneHotkeysTests(combat: true);
            scene._input.Press(Key.J, Key.K, Key.P);
            scene._keys.TickWhileDown();
            scene._input.Hold(Key.J, Key.K, Key.P);
            scene._input.Press();
            scene._keys.TickWhileDown();

            Assert.Equal("SayYouAreDown", scene.Done);
        }

        [Fact]
        public void TheKeyOfTheCombatMode_WorksWhileDown_AndNothingElseActsWithIt()
        {
            _input.Hold(Key.LeftControl);
            _input.Press(Key.P, Key.Tilde);
            _keys.TickWhileDown();

            Assert.Equal("ToggleCombatMode", Done);
        }

        /// <summary>
        /// The game's engine has a hotkey of its own on the left Ctrl with the tilde, and hides
        /// the whole keyboard in the frame the tilde goes down. So nobody sees it go down: in
        /// the next frame it is held (read from the engine, v1.5.7, round 149).
        /// </summary>
        [Fact]
        public void TheKeyOfTheCombatMode_ActsThoughNobodySawItGoDown_OnceForAPress()
        {
            _input.Hold(Key.LeftControl, Key.Tilde);
            TickHeldForTenths(8);
            Assert.Equal("ToggleCombatMode", Done);

            _input.ReleaseAll();
            TickHeld(Frame);
            _input.Hold(Key.LeftControl, Key.Tilde);
            TickHeld(Frame);
            Assert.Equal("ToggleCombatMode, ToggleCombatMode", Done);
        }

        /// <summary>Of two keys in one frame the first acts, and the other is spent with it: it is not made up for a frame later.</summary>
        [Fact]
        public void TheKeyOfTheCombatMode_InOneFrameWithAnother_IsSpent()
        {
            _input.Hold(Key.LeftControl, Key.Tilde);
            Tick(Key.M);
            TickHeldForTenths(8);

            Assert.Equal("ToggleBeacon", Done);
        }

        [Fact]
        public void TheKeyOfTheCombatMode_HeldThroughAFall_ActsOnce()
        {
            _input.Hold(Key.LeftControl, Key.Tilde);
            TickHeld(Frame);
            _keys.TickWhileDown();
            _keys.TickWhileDown();
            TickHeld(Frame);

            Assert.Equal("ToggleCombatMode", Done);
        }

        [Fact]
        public void TheKeyOfTheCombatMode_WhileDown_ActsThoughNobodySawItGoDown()
        {
            _input.Hold(Key.LeftControl, Key.Tilde);
            _keys.TickWhileDown();
            _keys.TickWhileDown();

            Assert.Equal("ToggleCombatMode", Done);
        }

        [Fact]
        public void TwoKeysWhileDown_AreAnsweredOnce()
        {
            _input.Press(Key.P, Key.F);
            _keys.TickWhileDown();

            Assert.Equal("SayYouAreDown", Done);
        }

        [Fact]
        public void AKeyWhileDown_IsAnsweredAsItGoesDown_NotWhileItIsHeld()
        {
            _input.Press(Key.P);
            _keys.TickWhileDown();
            _input.Hold(Key.P);
            _input.Press();
            _keys.TickWhileDown();
            _keys.TickWhileDown();

            Assert.Equal("SayYouAreDown", Done);
        }

        [Fact]
        public void WhileDown_TheOtherKeysOfTheTableRest()
        {
            _input.Press(Key.Period, Key.Right);
            _keys.TickWhileDown();

            Assert.Equal("SayYouAreDown", Done);
        }

        // ---- the movement keys ----

        [Theory]
        [InlineData(Key.W, true)]
        [InlineData(Key.A, true)]
        [InlineData(Key.S, true)]
        [InlineData(Key.D, true)]
        [InlineData(Key.Up, false)]
        [InlineData(Key.Space, false)]
        public void TheMovementKeys_AreWASD(Key key, bool expected)
        {
            _input.Hold(key);

            Assert.Equal(expected, _keys.MovementKeysHeld());
        }

        [Fact]
        public void NoKeyHeld_IsNoMovement()
        {
            Assert.False(_keys.MovementKeysHeld());
        }

        // ---- every key ----

        /// <summary>A key goes down with the given ones held, and comes up in the next frame, in a scene of its own.</summary>
        private static string Pressed(Key[] held, params Key[] keys) => Pressed(null, held, keys);

        private static string Pressed(bool? combat, Key[] held, params Key[] keys)
        {
            var scene = new SceneHotkeysTests(combat);
            scene._input.Hold(held);
            scene.Tick(keys);
            scene.Tick();
            return scene.Done;
        }

        /// <summary>The combat mode changes which of these keys the game hears, and not what they do here.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData(false)]
        [InlineData(true)]
        public void EveryKey_AloneWithShiftWithCtrlAndWithBoth(bool? combat)
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    "EqualsSign: ToggleTracking, BracketListUsed; Shift: SelectTracked, BracketListUsed; Ctrl+Shift: SelectTracked, BracketListUsed",
                    "Q: ReadEquipment",
                    "R: ViewKey",
                    "U: WeaponModeKey",
                    "P: PickUp",
                    "OpenBraces: PreviousTarget, BracketListUsed; Shift: PreviousCategory, BracketListUsed; Ctrl+Shift: PreviousCategory, BracketListUsed",
                    "CloseBraces: NextTarget, BracketListUsed; Shift: NextCategory, BracketListUsed; Ctrl+Shift: NextCategory, BracketListUsed",
                    "F: InteractKey",
                    "G: DropKey",
                    "SemiColon: PreviousInteractable",
                    "Apostrophe: NextInteractable",
                    "Tilde: nothing; Ctrl: ToggleCombatMode; Ctrl+Shift: ToggleCombatMode",
                    "Z: StanceKey",
                    "X: WeaponModeKey",
                    "B: WieldNextWeapon",
                    "M: TurnToPath, BracketListUsed; Ctrl: ToggleBeacon; Ctrl+Shift: ToggleBeacon",
                    "Comma: TurnToTarget, BracketListUsed",
                    "Period: RepeatTarget, BracketListUsed",
                    "Slash: Sweep everything; Shift: Sweep enemies; Ctrl+Shift: Sweep enemies",
                    "CapsLock: StanceKey",
                    "F1: OrderKey",
                    "F2: OrderKey",
                    "F3: OrderKey",
                    "F4: OrderKey",
                    "F5: OrderKey",
                    "F6: OrderKey",
                    "F7: OrderKey",
                    "F8: OrderKey",
                    "F9: OrderKey",
                    "Up: Look(0.0000, 0.0873, True); Shift: Look(0.0000, 0.0175, True); Ctrl: LevelView; Ctrl+Shift: LevelView",
                    "Left: Look(0.2618, 0.0000, False); Shift: Look(0.0873, 0.0000, False); Ctrl: LevelView; Ctrl+Shift: LevelView",
                    "Right: Look(-0.2618, 0.0000, False); Shift: Look(-0.0873, 0.0000, False); Ctrl: LevelView; Ctrl+Shift: LevelView",
                    "Down: Look(0.0000, -0.0873, True); Shift: Look(0.0000, -0.0175, True); Ctrl: LevelView; Ctrl+Shift: LevelView",
                },
                (key, held) => Pressed(combat, held, key));
        }

        [Fact]
        public void OfTwoKeysInOneFrame_TheFirstOfTheModsActs_AndTheFirstOfTheGames()
        {
            KeySweep.AssertTheFirstOfTwoActs(
                new[]
                {
                    Key.CloseBraces, Key.OpenBraces, Key.M, Key.Comma, Key.Period, Key.EqualsSign, Key.Slash,
                    Key.P, Key.Q, Key.B, Key.Apostrophe, Key.SemiColon, Key.Tilde,
                },
                (keys, held) => Pressed(held, keys));
            KeySweep.AssertTheFirstOfTwoActs(
                new[] { Key.F, Key.X, Key.U, Key.G, Key.Z, Key.CapsLock, Key.R, Key.F1, Key.F9 },
                (keys, held) => Pressed(held, keys));
        }

        /// <summary>What a key does while the player is down, with the given ones held, in a scene of its own.</summary>
        private static string PressedWhileDown(bool? combat, Key key, Key[] held)
        {
            var scene = new SceneHotkeysTests(combat);
            scene._input.Hold(held);
            scene._input.Press(key);
            scene._keys.TickWhileDown();
            return scene.Done;
        }

        [Theory]
        [InlineData(null)]
        [InlineData(false)]
        public void EveryKeyWhileDown_AloneAndWithModifiers(bool? combat)
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    "EqualsSign: SayYouAreDown",
                    "Q: SayYouAreDown",
                    "U: SayYouAreDown",
                    "P: SayYouAreDown",
                    "OpenBraces: SayYouAreDown",
                    "CloseBraces: SayYouAreDown",
                    "F: SayYouAreDown",
                    "G: SayYouAreDown",
                    "Tilde: nothing; Ctrl: ToggleCombatMode; Ctrl+Shift: ToggleCombatMode",
                    "X: SayYouAreDown",
                    "B: SayYouAreDown",
                    "M: SayYouAreDown",
                    "Comma: SayYouAreDown",
                    "Period: SayYouAreDown",
                    "Slash: SayYouAreDown",
                },
                (key, held) => PressedWhileDown(combat, key, held));
        }

        [Fact]
        public void EveryKeyWhileDown_InTheCombatMode_TheKeysOfTheFightToo()
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    "EqualsSign: SayYouAreDown",
                    "Q: SayYouAreDown",
                    "U: SayYouAreDown",
                    "I: SayYouAreDown",
                    "P: SayYouAreDown",
                    "OpenBraces: SayYouAreDown",
                    "CloseBraces: SayYouAreDown",
                    "F: SayYouAreDown",
                    "G: SayYouAreDown",
                    "H: SayYouAreDown",
                    "J: SayYouAreDown",
                    "K: SayYouAreDown",
                    "L: SayYouAreDown",
                    "Tilde: nothing; Ctrl: ToggleCombatMode; Ctrl+Shift: ToggleCombatMode",
                    "X: SayYouAreDown",
                    "B: SayYouAreDown",
                    "M: SayYouAreDown",
                    "Comma: SayYouAreDown",
                    "Period: SayYouAreDown",
                    "Slash: SayYouAreDown",
                    "Numpad7: SayYouAreDown",
                    "Numpad8: SayYouAreDown",
                    "Numpad9: SayYouAreDown",
                    "Numpad5: SayYouAreDown",
                    "Numpad0: SayYouAreDown",
                },
                (key, held) => PressedWhileDown(true, key, held));
        }

        [Fact]
        public void EveryKeyHeld_OnlyFourMoveThePlayer()
        {
            KeySweep.AssertEveryKey(
                new[] { "W: walks", "A: walks", "S: walks", "D: walks" },
                (key, held) =>
                {
                    var scene = new SceneHotkeysTests();
                    scene._input.Hold(held);
                    scene._input.Hold(key);
                    return scene._keys.MovementKeysHeld() ? "walks" : string.Empty;
                });
        }

        [Fact]
        public void EveryKeyForTheFocusPatch_OnlyFIsTheInteractKey()
        {
            KeySweep.AssertEveryKey(
                new[] { "F: interacts" },
                (key, held) =>
                {
                    var input = new FakeInputSource();
                    input.Hold(held);
                    input.Press(key);
                    return KeyTables.InteractKeyPressed(input) ? "interacts" : string.Empty;
                });
        }
    }
}
