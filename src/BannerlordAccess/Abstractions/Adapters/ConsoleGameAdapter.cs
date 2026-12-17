using System;
using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The game behind the mod's console (round 149), read from its code, v1.5.7.
    ///
    /// Most commands are the game's managed methods, and the engine calls them with no catch
    /// around: what one throws goes into native code. So such a command is called here, where
    /// the console catches it, and only the engine's own commands are handed to the engine.
    /// </summary>
    internal sealed class ConsoleGameAdapter : IConsoleGame
    {
        /// <summary>The game's word for a button that closes.</summary>
        private const string CloseText = "{=yQtzabbe}Close";

        /// <summary>The engine hands its commands out one by one, and begins anew after the last. This ends the walk should it never come round.</summary>
        private const int MostCommands = 5000;

        private readonly LogService _log;

        internal ConsoleGameAdapter(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public bool HasADialogUp => InformationManager.IsAnyInquiryActive();

        public void OpenTheWindow(string title, string text, Action closedByThePlayer) =>
            ReflectionAccess.Guard(_log, "opening the console's dialog", false, () =>
            {
                InformationManager.ShowTextInquiry(
                    new TextInquiryData(
                        title,
                        text,
                        isAffirmativeOptionShown: false,
                        isNegativeOptionShown: true,
                        affirmativeText: string.Empty,
                        negativeText: new TextObject(CloseText).ToString(),
                        affirmativeAction: null,
                        negativeAction: closedByThePlayer),
                    // As it closes, the game's dialog ends the pause it asked for, whoever had
                    // paused before. So it asks only where nobody has.
                    pauseGameActiveState: Game.Current != null && !MBCommon.IsPaused);
                return true;
            });

        public void CloseTheWindow() =>
            ReflectionAccess.Guard(_log, "closing the console's dialog", false, () =>
            {
                InformationManager.HideInquiry();
                return true;
            });

        public string? Run(string command)
        {
            string[] nameAndRest = command.Split(new[] { ' ' }, 2);
            return CommandLineFunctionality.HasFunctionForCommand(nameAndRest[0])
                ? CommandLineFunctionality.CallFunction(nameAndRest[0], nameAndRest.Length > 1 ? nameAndRest[1].Trim() : string.Empty, out _)
                : Utilities.ExecuteCommandLineCommand(command);
        }

        public IReadOnlyList<string> WhatFits(string typed) =>
            ReflectionAccess.Guard<IReadOnlyList<string>>(_log, "the console's commands", Array.Empty<string>(), () =>
            {
                var commands = new List<string>();
                while (commands.Count < MostCommands)
                {
                    string command = Utilities.GetPossibleCommandLineStartingWith(typed, commands.Count);
                    if (string.IsNullOrEmpty(command) || (commands.Count > 0 && command == commands[0]))
                    {
                        break;
                    }

                    commands.Add(command);
                }

                return commands;
            });
    }
}
