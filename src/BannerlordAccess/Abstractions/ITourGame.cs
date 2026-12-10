using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// What an unattended tour reads from the game and does to it (round 131): whether the
    /// map stands ready, the campaign's time, a question of the game, and the opening and
    /// closing of a screen by the game's own calls. The tour's course decides; this only
    /// reads and acts. Faked under the offline tests.
    /// </summary>
    public interface ITourGame
    {
        /// <summary>The campaign map is the top screen and ready to draw.</summary>
        bool IsMapUp { get; }

        /// <summary>The campaign is an ironman campaign: every save goes to its one slot.</summary>
        bool IsIronman { get; }

        /// <summary>The campaign's time control, by the game's own name for its mode.</summary>
        string TimeControl { get; }

        /// <summary>A question of the game is up and waits for an answer.</summary>
        bool IsQuestionUp { get; }

        /// <summary>How often the tour's belt refused a save or the deletion of one.</summary>
        int SavesRefused { get; }

        /// <summary>The first read of the game that failed, named; null while every read has worked.</summary>
        string? Fault { get; }

        /// <summary>The first popup or mode of the map that is up, by the game's name for its flag; null when none is.</summary>
        string? MapPopup { get; }

        /// <summary>The ids of the map's bar, in the game's order.</summary>
        IReadOnlyList<string> BarElements { get; }

        /// <summary>The game's refusal to open the stop now, in its own words where it has some; null when it would open it.</summary>
        string? Refusal(TourStop stop);

        /// <summary>Opens the stop by the game's own call.</summary>
        void Open(TourStop stop);

        /// <summary>The stop is open: its screen is the top one, and its flag, where it has one, is set.</summary>
        bool IsOpen(TourStop stop);

        /// <summary>Makes the call the stop's Escape ends in. False when it could not be made; the reason is logged.</summary>
        bool Close(TourStop stop);
    }
}
