using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// The keys of a scene (round 135, step 6 of the plan; read in the mission behavior
    /// until then): the bracket list and the path, the sweep and the beacon, the things
    /// within reach, the game's own keys where it says nothing, the arrows' look, and the
    /// keys that answer a player who is down. It decides which key means what and hands
    /// each to the scene through ISceneKeyActions. Keys come through the input seam, so
    /// every rule here runs under the offline tests. Players find the keys at the end of
    /// PLAYING.md, and docs/KEYS.md says what the game itself does with each.
    ///
    /// One key of the mod's acts in a frame, the first of the table's order; then one of
    /// the game's; then the arrows. The scene calls this only while it has the keys: no
    /// screen of the game is up.
    /// </summary>
    internal sealed class SceneHotkeys
    {
        // Up and Down: five degrees a press, one with Shift; held, twenty degrees a
        // second, five with Shift. Left and Right are the player's choice since round 111
        // (Services/ArrowTurn).
        private const float TiltStepRadians = 0.0872665f;
        private const float FineTiltStepRadians = 0.0174533f;
        private const float TiltRatePerSecond = 0.3490659f;
        private const float FineTiltRatePerSecond = 0.0872665f;

        // Holding an arrow keeps turning after the first step (user request round 6).
        private const float HoldDelaySeconds = 0.35f;

        /// <summary>The game's interact key, read by the table and by the focus patch.</summary>
        private const Key InteractKey = Key.F;

        /// <summary>The keys of an action that answer a player who is down.</summary>
        private static readonly Key[] DownKeys =
        {
            Key.CloseBraces, Key.OpenBraces, Key.M, Key.Comma, Key.Period, Key.EqualsSign, Key.Slash,
            Key.P, Key.B, Key.Q, InteractKey, Key.G, Key.X, Key.U,
        };

        /// <summary>The game's keys of the battle orders.</summary>
        private static readonly Key[] OrderKeys =
        {
            Key.F1, Key.F2, Key.F3, Key.F4, Key.F5, Key.F6, Key.F7, Key.F8, Key.F9,
        };

        private readonly IInputSource _input;
        private readonly ISceneKeyActions _actions;
        private readonly ArrowTurn _arrowTurn;
        private readonly HoldRepeatTracker _leftArrow = new HoldRepeatTracker(HoldDelaySeconds);
        private readonly HoldRepeatTracker _rightArrow = new HoldRepeatTracker(HoldDelaySeconds);
        private readonly HoldRepeatTracker _upArrow = new HoldRepeatTracker(HoldDelaySeconds);
        private readonly HoldRepeatTracker _downArrow = new HoldRepeatTracker(HoldDelaySeconds);
        private bool _verticalHoldActive;

        /// <param name="arrowTurn">How far and how fast Left and Right turn: the options' two rows, read at every press.</param>
        internal SceneHotkeys(IInputSource input, ISceneKeyActions actions, ArrowTurn arrowTurn)
        {
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
            _arrowTurn = arrowTurn ?? throw new ArgumentNullException(nameof(arrowTurn));
        }

        /// <summary>The keys of a player who stands, in a frame where the scene has the keys.</summary>
        internal void Tick(float dt)
        {
            bool shiftHeld = _input.IsKeyDown(Key.LeftShift) || _input.IsKeyDown(Key.RightShift);
            bool controlHeld = _input.IsKeyDown(Key.LeftControl) || _input.IsKeyDown(Key.RightControl);

            if (_input.IsKeyPressed(Key.CloseBraces))
            {
                if (shiftHeld)
                {
                    _actions.NextCategory();
                }
                else
                {
                    _actions.NextTarget();
                }

                _actions.BracketListUsed();
            }
            else if (_input.IsKeyPressed(Key.OpenBraces))
            {
                if (shiftHeld)
                {
                    _actions.PreviousCategory();
                }
                else
                {
                    _actions.PreviousTarget();
                }

                _actions.BracketListUsed();
            }
            else if (_input.IsKeyPressed(Key.M))
            {
                if (controlHeld)
                {
                    // Ctrl plus M: the path beacon's switch (round 108). M is no key of
                    // the game's in a mission, with or without Ctrl.
                    _actions.ToggleBeacon();
                }
                else
                {
                    // User design (dynamic navigation): M snaps onto the walkable PATH,
                    // the next navmesh corner, the direction to actually walk. The straight
                    // line to the target lives on Comma (M's former role), so the player
                    // can follow the route or diverge at will: guide, don't handhold.
                    _actions.TurnToPath();
                    _actions.BracketListUsed();
                }
            }
            else if (_input.IsKeyPressed(Key.Comma))
            {
                _actions.TurnToTarget();
                _actions.BracketListUsed();
            }
            else if (_input.IsKeyPressed(Key.Period))
            {
                _actions.RepeatTarget();
                _actions.BracketListUsed();
            }
            else if (_input.IsKeyPressed(Key.EqualsSign))
            {
                // The tracking key (round 109). The user asked for Backspace, which is the
                // game's own "view orders" key in every mission with battle orders
                // (MissionOrderHotkeyCategory, game key 68, read by GauntletOrderUIHandler):
                // it would have opened the order menu at every press in a battle. Equals is
                // the key beside it and is bound by nothing in the game (v1.5.7: every
                // hotkey category and every raw key read in the decompiled assemblies).
                if (shiftHeld)
                {
                    _actions.SelectTracked();
                }
                else
                {
                    _actions.ToggleTracking();
                }

                _actions.BracketListUsed();
            }
            else if (_input.IsKeyPressed(Key.Slash))
            {
                // The sweep (round 111, step 3 of the sound engine): what is around the
                // player, as sound. Everything, or with Shift the enemies only (round 121,
                // the owner's word, for now). Slash is bound by nothing in the game
                // (v1.5.7: every hotkey category and every raw key read in the decompiled
                // assemblies); the mod's own use of it, panel focus, needs a screen that
                // has the keys, and this table is read only while none has.
                _actions.Sweep(enemiesOnly: shiftHeld);
            }
            else if (_input.IsKeyPressed(Key.P))
            {
                _actions.PickUp();
            }
            else if (_input.IsKeyPressed(Key.Q))
            {
                _actions.ReadEquipment();
            }
            else if (_input.IsKeyPressed(Key.B))
            {
                _actions.WieldNextWeapon();
            }
            else if (_input.IsKeyPressed(Key.Apostrophe))
            {
                _actions.NextInteractable();
            }
            else if (_input.IsKeyPressed(Key.SemiColon))
            {
                _actions.PreviousInteractable();
            }

            GameKeys();
            LookKeys(dt, shiftHeld, controlHeld);
        }

        /// <summary>
        /// The keys of a player who is down. Formation orders and the arrows keep working
        /// (the game allows commanding after a fall); only the keys of the player's own
        /// actions answer, once a frame.
        /// </summary>
        internal void TickWhileDown()
        {
            foreach (Key key in DownKeys)
            {
                if (_input.IsKeyPressed(key))
                {
                    _actions.SayYouAreDown();
                    return;
                }
            }
        }

        /// <summary>
        /// Whether F, the game's interact key, went down in this frame. The focus patch asks it
        /// at the game's own moment, before the game acts on F, to hand over the chosen thing;
        /// the table's own F, later in the frame, gives a voice to what the game did not do.
        /// </summary>
        internal static bool InteractKeyPressed(IInputSource input)
        {
            return input.IsKeyPressed(InteractKey);
        }

        /// <summary>
        /// Whether a default movement key is held: W, A, S or D. The scene takes it as a
        /// second witness beside the game's own movement input (round 94).
        /// </summary>
        internal bool MovementKeysHeld()
        {
            return _input.IsKeyDown(Key.W) || _input.IsKeyDown(Key.A) || _input.IsKeyDown(Key.S) || _input.IsKeyDown(Key.D);
        }

        /// <summary>
        /// The game's own keys that otherwise fail in silence: F with nothing focused, the
        /// mode keys X and U, G with empty hands, the stance and camera keys, and the order
        /// keys where there are no orders. One a frame.
        /// </summary>
        private void GameKeys()
        {
            if (_input.IsKeyPressed(InteractKey))
            {
                _actions.InteractKey();
            }
            else if (_input.IsKeyPressed(Key.X) || _input.IsKeyPressed(Key.U))
            {
                _actions.WeaponModeKey();
            }
            else if (_input.IsKeyPressed(Key.G))
            {
                _actions.DropKey();
            }
            else if (_input.IsKeyPressed(Key.Z) || _input.IsKeyPressed(Key.CapsLock))
            {
                _actions.StanceKey();
            }
            else if (_input.IsKeyPressed(Key.R))
            {
                _actions.ViewKey();
            }
            else if (AnyPressed(OrderKeys))
            {
                _actions.OrderKey();
            }
        }

        private bool AnyPressed(Key[] keys)
        {
            foreach (Key key in keys)
            {
                if (_input.IsKeyPressed(key))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Keyboard look: an arrow press turns one fixed step; holding it keeps turning at
        /// a steady rate (Shift = fine steps and rate); Ctrl+arrow levels the view. Pitch
        /// is said on vertical presses and once more when a vertical hold ends, also where
        /// Ctrl went down before the arrow came up (round 146).
        /// </summary>
        private void LookKeys(float dt, bool shiftHeld, bool controlHeld)
        {
            var left = _leftArrow.Update(_input.IsKeyDown(Key.Left), dt);
            var right = _rightArrow.Update(_input.IsKeyDown(Key.Right), dt);
            var up = _upArrow.Update(_input.IsKeyDown(Key.Up), dt);
            var down = _downArrow.Update(_input.IsKeyDown(Key.Down), dt);

            bool verticalHoldEnded = _verticalHoldActive && (up.Released || down.Released);
            if (verticalHoldEnded)
            {
                _verticalHoldActive = false;
            }

            if (controlHeld)
            {
                if (left.PressedEdge || right.PressedEdge || up.PressedEdge || down.PressedEdge)
                {
                    _actions.LevelView();
                }
                else if (verticalHoldEnded)
                {
                    _actions.Look(0f, 0f, sayPitch: true);
                }

                return;
            }

            float turnStep = shiftHeld ? _arrowTurn.FineStepRadians : _arrowTurn.StepRadians;
            float tiltStep = shiftHeld ? FineTiltStepRadians : TiltStepRadians;
            float turnRate = shiftHeld ? _arrowTurn.FineRateRadiansPerSecond : _arrowTurn.RateRadiansPerSecond;
            float tiltRate = shiftHeld ? FineTiltRatePerSecond : TiltRatePerSecond;

            // The game's bearing DECREASES turning right: MissionScreen applies mouse-right
            // as a negative bearing delta (num10 = (0f - mouseX) * sensitivity) and
            // RotationZ = atan2(-x, y) puts east at -90 (both decompile-verified v1.4.8).
            // The original signs here were mirrored (right arrow physically turned LEFT),
            // and it stayed hidden because the spoken left/right words agreed with the
            // arrows, keeping every follow-the-degrees loop self-consistent. In the
            // game, steering by path degrees exposed it against the real world.
            float bearingDelta = 0f;
            if (right.PressedEdge)
            {
                bearingDelta -= turnStep;
            }

            if (left.PressedEdge)
            {
                bearingDelta += turnStep;
            }

            bearingDelta += (left.ContinuousSeconds - right.ContinuousSeconds) * turnRate;

            float tiltDelta = 0f;
            if (up.PressedEdge)
            {
                tiltDelta += tiltStep;
            }

            if (down.PressedEdge)
            {
                tiltDelta -= tiltStep;
            }

            tiltDelta += (up.ContinuousSeconds - down.ContinuousSeconds) * tiltRate;

            if (up.ContinuousSeconds > 0f || down.ContinuousSeconds > 0f)
            {
                _verticalHoldActive = true;
            }

            bool announcePitch = up.PressedEdge || down.PressedEdge || verticalHoldEnded;
            if (bearingDelta != 0f || tiltDelta != 0f || announcePitch)
            {
                _actions.Look(bearingDelta, tiltDelta, announcePitch);
            }
        }
    }
}
