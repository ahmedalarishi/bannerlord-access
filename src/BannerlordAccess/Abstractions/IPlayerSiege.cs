using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The siege the player takes part in (round 158): what the map draws over it and no menu
    /// writes. The siege menu's text ends with how far the camp is, and the mod says by itself
    /// what has become ready. The game adapter reads it anew at every call; the tests set it.
    /// </summary>
    public interface IPlayerSiege
    {
        /// <summary>The siege as it is now; null where the player is in none, and where it cannot be read.</summary>
        PlayerSiegeState? Read();
    }

    /// <summary>The player's siege at one moment, as their side of it is shown to them.</summary>
    public sealed class PlayerSiegeState
    {
        public PlayerSiegeState(
            object side, SiegeCampState? camp, IReadOnlyList<SiegeEngineState> readyEngines, bool playerCommands, bool hasAnEngineOnAPlace,
            object settlement, bool isInTheLordsHall)
        {
            Side = side;
            Camp = camp;
            ReadyEngines = readyEngines;
            PlayerCommands = playerCommands;
            HasAnEngineOnAPlace = hasAnEngineOnAPlace;
            Settlement = settlement;
            IsInTheLordsHall = isInTheLordsHall;
        }

        /// <summary>Stands for the player's side of this one siege, and only tells it from any other: the next siege, the other side, the same siege after a load.</summary>
        public object Side { get; }

        /// <summary>The camp, which besiegers build before anything else. Null for the besieged: the game shows them nothing of it.</summary>
        public SiegeCampState? Camp { get; }

        /// <summary>The siege engines of the player's side that are finished, those in reserve among them.</summary>
        public IReadOnlyList<SiegeEngineState> ReadyEngines { get; }

        /// <summary>The player decides what their side builds. Where another lord leads, the game chooses by itself (round 163).</summary>
        public bool PlayerCommands { get; }

        /// <summary>An engine of the player's side has a place, whether it is finished or not. One in the reserve has none.</summary>
        public bool HasAnEngineOnAPlace { get; }

        /// <summary>The besieged settlement, the game's own object: what the mouse shows over its walls is asked of it.</summary>
        public object Settlement { get; }

        /// <summary>The walls are taken, and the fight goes on in the lord's hall: the view takes no choice of an engine any more.</summary>
        public bool IsInTheLordsHall { get; }
    }

    /// <summary>How far the siege camp is, at one moment.</summary>
    public readonly struct SiegeCampState
    {
        public SiegeCampState(string title, float progress, bool isReady)
        {
            Title = title;
            Progress = progress;
            IsReady = isReady;
        }

        /// <summary>The game's own title of the bar that shows it: "Building Siege Camp".</summary>
        public string Title { get; }

        /// <summary>How much of it is built, from 0 to 1.</summary>
        public float Progress { get; }

        /// <summary>It is built, and the bar is gone.</summary>
        public bool IsReady { get; }
    }

    /// <summary>One finished siege engine.</summary>
    public readonly struct SiegeEngineState
    {
        public SiegeEngineState(object engine, string name)
        {
            Engine = engine;
            Name = name;
        }

        /// <summary>Stands for this one engine, wherever it is put: two of a kind are two.</summary>
        public object Engine { get; }

        /// <summary>The game's name of its kind: "Battering Ram".</summary>
        public string Name { get; }
    }
}
