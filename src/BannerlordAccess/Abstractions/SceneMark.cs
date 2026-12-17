namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The game's marks of a scene (round 148): what it says is going on there, a fight, a
    /// talk, nothing of the kind. With the game's own values baked in at compile time, as
    /// <see cref="Key"/> has the key codes: so what follows a mark is decided in a pure class
    /// and runs under the offline tests. docs/KEYS.md says where the game sets each.
    /// </summary>
    public enum SceneMark
    {
        StartUp = (int)TaleWorlds.Core.MissionMode.StartUp,
        Conversation = (int)TaleWorlds.Core.MissionMode.Conversation,
        Battle = (int)TaleWorlds.Core.MissionMode.Battle,
        Duel = (int)TaleWorlds.Core.MissionMode.Duel,
        Stealth = (int)TaleWorlds.Core.MissionMode.Stealth,
        Barter = (int)TaleWorlds.Core.MissionMode.Barter,
        Deployment = (int)TaleWorlds.Core.MissionMode.Deployment,
        Tournament = (int)TaleWorlds.Core.MissionMode.Tournament,
        Replay = (int)TaleWorlds.Core.MissionMode.Replay,
        CutScene = (int)TaleWorlds.Core.MissionMode.CutScene,
        Benchmark = (int)TaleWorlds.Core.MissionMode.Benchmark,
    }
}
