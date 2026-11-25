using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The game's own interaction prompt for a focusable (round 92, user-approved): the
    /// two lines the sighted HUD shows over what the crosshair is on. The HUD
    /// (AgentInteractionInterfaceVM) asks the mission's
    /// MissionFocusableObjectInformationProvider.GetInteractionTexts — decompile-verified
    /// v1.5.7: mission logics' own callbacks first (the prison break's prisoner, corpse
    /// dragging), then the defaults for items, usable objects, machines, people, mounts
    /// and other agents — and re-judges a focused agent every tick as interactable while
    /// it is active or the talk rule passes; the same is passed here. The provider writes
    /// an item's action lines first and its name second, everything else name first;
    /// this reader hands both back name first. Each distinct raw prompt is logged once,
    /// so the field log shows exactly what the game wrote. Never cached.
    /// </summary>
    internal static class FocusPromptReader
    {
        /// <summary>The Action game key of CombatHotKeyCategory: the game's F, the key every prompt shows.</summary>
        private const string ActionHotKeyCategory = "CombatHotKeyCategory";

        private const int ActionHotKeyId = 13;

        /// <summary>The camera elevation the HUD passes when it re-judges a focused agent.</summary>
        private const float HudCameraElevation = -1000f;

        private const int LoggedCap = 256;

        private static readonly Regex KeyIconName = new Regex("InputKeys[\\\\/]([^\"\\\\/]+)\"", RegexOptions.Compiled);

        private static readonly HashSet<string> LoggedPrompts = new HashSet<string>(StringComparer.Ordinal);

        private static readonly HashSet<string> FailedTypes = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// The prompt's two parts, name first; false when the game shows no prompt for it
        /// (the provider found nothing to say, or the mission has no provider).
        /// </summary>
        public static bool TryRead(
            Agent requester, object focusable, bool isInteractable, LogService log, out string? identity, out string? action)
        {
            identity = null;
            action = null;
            if (!(focusable is IFocusable target))
            {
                return false;
            }

            try
            {
                MissionFocusableObjectInformationProvider? provider = Mission.Current?.FocusableObjectInformationProvider;
                if (provider == null)
                {
                    return false;
                }

                if (target is Agent agent)
                {
                    isInteractable = agent.IsActive() || requester.CanInteractWithAgent(agent, HudCameraElevation);
                }

                provider.GetInteractionTexts(requester, target, isInteractable, out FocusableObjectInformation information);
                if (!information.IsActive)
                {
                    return false;
                }

                string? primary = information.PrimaryInteractionText?.ToString();
                string? secondary = information.SecondaryInteractionText?.ToString();
                bool itemLayout = target is SpawnedItemEntity;
                identity = itemLayout ? secondary : primary;
                action = itemLayout ? primary : secondary;
                LogOnce($"Focus prompt for {target.GetType().Name}: '{primary}' / '{secondary}'.", log);
                return true;
            }
            catch (Exception exception)
            {
                string typeName = target.GetType().Name;
                if (FailedTypes.Count < LoggedCap && FailedTypes.Add(typeName))
                {
                    log.Error($"Reading the game's interaction prompt for {typeName} failed.", exception);
                }

                return false;
            }
        }

        /// <summary>
        /// The icon name of the key the game binds to its Action (F unless rebound), as
        /// HyperlinkTexts.GetKeyHyperlinkText writes it ("f"); null when unreadable, which
        /// leaves the key spoken.
        /// </summary>
        public static string? InteractKeyIcon(LogService log)
        {
            try
            {
                string keyId = HotKeyManager.GetHotKeyId(ActionHotKeyCategory, ActionHotKeyId);
                Match match = KeyIconName.Match(HyperlinkTexts.GetKeyHyperlinkText(keyId) ?? string.Empty);
                return match.Success ? match.Groups[1].Value : null;
            }
            catch (Exception exception)
            {
                if (FailedTypes.Add("InteractKey"))
                {
                    log.Error("Reading the game's interact key failed.", exception);
                }

                return null;
            }
        }

        /// <summary>
        /// The thing's own name where the game shows no prompt: its description, an item's
        /// name (a spawned weapon describes itself as null — decompile-verified), a usable
        /// object's own messages, a person's name.
        /// </summary>
        public static string? OwnName(object focusable, Agent? requester)
        {
            if (focusable is Agent agent)
            {
                return string.IsNullOrWhiteSpace(agent.Name) ? null : agent.Name;
            }

            if (!(focusable is IFocusable target))
            {
                return null;
            }

            string? text = target.GetDescriptionText(default, requester)?.ToString();
            if (!string.IsNullOrWhiteSpace(text))
            {
                return text;
            }

            if (target is SpawnedItemEntity spawnedItem)
            {
                string? itemName = spawnedItem.WeaponCopy.Item?.Name?.ToString();
                if (!string.IsNullOrWhiteSpace(itemName))
                {
                    return itemName;
                }
            }

            if (target is UsableMissionObject usable)
            {
                string? description = usable.DescriptionMessage?.ToString();
                return string.IsNullOrWhiteSpace(description) ? usable.ActionMessage?.ToString() : description;
            }

            return null;
        }

        private static void LogOnce(string line, LogService log)
        {
            if (LoggedPrompts.Count < LoggedCap && LoggedPrompts.Add(line))
            {
                log.Debug(line);
            }
        }
    }
}
