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
    /// the second call. On the F frame, with a ring choice standing, the prefix hands
    /// the choice to the public SetCurrentFocusedObject; the game's own handler then
    /// sits, talks or uses through its own code (HandleStartUsingAction, Agent.OnUse —
    /// decompile-verified). No other frame is touched; the next FocusTick restores the
    /// crosshair focus.
    /// Seated (round 89): FocusStateCheckTick stands the player up on F unless the
    /// focus is a PERSON and the used point is a StandingPoint whose
    /// PlayerStopsUsingWhenInteractsWithOther is false — chairs and animation points
    /// (decompile-verified v1.5.7) — in which case F talks from the seat. The tavern
    /// board game needs exactly that: the host offers a game only to a player already
    /// seated at the board. So while seated in such a seat, a person the ring chose is
    /// handed over; anything else leaves F to the game's own stand-up.
    /// Round 95: the seat itself, chosen for its "Get Up", is handed over too. With a
    /// thing in focus that is not a person, FocusStateCheckTick stops the use — the
    /// stand-up — even when the crosshair rests on someone F would otherwise talk to.
    /// A horse is handed over like a person: Agent.OnUse mounts or dismounts.
    /// </summary>
    [HarmonyPatch(typeof(MissionMainAgentInteractionComponent), nameof(MissionMainAgentInteractionComponent.FocusStateCheckTick))]
    internal static class InteractionFocusPatches
    {
        /// <summary>
        /// Set by the mission behavior: the live ring choice for this F press, or null.
        /// The argument says the player is seated where talking works: only a person or
        /// the seat itself is handed over then.
        /// </summary>
        internal static Func<bool, NearbyInteractable?>? ChoiceProvider;

        private static bool _failureLogged;

        /// <summary>The game's own rule: F from this seat talks to a focused person instead of standing up.</summary>
        internal static bool SeatAllowsTalking(Agent player)
        {
            return player.CurrentlyUsedGameObject is StandingPoint { PlayerStopsUsingWhenInteractsWithOther: false };
        }

        private static void Prefix(MissionMainAgentInteractionComponent __instance)
        {
            try
            {
                Func<bool, NearbyInteractable?>? provider = ChoiceProvider;
                if (provider == null || !TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F))
                {
                    return;
                }

                Agent? main = Agent.Main;
                if (main == null || !main.IsActive() || SubModule.Coordinator?.HasFocusedNavigation == true)
                {
                    return; // a screen up: F is not ours
                }

                bool seated = main.IsUsingGameObject;
                if (seated && !SeatAllowsTalking(main))
                {
                    return; // F is the game's own stand-up from this point
                }

                NearbyInteractable? choice = provider(seated);
                if (choice?.Focusable is IFocusable focusable)
                {
                    __instance.SetCurrentFocusedObject(focusable, choice.Machine as IFocusable, -1, isInteractable: true);
                    SubModule.Log.Debug($"Interaction focus handed to the game's F{(seated ? " from the seat" : string.Empty)}: {choice.Name}.");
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
