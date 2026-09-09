using System;
using BannerlordAccess.Abstractions;
using HarmonyLib;
using TaleWorlds.InputSystem;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.MissionViews;

namespace BannerlordAccess.Hooks.HarmonyPatches
{
    /// <summary>
    /// The chosen nearby interactable becomes the game's own focus for the F press
    /// (round 87, user design: to choose one of them is to focus it for interacting with
    /// it). The interaction component recomputes the focus from the crosshair every
    /// frame (FocusTick) and then acts on it when the Action key is pressed
    /// (FocusStateCheckTick) — both from the main agent controller's tick, back to
    /// back, so nothing outside can replace the focus in between except a prefix on
    /// the second call. On the F frame, with a ring choice standing and the player
    /// not seated, the prefix hands the choice to the public SetCurrentFocusedObject;
    /// the game's own handler then sits, talks or uses through its own code
    /// (HandleStartUsingAction, Agent.OnUse — decompile-verified v1.4.8). No other
    /// frame is touched; the next FocusTick restores the crosshair focus.
    /// </summary>
    [HarmonyPatch(typeof(MissionMainAgentInteractionComponent), nameof(MissionMainAgentInteractionComponent.FocusStateCheckTick))]
    internal static class InteractionFocusPatches
    {
        /// <summary>Set by the mission behavior: the live ring choice for this F press, or null.</summary>
        internal static Func<NearbyInteractable?>? ChoiceProvider;

        private static bool _failureLogged;

        private static void Prefix(MissionMainAgentInteractionComponent __instance)
        {
            try
            {
                Func<NearbyInteractable?>? provider = ChoiceProvider;
                if (provider == null || !TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F))
                {
                    return;
                }

                Agent? main = Agent.Main;
                if (main == null || !main.IsActive() || main.IsUsingGameObject
                    || SubModule.Coordinator?.HasFocusedNavigation == true)
                {
                    return; // seated: F is the game's own stand-up; a screen up: F is not ours
                }

                NearbyInteractable? choice = provider();
                if (choice?.Focusable is IFocusable focusable)
                {
                    __instance.SetCurrentFocusedObject(focusable, choice.Machine as IFocusable, -1, isInteractable: true);
                    SubModule.Log.Debug($"Interaction focus handed to the game's F: {choice.Name}.");
                }
            }
            catch (Exception exception)
            {
                if (!_failureLogged)
                {
                    _failureLogged = true;
                    SubModule.Log.Error("Interaction focus prefix failed (further failures suppressed).", exception);
                }
            }
        }
    }
}
