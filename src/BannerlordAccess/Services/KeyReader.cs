using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// How the mod asks for a key (round 146): by the action of the catalog, and never by the
    /// key. The key tables ask it many times a frame, so it looks at the action's key first,
    /// at what is held only where that key says something, and makes nothing on the way.
    ///
    /// A press is for one action: of those that can be live, the one with the most held, as
    /// <see cref="KeyChord.GoesBefore"/> says. A key that is held is another matter. The
    /// arrows of a scene turn the view, and Ctrl with one levels it: both are held then, and
    /// the table says what that means, so that an arrow is not let go for it and pressed anew
    /// when Ctrl comes up.
    ///
    /// A chord can name a mode (round 148), in which its key is the mod's alone. A chord that
    /// rests now is passed over. For one whose key the mod has for itself now, the question is
    /// also the claim on that key (<see cref="KeyClaims"/>): a table asks for an action in every
    /// frame in which it acts on it, and in no other. So no list says where a key is taken, and
    /// a table that stops asking gives the key back without a word.
    /// </summary>
    internal sealed class KeyReader
    {
        private readonly IInputSource _input;
        private readonly KeyBindings _bindings;
        private readonly KeyModes _modes;
        private readonly KeyClaims? _claims;

        /// <param name="input">The keyboard, beneath whatever stands between it and the game.</param>
        /// <param name="bindings">The chords each action has.</param>
        /// <param name="modes">Which modes are on. Left out, none is in use, and every chord acts.</param>
        /// <param name="claims">Where a key that the mod has for itself is claimed. Left out, none is.</param>
        internal KeyReader(IInputSource input, KeyBindings bindings, KeyModes? modes = null, KeyClaims? claims = null)
        {
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _bindings = bindings ?? throw new ArgumentNullException(nameof(bindings));
            _modes = modes ?? new KeyModes();
            _claims = claims;
        }

        /// <summary>The keys the player has, which the reader asks: the words that name a key name these (round 153).</summary>
        internal KeyBindings Bindings => _bindings;

        /// <summary>What is held of Shift and Ctrl, the left or the right one.</summary>
        internal KeyModifiers Modifiers => ModifiersOn(_input);

        /// <summary>Whether the key is a Shift or a Ctrl: one that is held with a key, and is none itself.</summary>
        internal static bool IsHeldWithAKey(Key key) => ModifierOf(key) != KeyModifiers.None;

        /// <summary>What a key is of Shift and Ctrl: Shift for either Shift, Ctrl for either Ctrl, none for any other key.</summary>
        internal static KeyModifiers ModifierOf(Key key) => key switch
        {
            Key.LeftShift or Key.RightShift => KeyModifiers.Shift,
            Key.LeftControl or Key.RightControl => KeyModifiers.Ctrl,
            _ => KeyModifiers.None,
        };

        /// <summary>
        /// The Shift or the Ctrl of the other side, which the mod's keys take as the same one, and
        /// a key of the game's as another (round 157).
        /// </summary>
        internal static Key OtherSide(Key key) => key switch
        {
            Key.LeftShift => Key.RightShift,
            Key.RightShift => Key.LeftShift,
            Key.LeftControl => Key.RightControl,
            Key.RightControl => Key.LeftControl,
            _ => throw new ArgumentException($"{key} is no Shift and no Ctrl.", nameof(key)),
        };

        /// <summary>What is held of Shift and Ctrl on a keyboard.</summary>
        internal static KeyModifiers ModifiersOn(IInputSource keyboard) =>
            (keyboard.IsKeyDown(Key.LeftShift) || keyboard.IsKeyDown(Key.RightShift) ? KeyModifiers.Shift : KeyModifiers.None)
            | (keyboard.IsKeyDown(Key.LeftControl) || keyboard.IsKeyDown(Key.RightControl) ? KeyModifiers.Ctrl : KeyModifiers.None);

        /// <summary>Whether a Ctrl went down in this frame: for the log, which tells whether it reached the game at all.</summary>
        internal bool CtrlWentDown => _input.IsKeyPressed(Key.LeftControl) || _input.IsKeyPressed(Key.RightControl);

        /// <summary>Whether the action was pressed: one of its keys went down in this frame, with what belongs to it.</summary>
        internal bool WentDown(KeyAction action) => WhichWentDown(action) >= 0;

        /// <summary>Which of the action's keys went down in this frame, counted from 0 in the action's order; -1 for none.</summary>
        internal int WhichWentDown(KeyAction action)
        {
            IReadOnlyList<BoundChord> chords = ChordsOf(action, KeyReads.WentDown);
            for (int index = 0; index < chords.Count; index++)
            {
                if (Acts(chords[index].Chord) && _input.IsKeyPressed(chords[index].Chord.Key) && chords[index].Takes(Modifiers, _modes))
                {
                    return index;
                }
            }

            return -1;
        }

        /// <summary>
        /// Whether the action was pressed and the mod alone acts on the press: the game has not
        /// seen it and will not (round 158), or it does nothing with that key where the action
        /// works (round 162). For an action that must not act together with the game, whatever key
        /// a player gives it: the turn from a menu to the map can be on the key of the quick save.
        /// A press that the game acts on is then the game's, as without the mod.
        /// </summary>
        internal bool WentDownAlone(KeyAction action)
        {
            int which = WhichWentDown(action);
            if (which < 0)
            {
                return false;
            }

            KeyChord chord = _bindings.Of(action)[which].Chord;
            return (_modes.IsTaken(chord) && _claims?.Keep(chord.Key) == true) || !TheGameActsOn(chord, action);
        }

        /// <summary>
        /// Whether the mod alone would act on a press of one of the action's keys now (round 162),
        /// judged as <see cref="WentDownAlone"/> judges the press. So such an action is offered, and
        /// its key named, only where the press will be taken.
        /// </summary>
        internal bool ActsAlone(KeyAction action)
        {
            IReadOnlyList<BoundChord> chords = _bindings.Of(action);
            for (int index = 0; index < chords.Count; index++)
            {
                KeyChord chord = chords[index].Chord;
                if (_modes.IsLive(chord) && (_modes.IsTaken(chord) || !TheGameActsOn(chord, action)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether one of the action's keys came up in this frame, whatever is held: a hand lets go of two keys in either order.</summary>
        internal bool CameUp(KeyAction action)
        {
            IReadOnlyList<BoundChord> chords = ChordsOf(action, KeyReads.CameUp);
            for (int index = 0; index < chords.Count; index++)
            {
                if (Acts(chords[index].Chord) && _input.IsKeyReleased(chords[index].Chord.Key))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether one of the action's keys is down, with what belongs to it. A key of the game's that
        /// a player gave to the mod is not held for the game while the mod keeps it: the game does
        /// nothing with it then (round 162).
        /// </summary>
        internal bool IsHeld(KeyAction action)
        {
            IReadOnlyList<BoundChord> chords = ChordsOf(action, KeyReads.Held);
            bool isTheGames = action.Owner == KeyOwner.Game;
            for (int index = 0; index < chords.Count; index++)
            {
                BoundChord bound = chords[index];
                if (Acts(bound.Chord) && _input.IsKeyDown(bound.Chord.Key)
                    && (isTheGames ? bound.Takes(Modifiers, _modes) : bound.Chord.IsMetBy(Modifiers)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether the mod has one of the action's keys for itself now. The game does not see
        /// that key, so a press that the mod does not answer is answered by nobody.
        /// </summary>
        internal bool IsTheModsAlone(KeyAction action)
        {
            IReadOnlyList<BoundChord> chords = _bindings.Of(action);
            for (int index = 0; index < chords.Count; index++)
            {
                if (_modes.IsTaken(chords[index].Chord))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether a player chose the action's keys (round 153). Such a key is the mod's alone
        /// wherever it is asked, so a table that asks a key of the catalog's beyond the place
        /// of its action asks a chosen one only there.
        /// </summary>
        internal bool IsChosen(KeyAction action)
        {
            IReadOnlyList<BoundChord> chords = _bindings.Of(action);
            for (int index = 0; index < chords.Count; index++)
            {
                if (chords[index].Chord.IsChosen)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether the game acts on a press of the chord that it sees, where the action works, with its keys as it binds them now.</summary>
        private bool TheGameActsOn(KeyChord chord, KeyAction action) => GameKeyReads.ActOn(chord, action.Place, _bindings);

        /// <summary>Whether the chord acts now. One whose key the mod has for itself now is claimed anew with the question.</summary>
        private bool Acts(KeyChord chord)
        {
            if (_modes.IsTaken(chord))
            {
                _claims?.Claim(chord);
            }

            return _modes.IsLive(chord);
        }

        /// <summary>The action's chords, for a question that its entry in the catalog names. Any other is a mistake of the table's, which its tests find.</summary>
        private IReadOnlyList<BoundChord> ChordsOf(KeyAction action, KeyReads question)
        {
            if ((action.Reads & question) == 0)
            {
                throw new InvalidOperationException($"{action.Id} is asked for {question}, and its entry in the catalog says {action.Reads}.");
            }

            return _bindings.Of(action);
        }
    }
}
