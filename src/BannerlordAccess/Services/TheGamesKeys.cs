using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// A key of the game's as the player hears it (round 156, stage three of
    /// docs/INPUT-SYSTEM.md): the key the game binds now, said as the game's own options say it,
    /// so that what the mod says follows a key the player moved, on the Controls tab or in the
    /// game's own options. The game's word for a key follows the keyboard's layout; a sign that
    /// stands by itself in it is said by the mod's word for it, and where the game's texts have no
    /// word, the mod's name stands. Read afresh at every call.
    /// </summary>
    internal static class TheGamesKeys
    {
        /// <summary>The key the game binds to one of its keys now: none where it binds none; where the game cannot be read, the key it starts with.</summary>
        internal static Key? Bound(IGameKeyBindings? game, GameKeyId gameKey) =>
            game != null && game.TryRead(gameKey, out Key? bound) ? bound : gameKey.AtStart;

        /// <summary>A key as the game's options say it: none where neither the game nor the mod has a name for it.</summary>
        internal static string? Said(IGameKeyBindings? game, Key key) =>
            GameKeyChoiceWords.KeyName(key, game != null && game.TryReadKeyText(key, out string text) ? text : null);

        /// <summary>A key as the game's options say it; its number, as the Controls tab says it, where neither the game nor the mod has a word for it.</summary>
        internal static string SaidOrItsNumber(IGameKeyBindings? game, Key key) => Said(game, key) ?? GameKeyChoiceWords.KeyNumber((int)key);

        /// <summary>The key the game binds to one of its keys now, said as the game says it: none where it binds none.</summary>
        internal static string? SaidNow(IGameKeyBindings? game, GameKeyId gameKey) =>
            Bound(game, gameKey) is Key key ? SaidOrItsNumber(game, key) : null;
    }
}
