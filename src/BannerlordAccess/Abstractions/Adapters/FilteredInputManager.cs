using TaleWorlds.Engine.InputSystem;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The filter itself (round 148): an object of the game's own interface that stands before
    /// the game's keyboard. It hands every question on to the object beneath it. What the game
    /// is told of a key, a judge decides, for as long as there is one.
    ///
    /// It is built on the engine's own class, though it answers for every member itself. The
    /// game lists the types of each module as it loads it, and leaves a module out whose types
    /// cannot all be made. An interface that a game update gave one more member would then
    /// silence the whole mod. Built like this, a member that the game adds has the engine's
    /// answer. And no member is written as the interface's own, by its full name: such a
    /// member keeps the type from being made once the game has taken it away. The tests hold
    /// both (KeyboardFilterTests), and that no member of today's interface is forgotten.
    /// </summary>
    internal sealed class FilteredInputManager : EngineInputManager, IInputManager
    {
        private readonly IInputManager _beneath;

        internal FilteredInputManager(IInputManager beneath, IKeyJudge judge)
        {
            _beneath = beneath;
            Judge = judge;
        }

        /// <summary>What the game asked for its keys before the filter came.</summary>
        internal IInputManager Beneath => _beneath;

        /// <summary>Who decides. None, and everything is handed on as it is: something else may stand in front of the filter by the time the mod takes it out, and then it stays where it is.</summary>
        internal IKeyJudge? Judge { get; set; }

        // ---- what is asked about one key ----

        public bool IsKeyPressed(InputKey key) => Tell(key, _beneath.IsKeyPressed(key));

        public bool IsKeyDown(InputKey key) => Tell(key, _beneath.IsKeyDown(key));

        public bool IsKeyDownImmediate(InputKey key) => Tell(key, _beneath.IsKeyDownImmediate(key));

        public bool IsKeyReleased(InputKey key) => Tell(key, _beneath.IsKeyReleased(key));

        /// <summary>How far a key is pressed: for a stick or a trigger of a controller, and for a game key on the keyboard too.</summary>
        public Vec2 GetKeyState(InputKey key)
        {
            Vec2 state = _beneath.GetKeyState(key);
            bool isPressed = state.x != 0f || state.y != 0f;
            return Tell(key, isPressed) == isPressed ? state : Vec2.Zero;
        }

        /// <summary>The game reads its keyboard anew, once in a frame: so this is where a frame begins for the judge.</summary>
        public void UpdateKeyData(byte[] keyData)
        {
            _beneath.UpdateKeyData(keyData);
            Judge?.NextFrame();
        }

        private bool Tell(InputKey key, bool keyboardSays)
        {
            IKeyJudge? judge = Judge;
            return judge == null ? keyboardSays : judge.Tell(GameInputSource.Of(key), keyboardSays);
        }

        // ---- everything else, handed on as it is ----

        public float GetMousePositionX() => _beneath.GetMousePositionX();

        public float GetMousePositionY() => _beneath.GetMousePositionY();

        public float GetMouseScrollValue() => _beneath.GetMouseScrollValue();

        public TaleWorlds.InputSystem.Input.ControllerTypes GetControllerType() => _beneath.GetControllerType();

        public bool IsMouseActive() => _beneath.IsMouseActive();

        public bool IsControllerConnected() => _beneath.IsControllerConnected();

        public bool IsAnyTouchActive() => _beneath.IsAnyTouchActive();

        public void PressKey(InputKey key) => _beneath.PressKey(key);

        public void ClearKeys() => _beneath.ClearKeys();

        public int GetVirtualKeyCode(InputKey key) => _beneath.GetVirtualKeyCode(key);

        public void SetClipboardText(string text) => _beneath.SetClipboardText(text);

        public string GetClipboardText() => _beneath.GetClipboardText();

        public float GetMouseMoveX() => _beneath.GetMouseMoveX();

        public float GetMouseMoveY() => _beneath.GetMouseMoveY();

        public float GetNormalizedMouseMoveX() => _beneath.GetNormalizedMouseMoveX();

        public float GetNormalizedMouseMoveY() => _beneath.GetNormalizedMouseMoveY();

        public float GetGyroX() => _beneath.GetGyroX();

        public float GetGyroY() => _beneath.GetGyroY();

        public float GetGyroZ() => _beneath.GetGyroZ();

        public float GetMouseSensitivity() => _beneath.GetMouseSensitivity();

        public float GetMouseDeltaZ() => _beneath.GetMouseDeltaZ();

        public Vec2 GetResolution() => _beneath.GetResolution();

        public Vec2 GetDesktopResolution() => _beneath.GetDesktopResolution();

        public void SetCursorPosition(int x, int y) => _beneath.SetCursorPosition(x, y);

        public void SetCursorFriction(float frictionValue) => _beneath.SetCursorFriction(frictionValue);

        public InputKey[] GetClickKeys() => _beneath.GetClickKeys();

        public new void SetRumbleEffect(
            float[] lowFrequencyLevels,
            float[] lowFrequencyDurations,
            int numLowFrequencyElements,
            float[] highFrequencyLevels,
            float[] highFrequencyDurations,
            int numHighFrequencyElements) => _beneath.SetRumbleEffect(
                lowFrequencyLevels,
                lowFrequencyDurations,
                numLowFrequencyElements,
                highFrequencyLevels,
                highFrequencyDurations,
                numHighFrequencyElements);

        public new void SetTriggerFeedback(
            byte leftTriggerPosition,
            byte leftTriggerStrength,
            byte rightTriggerPosition,
            byte rightTriggerStrength) => _beneath.SetTriggerFeedback(
                leftTriggerPosition,
                leftTriggerStrength,
                rightTriggerPosition,
                rightTriggerStrength);

        public new void SetTriggerWeaponEffect(
            byte leftStartPosition,
            byte leftEnd_position,
            byte leftStrength,
            byte rightStartPosition,
            byte rightEndPosition,
            byte rightStrength) => _beneath.SetTriggerWeaponEffect(
                leftStartPosition,
                leftEnd_position,
                leftStrength,
                rightStartPosition,
                rightEndPosition,
                rightStrength);

        public new void SetTriggerVibration(
            float[] leftTriggerAmplitudes,
            float[] leftTriggerFrequencies,
            float[] leftTriggerDurations,
            int numLeftTriggerElements,
            float[] rightTriggerAmplitudes,
            float[] rightTriggerFrequencies,
            float[] rightTriggerDurations,
            int numRightTriggerElements) => _beneath.SetTriggerVibration(
                leftTriggerAmplitudes,
                leftTriggerFrequencies,
                leftTriggerDurations,
                numLeftTriggerElements,
                rightTriggerAmplitudes,
                rightTriggerFrequencies,
                rightTriggerDurations,
                numRightTriggerElements);

        public new void SetLightbarColor(float red, float green, float blue) => _beneath.SetLightbarColor(red, green, blue);
    }
}
