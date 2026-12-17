using System;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// The keys of a scene (round 135, step 6 of the plan; read in the mission behavior
    /// until then): the bracket list and the path, the sweep and the beacon, the things
    /// within reach, the game's own keys where it says nothing, the arrows' look, and the
    /// keys that answer a player who is down. It says what each action asks of the scene,
    /// through ISceneKeyActions. Which key an action is on stands in the catalog,
    /// Services/SceneActions, and what the game does with that key in docs/KEYS.md. Keys
    /// come through the reader, so every rule here runs under the offline tests.
    ///
    /// One action of the mod's is asked for in a frame, the first of the list; then one of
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

        /// <summary>What a player who is down is told about: the actions of a body that stands.</summary>
        private static readonly KeyAction[] NotWhileDown =
        {
            SceneActions.NextTarget, SceneActions.NextCategory, SceneActions.PreviousTarget, SceneActions.PreviousCategory,
            SceneActions.TurnToPath, SceneActions.ToggleBeacon, SceneActions.TurnToTarget, SceneActions.RepeatTarget,
            SceneActions.Track, SceneActions.ChooseTracked, SceneActions.Sweep, SceneActions.SweepEnemies,
            SceneActions.PickUp, SceneActions.NextWeapon, SceneActions.ReadEquipment,
            SceneActions.Interact, SceneActions.Drop, SceneActions.WeaponMode,
        };

        private readonly KeyReader _keys;
        private readonly ISceneKeyActions _actions;
        private readonly FirstPressed _own;
        private readonly FirstPressed _ofTheGame;
        private readonly ArrowTurn _arrowTurn;
        private readonly HoldRepeatTracker _leftArrow = new HoldRepeatTracker(HoldDelaySeconds);
        private readonly HoldRepeatTracker _rightArrow = new HoldRepeatTracker(HoldDelaySeconds);
        private readonly HoldRepeatTracker _upArrow = new HoldRepeatTracker(HoldDelaySeconds);
        private readonly HoldRepeatTracker _downArrow = new HoldRepeatTracker(HoldDelaySeconds);
        private readonly HoldRepeatTracker _combatMode = new HoldRepeatTracker(HoldDelaySeconds);
        private bool _verticalHoldActive;

        /// <param name="arrowTurn">How far and how fast Left and Right turn: the options' two rows, read at every press.</param>
        internal SceneHotkeys(KeyReader keys, ISceneKeyActions actions, ArrowTurn arrowTurn)
        {
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
            _arrowTurn = arrowTurn ?? throw new ArgumentNullException(nameof(arrowTurn));

            // After an action of the bracket list, that list spoke last, so F acts on its target.
            Action OfTheBracketList(Action ask) => () =>
            {
                ask();
                actions.BracketListUsed();
            };

            _own = new FirstPressed(keys)
            {
                { SceneActions.NextTarget, OfTheBracketList(actions.NextTarget) },
                { SceneActions.NextCategory, OfTheBracketList(actions.NextCategory) },
                { SceneActions.PreviousTarget, OfTheBracketList(actions.PreviousTarget) },
                { SceneActions.PreviousCategory, OfTheBracketList(actions.PreviousCategory) },
                // User design (dynamic navigation): one key snaps onto the walkable PATH, the
                // next navmesh corner, the direction to actually walk, and another faces the
                // target in a straight line. So the player can follow the route or diverge at
                // will: guide, don't handhold.
                { SceneActions.TurnToPath, OfTheBracketList(actions.TurnToPath) },
                { SceneActions.ToggleBeacon, actions.ToggleBeacon },
                { SceneActions.TurnToTarget, OfTheBracketList(actions.TurnToTarget) },
                { SceneActions.RepeatTarget, OfTheBracketList(actions.RepeatTarget) },
                { SceneActions.Track, OfTheBracketList(actions.ToggleTracking) },
                { SceneActions.ChooseTracked, OfTheBracketList(actions.SelectTracked) },
                { SceneActions.Sweep, () => actions.Sweep(enemiesOnly: false) },
                { SceneActions.SweepEnemies, () => actions.Sweep(enemiesOnly: true) },
                { SceneActions.PickUp, actions.PickUp },
                { SceneActions.ReadEquipment, actions.ReadEquipment },
                { SceneActions.NextWeapon, actions.WieldNextWeapon },
                { SceneActions.NextInteractable, actions.NextInteractable },
                { SceneActions.PreviousInteractable, actions.PreviousInteractable },
            };

            // The game's own keys that otherwise fail in silence: F with nothing focused, the
            // mode keys, the drop with empty hands, the stance and camera keys, and the order
            // keys where there are no orders.
            _ofTheGame = new FirstPressed(keys)
            {
                { SceneActions.Interact, actions.InteractKey },
                { SceneActions.WeaponMode, actions.WeaponModeKey },
                { SceneActions.Drop, actions.DropKey },
                { SceneActions.Stance, actions.StanceKey },
                { SceneActions.View, actions.ViewKey },
                { SceneActions.Orders, actions.OrderKey },
            };
        }

        /// <summary>The keys of a player who stands, in a frame where the scene has the keys.</summary>
        internal void Tick(float dt)
        {
            bool switched = CombatModeKeyWentDown();
            if (!_own.Act() && switched)
            {
                _actions.ToggleCombatMode();
            }

            _ofTheGame.Act();
            LookKeys(dt);
        }

        /// <summary>
        /// The keys of a player who is down. Formation orders and the arrows keep working
        /// (the game allows commanding after a fall); only the keys of the player's own
        /// actions answer, once a frame. The keys of the fight answer too where the mod has
        /// them for itself, in the combat mode (round 148): the game would say nothing to them.
        /// The key of that mode works as it does for a player who stands.
        /// </summary>
        internal void TickWhileDown()
        {
            if (CombatModeKeyWentDown())
            {
                _actions.ToggleCombatMode();
            }
            else if (AKeyOfTheBodyWentDown())
            {
                _actions.SayYouAreDown();
            }
        }

        /// <summary>
        /// Whether the key of the combat mode began to be held: for this one key the engine hides
        /// the moment it goes down (the entry in the catalog has the story). Asked once in every
        /// frame in which the scene has the keys, so that a press held through a fall is one press.
        /// </summary>
        private bool CombatModeKeyWentDown() =>
            _combatMode.Update(_keys.IsHeld(SceneActions.ToggleCombatMode), dt: 0f).PressedEdge;

        private bool AKeyOfTheBodyWentDown()
        {
            foreach (KeyAction action in NotWhileDown)
            {
                if (_keys.WentDown(action))
                {
                    return true;
                }
            }

            foreach (KeyAction action in CombatHotkeys.Actions)
            {
                if (_keys.IsTheModsAlone(action) && _keys.WentDown(action))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether F, the game's interact key, went down in this frame. The focus patch asks it
        /// at the game's own moment, before the game acts on F, to hand over the chosen thing;
        /// the table's own F, later in the frame, gives a voice to what the game did not do.
        /// </summary>
        internal static bool InteractKeyPressed(KeyReader keys)
        {
            return keys.WentDown(SceneActions.Interact);
        }

        /// <summary>
        /// Whether one of the game's keys to walk is held, the ones it starts with. The scene
        /// takes it as a second witness beside the game's own movement input (round 94).
        /// </summary>
        internal bool MovementKeysHeld()
        {
            return _keys.IsHeld(SceneActions.Walk);
        }

        /// <summary>
        /// Keyboard look: an arrow press turns one fixed step; holding it keeps turning at
        /// a steady rate (Shift = fine steps and rate); Ctrl+arrow levels the view. Pitch
        /// is said on vertical presses and once more when a vertical hold ends, also where
        /// Ctrl went down before the arrow came up (round 146).
        /// </summary>
        private void LookKeys(float dt)
        {
            var left = _leftArrow.Update(_keys.IsHeld(SceneActions.TurnLeft), dt);
            var right = _rightArrow.Update(_keys.IsHeld(SceneActions.TurnRight), dt);
            var up = _upArrow.Update(_keys.IsHeld(SceneActions.TiltUp), dt);
            var down = _downArrow.Update(_keys.IsHeld(SceneActions.TiltDown), dt);

            bool verticalHoldEnded = _verticalHoldActive && (up.Released || down.Released);
            if (verticalHoldEnded)
            {
                _verticalHoldActive = false;
            }

            if (_keys.IsHeld(SceneActions.LevelView))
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

            bool finer = _keys.IsHeld(SceneActions.FinerView);
            float turnStep = finer ? _arrowTurn.FineStepRadians : _arrowTurn.StepRadians;
            float tiltStep = finer ? FineTiltStepRadians : TiltStepRadians;
            float turnRate = finer ? _arrowTurn.FineRateRadiansPerSecond : _arrowTurn.RateRadiansPerSecond;
            float tiltRate = finer ? FineTiltRatePerSecond : TiltRatePerSecond;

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
