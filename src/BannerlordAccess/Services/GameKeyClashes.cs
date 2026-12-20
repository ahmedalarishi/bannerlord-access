using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Where the mod's keys as they are now meet what the game reads (round 153): one check of
    /// every meeting, with the game's keys read live. A key the mod takes there takes the
    /// game's press with it, and the game's action has no key there, or none in the mode. A
    /// key it leaves to the game is answered by both. The catalog's own meetings are known,
    /// each with why (GameKeyReadsTests), so the log names only those beyond them: a key a
    /// player chose, or a key of the game's that a player moved onto one of the mod's.
    /// </summary>
    internal static class GameKeyClashes
    {
        internal const string Opening = "Where the mod's keys meet the game's, beyond the catalog's own:";

        /// <summary>Every meeting, in the catalog's order.</summary>
        internal static IReadOnlyList<GameKeyClash> Of(KeyBindings bindings) =>
            Of(bindings, bindings.Actions.Where(action => action.Owner == KeyOwner.Mod && action.Place.KeysCanChange), read => read.KeyNow(bindings));

        /// <summary>
        /// Every meeting of these actions' keys as the bindings have them with the reads of the
        /// game's, each read on the key given for it: none where none is given. So a key of the
        /// game's can be judged on a key it does not have yet (round 156).
        /// </summary>
        internal static IReadOnlyList<GameKeyClash> Of(KeyBindings bindings, IEnumerable<KeyAction> actions, Func<GameKeyRead, Key?> keyOf)
        {
            var clashes = new List<GameKeyClash>();
            foreach (KeyAction action in actions)
            {
                IReadOnlyList<GameKeyRead> reads = GameKeyReads.Where(action.Place);
                foreach (KeyChord chord in bindings.Of(action).Select(bound => bound.Chord))
                {
                    foreach (GameKeyRead read in reads.Where(read => keyOf(read) == chord.Key))
                    {
                        if (chord.Mode != null && chord.IsMetBy(read.Needs))
                        {
                            clashes.Add(new GameKeyClash(action, chord, read, takesIt: true));
                        }

                        if (chord.Mode != KeyMode.Always && !chord.RestsOutsideItsMode && read.ActsWith(chord.Modifiers))
                        {
                            clashes.Add(new GameKeyClash(action, chord, read, takesIt: false));
                        }
                    }
                }
            }

            return clashes;
        }

        /// <summary>For the log: the meetings beyond those of the catalog's own keys on the game's keys as they start.</summary>
        internal static string Line(KeyBindings bindings)
        {
            var known = new HashSet<string>(Of(new KeyBindings(bindings.Actions)).Select(clash => clash.ToString()));
            string[] beyond = Of(bindings).Select(clash => clash.ToString()).Where(clash => !known.Contains(clash)).ToArray();
            return Opening + " " + (beyond.Length == 0 ? "none" : string.Join("; ", beyond)) + ".";
        }
    }

    /// <summary>One place where a key of the mod's meets a read of the game's (<see cref="GameKeyClashes"/>).</summary>
    internal sealed class GameKeyClash
    {
        internal GameKeyClash(KeyAction action, KeyChord chord, GameKeyRead read, bool takesIt)
        {
            Action = action;
            Chord = chord;
            Read = read;
            TakesIt = takesIt;
        }

        internal KeyAction Action { get; }

        internal KeyChord Chord { get; }

        internal GameKeyRead Read { get; }

        /// <summary>Whether the mod takes the game's press; otherwise both answer it.</summary>
        internal bool TakesIt { get; }

        /// <summary>
        /// "Scene.NextTarget on G takes CombatHotKeyCategory DropWeapon in Scene", or "... and
        /// ... both answer", with the mode where the key acts so only in it or only outside it.
        /// </summary>
        public override string ToString() => TakesIt
            ? $"{Action.Id} on {Chord} takes {Read}{(Chord.Mode == KeyMode.Always ? string.Empty : ", in the " + Chord.Mode + " mode")}"
            : $"{Action.Id} on {Chord} and {Read} both answer{(Chord.Mode == null ? string.Empty : ", outside the " + Chord.Mode + " mode")}";
    }
}
