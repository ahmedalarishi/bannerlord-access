using System;
using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// What the mod's console needs of the game (round 149): its commands, and its dialog for
    /// a text, which is the console's window. The dialog's field takes the typing, the game
    /// rests meanwhile, and the mod reads the dialog as it reads every other.
    /// </summary>
    internal interface IConsoleGame
    {
        /// <summary>Whether a dialog of the game's is up. Another one waits in line behind it.</summary>
        bool HasADialogUp { get; }

        /// <summary>
        /// Brings up the dialog, with a field to type in and no button that confirms: it stays
        /// until it is closed. A game that is running is paused as long.
        /// </summary>
        /// <param name="title">What stands above it.</param>
        /// <param name="text">What stands in it, above the field.</param>
        /// <param name="closedByThePlayer">Told when the player closes it with the game's own key or button.</param>
        void OpenTheWindow(string title, string text, Action closedByThePlayer);

        /// <summary>Closes the dialog that is up.</summary>
        void CloseTheWindow();

        /// <summary>Runs a command, as the engine's own window would, and hands back its answer. What the command throws comes through.</summary>
        string? Run(string command);

        /// <summary>
        /// What completes a typed text, in the engine's order: the groups of commands whose names hold
        /// it, each with its period at the end, and the few commands outside a group. Behind a group's
        /// period it is that group's commands.
        /// </summary>
        IReadOnlyList<string> WhatFits(string typed);
    }
}
