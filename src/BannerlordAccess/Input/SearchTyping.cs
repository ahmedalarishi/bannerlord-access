using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// Typing into the encyclopedia's search while the game's own box cannot take it (round
    /// 146; in the screens' key table until then). These keys are letters and no actions, so
    /// they stand here and not in the catalog, and they are read from the keyboard itself.
    /// </summary>
    internal sealed class SearchTyping
    {
        private static readonly (Key Key, char Character)[] TypableKeys =
        {
            (Key.A, 'a'), (Key.B, 'b'), (Key.C, 'c'), (Key.D, 'd'),
            (Key.E, 'e'), (Key.F, 'f'), (Key.G, 'g'), (Key.H, 'h'),
            (Key.I, 'i'), (Key.J, 'j'), (Key.K, 'k'), (Key.L, 'l'),
            (Key.M, 'm'), (Key.N, 'n'), (Key.O, 'o'), (Key.P, 'p'),
            (Key.Q, 'q'), (Key.R, 'r'), (Key.S, 's'), (Key.T, 't'),
            (Key.U, 'u'), (Key.V, 'v'), (Key.W, 'w'), (Key.X, 'x'),
            (Key.Y, 'y'), (Key.Z, 'z'),
            (Key.D0, '0'), (Key.D1, '1'), (Key.D2, '2'), (Key.D3, '3'),
            (Key.D4, '4'), (Key.D5, '5'), (Key.D6, '6'), (Key.D7, '7'),
            (Key.D8, '8'), (Key.D9, '9'),
            (Key.Space, ' '), (Key.Apostrophe, '\''), (Key.Minus, '-'),
        };

        private readonly IInputSource _input;

        internal SearchTyping(IInputSource input)
        {
            _input = input ?? throw new ArgumentNullException(nameof(input));
        }

        internal bool BackspaceWentDown => _input.IsKeyPressed(Key.BackSpace);

        /// <summary>The character whose key went down in this frame; false for none.</summary>
        internal bool TryGetCharacter(out char character)
        {
            foreach ((Key key, char typed) in TypableKeys)
            {
                if (_input.IsKeyPressed(key))
                {
                    character = typed;
                    return true;
                }
            }

            character = default;
            return false;
        }
    }
}
