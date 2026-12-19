using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The rules a key a player chooses is held to (round 153, stage two of
    /// docs/INPUT-SYSTEM.md): one check, for the Controls tab and for the file of the keys
    /// alike, so a key that a player chose can never stop the mod.
    ///
    /// - A key the mod never takes from the game is refused: Escape, Shift, Ctrl, Alt and F11
    ///   (<see cref="KeyClaims"/>).
    /// - A key that stays as it is, where the action works, is refused, and the verdict says
    ///   whose it is: the keys of the menus and screens, the arrows of a scene, the keys of a
    ///   text box and the way to the options. The map's keys also work over its menus, so a key
    ///   of the screens stays theirs for the map too (<see cref="KeyPlace.CanMeet"/>).
    /// - Another action's key is given, and that action then has no key: the owner's word.
    /// - A slot's own key puts its keys back, whatever else has it: the action always had it.
    ///
    /// - A key the game reads where the action works is given, and the verdict names what the
    ///   game loses: the key is the mod's alone there (<see cref="GameKeyReads"/>).
    ///
    /// Two actions both answer a press of the same key with the same held. A key read while it
    /// is held, or as it comes up, answers with more held too (<see cref="KeyReader"/>); with
    /// less held, the one with more goes before (<see cref="KeyChord.GoesBefore"/>).
    /// </summary>
    internal static class KeyChoiceRules
    {
        internal static KeyChoiceVerdict Judge(KeyBindings bindings, KeySlot slot, KeyChord chosen)
        {
            if (bindings == null)
            {
                throw new ArgumentNullException(nameof(bindings));
            }

            KeyAction mine = (slot ?? throw new ArgumentNullException(nameof(slot))).Action;
            bool itsOwn = slot.Defaults.Any(chord => chord.Key == chosen.Key && chord.Modifiers == chosen.Modifiers);
            if (!itsOwn && KeyClaims.IsNeverTaken(chosen.Key))
            {
                return new KeyChoiceVerdict(slot, chosen, KeyChoiceRefusal.NeverTaken, null, Array.Empty<KeySlot>(), putsTheKeysBack: false);
            }

            KeyChord held = slot.Holding(chosen);

            // A slot's own key gives it all of its keys again: each is taken back from whoever has it now.
            IReadOnlyList<KeyChord> coming = itsOwn ? slot.Defaults : new[] { held };
            var losing = new List<KeySlot>();
            foreach (KeyAction other in bindings.Actions)
            {
                if (other == mine || !mine.Place.CanMeet(other.Place) || (other.Owner == KeyOwner.Game && other.Place.KeysCanChange))
                {
                    continue;
                }

                if (other.CanChange)
                {
                    losing.AddRange(other.Slots.Where(theirs => bindings.Of(theirs).Any(chord => coming.Any(back => BothAnswer(mine, back, other, chord)))));
                }
                else if (!itsOwn && bindings.Of(other).Any(bound => BothAnswer(mine, held, other, bound.Chord)))
                {
                    return new KeyChoiceVerdict(slot, chosen, KeyChoiceRefusal.Fixed, other, Array.Empty<KeySlot>(), putsTheKeysBack: false);
                }
            }

            // A slot's own keys take from the game what the catalog gives them, as the owner
            // ruled when they came: putting them back takes nothing new.
            IReadOnlyList<GameKeyRead> gameLoses = itsOwn
                ? Array.Empty<GameKeyRead>()
                : GameKeyReads.Where(mine.Place).Where(read => read.IsTakenBy(held, bindings)).ToArray();
            return new KeyChoiceVerdict(slot, chosen, KeyChoiceRefusal.None, null, losing, itsOwn, gameLoses);
        }

        /// <summary>Whether a press would be answered by both chords.</summary>
        private static bool BothAnswer(KeyAction mine, KeyChord chosen, KeyAction other, KeyChord theirs) =>
            theirs.Key == chosen.Key
            && (theirs.Modifiers == chosen.Modifiers || AnswersWithMoreHeld(other, theirs, chosen.Modifiers) || AnswersWithMoreHeld(mine, chosen, theirs.Modifiers));

        /// <summary>Whether an action answers its chord with this held, where a chord with more held would go before it at a press: as the key comes up, whatever is held, and while it is held, as it is met.</summary>
        private static bool AnswersWithMoreHeld(KeyAction action, KeyChord chord, KeyModifiers held) =>
            (action.Reads & KeyReads.CameUp) != 0 || ((action.Reads & KeyReads.Held) != 0 && chord.IsMetBy(held));
    }

    /// <summary>What the rules say of a key a player chose for a slot (<see cref="KeyChoiceRules"/>).</summary>
    internal sealed class KeyChoiceVerdict
    {
        internal KeyChoiceVerdict(
            KeySlot slot,
            KeyChord chord,
            KeyChoiceRefusal refusal,
            KeyAction? fixedFor,
            IReadOnlyList<KeySlot> losing,
            bool putsTheKeysBack,
            IReadOnlyList<GameKeyRead>? gameLoses = null)
        {
            Slot = slot;
            Chord = chord;
            Refusal = refusal;
            FixedFor = fixedFor;
            Losing = losing;
            PutsTheKeysBack = putsTheKeysBack;
            GameLoses = gameLoses ?? Array.Empty<GameKeyRead>();
        }

        internal KeySlot Slot { get; }

        internal KeyChord Chord { get; }

        internal KeyChoiceRefusal Refusal { get; }

        internal bool IsAllowed => Refusal == KeyChoiceRefusal.None;

        /// <summary>For a key that stays as it is: the first action, in the catalog's order, whose key it is.</summary>
        internal KeyAction? FixedFor { get; }

        /// <summary>
        /// The slots whose key it is now, in the catalog's order: each has no key after the
        /// choice. For one of the slot's own keys, each slot that has any of the keys it gets back.
        /// </summary>
        internal IReadOnlyList<KeySlot> Losing { get; }

        /// <summary>Whether the key is one of the slot's own, so that the choice puts its keys back.</summary>
        internal bool PutsTheKeysBack { get; }

        /// <summary>
        /// The game's reads whose press the key takes where the action works, in the table's
        /// order: the game's action has no key there after the choice, or none in the mode of a
        /// slot that acts only in one.
        /// </summary>
        internal IReadOnlyList<GameKeyRead> GameLoses { get; }

        /// <summary>The choices with this one made: the slot has the key, or its own back, and every slot that loses the key has none.</summary>
        internal KeyChoices Apply(KeyChoices choices)
        {
            if (!IsAllowed)
            {
                throw new InvalidOperationException($"{Slot.Id} cannot have {Chord}: {Refusal}.");
            }

            KeyChoices after = PutsTheKeysBack ? choices.Without(Slot) : choices.With(Slot, Chord);
            foreach (KeySlot loser in Losing)
            {
                after = after.WithNoKey(loser);
            }

            return after;
        }
    }

    /// <summary>Why a key a player chose is refused.</summary>
    internal enum KeyChoiceRefusal
    {
        None,

        /// <summary>The game always has the key (<see cref="KeyClaims"/>).</summary>
        NeverTaken,

        /// <summary>The key stays as it is where the action works (<see cref="KeyChoiceVerdict.FixedFor"/>).</summary>
        Fixed,
    }
}
