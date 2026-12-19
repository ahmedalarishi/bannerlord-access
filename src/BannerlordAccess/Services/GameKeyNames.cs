using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The game's own name for what one of its reads does (round 153), as the game's options
    /// screen names it, in the game's language: the Controls tab says it where a chosen key is
    /// one the game reads. It is read afresh at every call, through
    /// <see cref="IGameKeyBindings.TryReadName"/>. Where the game's texts have none, as after an
    /// update that renamed one, the name in the game's code stands, such as "Drop Weapon" for
    /// DropWeapon, and the log says so once. A hot key, which the game's options never show,
    /// has the name in the code alone.
    /// </summary>
    internal sealed class GameKeyNames
    {
        private readonly IGameKeyBindings _game;
        private readonly LogService _log;

        internal GameKeyNames(IGameKeyBindings game, LogService log)
        {
            _game = game ?? throw new ArgumentNullException(nameof(game));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>The name the player hears for what the read does.</summary>
        internal string Of(GameKeyRead read)
        {
            string inTheCode = KeyChoiceWords.NameInTheCode(read);
            if (read.GameKey is not GameKeyId gameKey)
            {
                return inTheCode;
            }

            if (_game.TryReadName(gameKey, out string name))
            {
                return name;
            }

            _log.WarnOnce($"The game's texts have no name for its key {gameKey}: the mod names it as the game's code does, \"{inTheCode}\".");
            return inTheCode;
        }
    }
}
