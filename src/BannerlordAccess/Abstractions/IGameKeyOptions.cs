using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The game's own Keybindings tab, as the mod's Controls tab shows it (round 156, stage three
    /// of docs/INPUT-SYSTEM.md): the keys it lists for the keyboard, group by group, the words it
    /// shows for them, and a key changed as that tab changes it on Done, which the game then keeps
    /// in its own key file. Everything is read afresh on every call. The tests set it all.
    /// </summary>
    public interface IGameKeyOptions
    {
        /// <summary>The keys the game's tab lists for the keyboard, group by group in its order. None where the game could not be read.</summary>
        IReadOnlyList<GameKeyOption> Keys();

        /// <summary>The name the game's tab gives a group, such as "Action". False where its texts have none.</summary>
        bool TryReadGroupName(string group, out string name);

        /// <summary>What the game's tab calls a key of the keyboard, by the keyboard's layout, such as "Left Shift". False where its texts have nothing.</summary>
        bool TryReadKeyText(Key key, out string text);

        /// <summary>The game's own explanation of one of its keys, as its tab shows it. False where its texts have none.</summary>
        bool TryReadDescription(GameKeyId gameKey, out string description);

        /// <summary>Whether the game's own options screen is open: its Done puts back every key it shows.</summary>
        bool IsTheGamesScreenOpen { get; }

        /// <summary>
        /// Gives the game's key this keyboard key, or none, as the game's own tab does on Done,
        /// and has the game write its key file. False where it could not.
        /// </summary>
        bool TryChange(GameKeyId gameKey, Key? key);
    }
}
