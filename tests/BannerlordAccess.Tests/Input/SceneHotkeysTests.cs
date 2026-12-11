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
    /// who is down. The scene's own work is a fake that writes down what was asked.
    /// </summary>
    public class SceneHotkeysTests
    {
        private const float Frame = 1f / 60f;

        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeSceneKeyActions _actions = new FakeSceneKeyActions();
        private readonly ArrowTurn _arrowTurn = new ArrowTurn();
        private readonly SceneHotkeys _keys;

        public SceneHotkeysTests()
        {
            _keys = new SceneHotkeys(_input, _actions, _arrowTurn);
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
        public void AKeyOfTheModAsksForItsAction(Key key, Key? modifier, string expected)
        {
            if (modifier.HasValue)
            {
                _input.Hold(modifier.Value);
            }

            Tick(key);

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

        [Theory]
        [InlineData(Key.CloseBraces, "NextTarget, BracketListUsed")]
        [InlineData(Key.OpenBraces, "PreviousTarget, BracketListUsed")]
        [InlineData(Key.M, "TurnToPath, BracketListUsed")]
        [InlineData(Key.Comma, "TurnToTarget, BracketListUsed")]
        [InlineData(Key.Period, "RepeatTarget, BracketListUsed")]
        [InlineData(Key.EqualsSign, "ToggleTracking, BracketListUsed")]
        [InlineData(Key.Slash, "Sweep everything")]
        [InlineData(Key.P, "PickUp")]
        [InlineData(Key.Q, "ReadEquipment")]
        [InlineData(Key.B, "WieldNextWeapon")]
        [InlineData(Key.Apostrophe, "NextInteractable")]
        [InlineData(Key.SemiColon, "PreviousInteractable")]
        [InlineData(Key.F, "InteractKey")]
        [InlineData(Key.X, "WeaponModeKey")]
        [InlineData(Key.U, "WeaponModeKey")]
        [InlineData(Key.G, "DropKey")]
        [InlineData(Key.Z, "StanceKey")]
        [InlineData(Key.CapsLock, "StanceKey")]
        [InlineData(Key.R, "ViewKey")]
        [InlineData(Key.F1, "OrderKey")]
        public void AKeyActsOnceAsItGoesDown_NotWhileItIsHeld(Key key, string expected)
        {
            Tick(key);
            _input.Hold(key);
            TickHeld(Frame);
            TickHeld(Frame);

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
        public void AKeyOfTheGameIsHanded_On(Key key, string expected)
        {
            Tick(key);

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

            Assert.Equal(expected, SceneHotkeys.InteractKeyPressed(_input));
        }

        [Fact]
        public void TheFocusPatch_HearsFOnlyInTheFrameItWentDown()
        {
            _input.Press(Key.F);
            Assert.True(SceneHotkeys.InteractKeyPressed(_input));

            _input.Hold(Key.F);
            _input.Press();
            Assert.False(SceneHotkeys.InteractKeyPressed(_input));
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
            for (int frame = 0; frame < 6; frame++)
            {
                TickHeld(0.1f);
            }

            Assert.Equal("Look(-0.0873, 0.0000, False), Look(-0.0175, 0.0000, False), Look(-0.0349, 0.0000, False)", Done);
        }

        [Fact]
        public void AnArrowLetGo_AfterATurnHeld_SaysNothing()
        {
            _input.Hold(Key.Left);
            for (int frame = 0; frame < 6; frame++)
            {
                TickHeld(0.1f);
            }

            int before = _actions.Done.Count;
            _input.ReleaseAll();
            TickHeld(0.1f);

            Assert.Equal(before, _actions.Done.Count);
        }

        [Fact]
        public void UpHeld_TiltsAtTheRate_AndTheTiltIsSaidOnceMoreWhenLetGo()
        {
            _input.Hold(Key.Up);
            for (int frame = 0; frame < 5; frame++)
            {
                TickHeld(0.1f);
            }

            _input.ReleaseAll();
            TickHeld(0.1f);

            Assert.Equal("Look(0.0000, 0.0873, True), Look(0.0000, 0.0175, False), Look(0.0000, 0.0000, True)", Done);
        }

        [Fact]
        public void UpHeldWithShift_TiltsAtTheFineRate()
        {
            // One degree, then five degrees a second.
            _input.Hold(Key.LeftShift, Key.Up);
            for (int frame = 0; frame < 5; frame++)
            {
                TickHeld(0.1f);
            }

            _input.ReleaseAll();
            TickHeld(0.1f);

            Assert.Equal("Look(0.0000, 0.0175, True), Look(0.0000, 0.0044, False), Look(0.0000, 0.0000, True)", Done);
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
            for (int frame = 0; frame < 6; frame++)
            {
                TickHeld(0.1f);
            }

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
        public void AnyOtherKeyWhileDown_IsLeftAlone(Key key)
        {
            _input.Press(key);
            _keys.TickWhileDown();

            Assert.Equal(string.Empty, Done);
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
    }
}
