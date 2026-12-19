using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The log's line in which the mod reads one of the game's keys at the main menu (round
    /// 153): the game's Drop Weapon, a key of every scene, and the name the game's texts give
    /// it. The check start looks for it, so a game update that changed how the game lists its
    /// keys, or renamed their texts, is seen at the first start.
    /// </summary>
    internal static class GameKeyCheck
    {
        /// <summary>How the line begins when the key was read.</summary>
        internal const string ReadLine = "The game's keys are read:";

        /// <summary>The key that is read.</summary>
        internal static GameKeyId Sample => GameKeyId.DropWeapon;

        /// <summary>
        /// The key read, as the line says it, with the name the game's texts give it, which the
        /// Controls tab says; where the game could not be read, what follows from that.
        /// </summary>
        internal static string Line(GameKeyId gameKey, bool read, Key? bound, string? name) =>
            read
                ? $"{ReadLine} {gameKey} is on {(bound == null ? "no key" : bound.Value.ToString())}; "
                    + (name == null ? "the game's texts have no name for it." : $"the game's texts name it \"{name}\".")
                : $"The game's keys could not be read, {gameKey} the first: the mod's answers to them stay on the keys they start with.";
    }
}
