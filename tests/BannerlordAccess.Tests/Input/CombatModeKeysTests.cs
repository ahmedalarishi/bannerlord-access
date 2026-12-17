using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// Which keys a scene keeps from the game, every key of the keyboard one by one (round
    /// 148): by the owner's word seven in the combat mode, J, K, L, I and H with P and B, and
    /// Ctrl plus Tilde wherever the scene has the keys. Asked the way the filter asks it: the
    /// scene's tables have had their turn in a frame, the key goes down in the next, and the
    /// claims say whether the game sees it.
    /// </summary>
    public class CombatModeKeysTests
    {
        private const string TheSwitch = "Tilde: nothing; Ctrl: kept; Ctrl+Shift: kept";

        private static readonly string[] InTheMode =
        {
            "I: kept", "P: kept", "H: kept", "J: kept", "K: kept", "L: kept", TheSwitch, "B: kept",
        };

        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly KeyModes _modes = new KeyModes { Use = KeyModeUse.InUse };
        private readonly KeyClaims _claims;
        private readonly SceneHotkeys _scene;

        public CombatModeKeysTests()
        {
            _claims = KeyTables.Claims(_input);
            _scene = KeyTables.Scene(_input, new FakeSceneKeyActions(), new ArrowTurn(), _modes, _claims);
        }

        /// <summary>A frame of a player who stands: first the combat patch asks for the fight's keys, then the scene's table has its turn.</summary>
        private void Standing()
        {
            _claims.NextFrame();
            KeyTables.CombatKeysHeld(_input, _modes, _claims);
            _scene.Tick(1f / 60f);
        }

        /// <summary>A frame of a player who is down: the combat patch asks for nothing then.</summary>
        private void Down()
        {
            _claims.NextFrame();
            _scene.TickWhileDown();
        }

        private bool GameSeesPress(Key key)
        {
            _input.Press(key);
            _claims.NextFrame();
            return _claims.Tell(key, _input.IsKeyPressed(key));
        }

        private static string Kept(bool combat, Action<CombatModeKeysTests> frame, Key key, Key[] held, KeyModeUse use = KeyModeUse.InUse)
        {
            var scene = new CombatModeKeysTests();
            scene._modes.Use = use;
            scene._modes.Set(KeyMode.Combat, combat);
            frame(scene);
            scene._input.Hold(held);
            return scene.GameSeesPress(key) ? string.Empty : "kept";
        }

        [Fact]
        public void In_the_combat_mode_seven_keys_and_the_switch_are_kept_from_the_game()
        {
            KeySweep.AssertEveryKey(InTheMode, (key, held) => Kept(combat: true, scene => scene.Standing(), key, held));
        }

        [Fact]
        public void The_same_for_a_player_who_is_down()
        {
            KeySweep.AssertEveryKey(InTheMode, (key, held) => Kept(combat: true, scene => scene.Down(), key, held));
        }

        [Fact]
        public void Outside_the_combat_mode_only_the_switch_is()
        {
            KeySweep.AssertEveryKey(new[] { TheSwitch }, (key, held) => Kept(combat: false, scene => scene.Standing(), key, held));
            KeySweep.AssertEveryKey(new[] { TheSwitch }, (key, held) => Kept(combat: false, scene => scene.Down(), key, held));
        }

        /// <summary>Off equals today: the plan's first condition.</summary>
        [Theory]
        [InlineData("SwitchedOff")]
        [InlineData("NotAvailable")]
        public void Switched_off_or_not_available_no_key_is_kept(string use)
        {
            var modes = (KeyModeUse)Enum.Parse(typeof(KeyModeUse), use);

            KeySweep.AssertEveryKey(Array.Empty<string>(), (key, held) => Kept(combat: true, scene => scene.Standing(), key, held, modes));
            KeySweep.AssertEveryKey(Array.Empty<string>(), (key, held) => Kept(combat: true, scene => scene.Down(), key, held, modes));
        }

        /// <summary>A screen of the game has come up: nobody asks for the scene's keys, and the claims lapse by themselves.</summary>
        [Fact]
        public void When_the_scene_loses_the_keys_the_game_has_them_back()
        {
            _modes.Set(KeyMode.Combat, on: true);
            Standing();
            for (int frame = 0; frame < KeyClaims.FramesAClaimHolds; frame++)
            {
                _claims.NextFrame();
            }

            foreach (Key key in new[] { Key.J, Key.K, Key.L, Key.I, Key.H, Key.P, Key.B })
            {
                Assert.True(GameSeesPress(key), key.ToString());
                _input.ReleaseAll();
            }
        }
    }
}
