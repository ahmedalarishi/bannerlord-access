using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// Takes the keyboard from the game for a screen of the mod's own, and pauses a
    /// running game meanwhile (round 110). Game-facing: manual-test territory, with an
    /// unattended check at the main menu (tools\smoke-start.ps1 -Options).
    ///
    /// It does what the game's own dialogs do, call for call (GauntletQueryManager and
    /// MissionGauntletEscapeMenuBase, decompiled v1.5.7):
    ///
    ///  - The keyboard. The game hands the keys to one layer in a frame, the focused
    ///    one (ScreenManager.EarlyUpdate gives InputType.Key to ScreenManager.FocusedLayer
    ///    alone), and only the top screen's layers and the global layers take part. A
    ///    global layer therefore takes the keys over any screen: it is added
    ///    (AddGlobalLayer), marked a focus layer, given input restrictions, and focused
    ///    (TrySetFocus). The mod's layer is nothing but that: it draws nothing.
    ///  - The mouse. The layer answers the hit test, so buttons and wheel stop at it too.
    ///  - The pause. Where a game is running and is not paused already: the active game
    ///    state is asked to idle (RegisterActiveStateDisableRequest) and the engine is
    ///    paused (MBCommon.PauseGameEngine). A game somebody else paused is left paused
    ///    when the mod's screen closes: only what was taken is given back.
    ///
    /// The layer exists only while it is held. With the mod's screen closed there is
    /// nothing of this in the game: no layer, no pause, nothing to tick.
    ///
    /// Its order is under the game's dialogs (19300) and above everything else. A dialog
    /// of the game can therefore come up over the mod's screen and take the keys, as it
    /// can over any screen; when it closes the mod's layer has them again (Keep). And
    /// while a dialog is up already, the mod's screen does not open at all.
    /// </summary>
    internal sealed class GameModalHost : IModalHost
    {
        internal const string LayerName = "BannerlordAccessModal";

        internal const int LayerOrder = 19000;

        /// <summary>A layer with nothing on it: it is there to be the focused one, and to stop the mouse.</summary>
        private sealed class KeysLayer : ScreenLayer
        {
            public KeysLayer()
                : base(LayerName, LayerOrder)
            {
            }

            public override bool HitTest() => true;

            public override bool FocusTest() => true;
        }

        private sealed class Holder : GlobalLayer
        {
            public Holder(ScreenLayer layer)
            {
                Layer = layer;
            }
        }

        private readonly LogService _log;
        private Holder? _holder;
        private GameStateManager? _idledStateAt;
        private bool _pausedEngine;
        private bool _lossLogged;

        public GameModalHost(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public bool IsHeld => _holder != null;

        public bool HasKeyboard => _holder != null && ScreenManager.FocusedLayer == _holder.Layer;

        public bool TryTake(out string? refusal)
        {
            refusal = null;
            if (_holder != null)
            {
                return true;
            }

            Holder? holder = null;
            try
            {
                // Not during a load: the game state that is loading would be made to
                // idle by the pause, and the load would stand still until the screen closed.
                if (ScreenManager.TopScreen == null || TaleWorlds.Engine.LoadingWindow.IsLoadingWindowActive)
                {
                    refusal = "The options cannot open while the game is loading.";
                    return false;
                }

                string before = ScreenManager.FocusedLayer?.Name ?? "nothing";
                holder = new Holder(new KeysLayer());
                ScreenLayer layer = holder.Layer;
                ScreenManager.AddGlobalLayer(holder, isFocusable: true);
                layer.IsFocusLayer = true;
                layer.InputRestrictions.SetInputRestrictions();
                ScreenManager.TrySetFocus(layer);
                if (ScreenManager.FocusedLayer != layer)
                {
                    // Something of the game's with a higher claim keeps the keys: a dialog.
                    string keptBy = ScreenManager.FocusedLayer?.Name ?? "nothing";
                    Remove(holder);
                    _log.Info($"The keyboard could not be taken: the game's layer '{keptBy}' keeps it.");
                    refusal = "A dialog of the game has the keyboard. Close it first.";
                    return false;
                }

                _holder = holder;
                _lossLogged = false;
                Pause();
                _log.Info(
                    $"The keyboard is taken from the game's layer '{before}' for a screen of the mod"
                    + (_pausedEngine ? "; the game is paused." : "; nothing was paused."));
                return true;
            }
            catch (Exception exception)
            {
                _log.Error("Taking the keyboard for a screen of the mod failed; whatever was taken is given back.", exception);
                if (_holder == null && holder != null)
                {
                    _holder = holder; // so that Release undoes what was done to it
                }

                Release();
                refusal = "The options cannot open right now.";
                return false;
            }
        }

        public bool Keep()
        {
            Holder? holder = _holder;
            if (holder == null)
            {
                return false;
            }

            try
            {
                ScreenLayer layer = holder.Layer;
                ScreenLayer? focused = ScreenManager.FocusedLayer;
                if (focused != layer)
                {
                    if (focused != null && focused.InputRestrictions.Order > layer.InputRestrictions.Order)
                    {
                        // A dialog of the game came up over the mod's screen. It has the
                        // keys until it closes; the mod's screen stays where it is.
                        return true;
                    }

                    layer.IsFocusLayer = true;
                    ScreenManager.TrySetFocus(layer);
                    if (ScreenManager.FocusedLayer != layer)
                    {
                        if (!_lossLogged)
                        {
                            _lossLogged = true;
                            _log.Warn($"The mod's layer lost the keyboard to '{ScreenManager.FocusedLayer?.Name ?? "nothing"}' and could not take it back.");
                        }

                        Release();
                        return false;
                    }
                }

                // A dialog of the game that paused the game unpauses it as it closes,
                // whoever had paused it before: the mod's pause is put back.
                if (_pausedEngine && !MBCommon.IsPaused)
                {
                    MBCommon.PauseGameEngine();
                }

                return true;
            }
            catch (Exception exception)
            {
                _log.Error("Keeping the keyboard for a screen of the mod failed; it is given back.", exception);
                Release();
                return false;
            }
        }

        public void Release()
        {
            Holder? holder = _holder;
            _holder = null;
            try
            {
                Unpause();
            }
            catch (Exception exception)
            {
                _log.Error("Undoing the mod's pause failed.", exception);
            }

            if (holder == null)
            {
                return;
            }

            try
            {
                Remove(holder);
                _log.Info($"The keyboard is given back; the game's layer '{ScreenManager.FocusedLayer?.Name ?? "nothing"}' has it.");
            }
            catch (Exception exception)
            {
                _log.Error("Giving the keyboard back to the game failed.", exception);
            }
        }

        /// <summary>
        /// Pauses a running game, as a pausing dialog of the game does. Not at the main
        /// menu, where no game runs, and not a game that is paused already: that pause is
        /// somebody else's, and so is its end.
        /// </summary>
        private void Pause()
        {
            Game? game = Game.Current;
            if (game == null || game.GameStateManager == null || MBCommon.IsPaused)
            {
                return;
            }

            game.GameStateManager.RegisterActiveStateDisableRequest(this);
            _idledStateAt = game.GameStateManager;
            MBCommon.PauseGameEngine();
            _pausedEngine = true;
        }

        /// <summary>
        /// Undoes the mod's own pause, both halves. The engine's half is undone whatever
        /// becomes of the other: a game left paused is the one thing this must never do.
        /// </summary>
        private void Unpause()
        {
            GameStateManager? manager = _idledStateAt;
            bool engine = _pausedEngine;
            _idledStateAt = null;
            _pausedEngine = false;
            try
            {
                manager?.UnregisterActiveStateDisableRequest(this);
            }
            finally
            {
                if (engine)
                {
                    MBCommon.UnPauseGameEngine();
                }
            }
        }

        private static void Remove(Holder holder)
        {
            ScreenLayer layer = holder.Layer;
            layer.InputRestrictions.ResetInputRestrictions();
            layer.IsFocusLayer = false;
            ScreenManager.TryLoseFocus(layer);
            ScreenManager.RemoveGlobalLayer(holder, finalizeLayer: true);
        }
    }
}
