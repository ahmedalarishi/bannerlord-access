using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The rules for a key a player chooses for one of the game's own keys on the Controls tab
    /// (round 156, stage three of docs/INPUT-SYSTEM.md). The game's keys take no notice of Shift
    /// or Ctrl, so a key with one held is refused; Shift alone is a key like any other, as the
    /// game's zoom is. On a Shift or a Ctrl alone the game's key acts with every key of the
    /// mod's held with it on that side: they are named first, and keep their keys (Q97, round
    /// 157). A key that another key of the same group of the game's has is swapped, as
    /// the game's own tab swaps it, by the owner's word; another group may keep the same key, as
    /// the game lets it.
    ///
    /// Where the game reads its key (<see cref="GameKeyReads"/>), a key of the mod's on the new
    /// key meets it (<see cref="GameKeyClashes"/>): the mod takes the press, or both answer it.
    /// Such a key of the mod's is named first, and then has no key, as a key of the mod's that
    /// loses to another does; a fixed one refuses the choice, so the way to the mod's options
    /// stays. The swapped key is judged on its new key too. The catalog's own keys meet the
    /// game's as they start where the catalog says why, and those meetings count for nothing:
    /// a key put back to its default takes nothing the catalog did not give it.
    /// </summary>
    internal static class GameKeyChoiceRules
    {
        /// <param name="bindings">The mod's keys now, and the game's as it binds them now.</param>
        /// <param name="option">The game's key a new key is chosen for.</param>
        /// <param name="chosen">The key pressed, with what was held.</param>
        /// <param name="options">Every key of the game's tab: those of the same group swap.</param>
        internal static GameKeyChoiceVerdict Judge(KeyBindings bindings, GameKeyOption option, KeyChord chosen, IReadOnlyList<GameKeyOption> options)
        {
            if (bindings == null)
            {
                throw new ArgumentNullException(nameof(bindings));
            }

            Key? before = bindings.KeyOfTheGames(option.Id);
            if (chosen.Modifiers != KeyModifiers.None)
            {
                return new GameKeyChoiceVerdict(option, chosen, before, GameKeyRefusal.HeldWith, null, null, Array.Empty<GameKeyLoss>(), Array.Empty<GameKeyClash>());
            }

            Key key = chosen.Key;
            GameKeyOption? partner = null;
            if (before != key)
            {
                foreach (GameKeyOption other in options ?? throw new ArgumentNullException(nameof(options)))
                {
                    if (other.Group == option.Group && other.Id != option.Id && bindings.KeyOfTheGames(other.Id) == key)
                    {
                        partner = other;
                        break;
                    }
                }
            }

            var after = new Dictionary<GameKeyId, Key?> { [option.Id] = key };
            var atStart = new Dictionary<GameKeyId, Key?> { [option.Id] = option.AtStart };
            if (partner is GameKeyOption swapped)
            {
                after[swapped.Id] = before;
                atStart[swapped.Id] = swapped.AtStart;
            }

            KeyAction[] mods = bindings.Actions.Where(action => action.Owner == KeyOwner.Mod).ToArray();
            var known = new HashSet<string>(
                GameKeyClashes.Of(new KeyBindings(bindings.Actions), mods, read => On(read, atStart)).Select(clash => clash.ToString()));
            var losing = new List<GameKeyLoss>();
            var setOff = new List<GameKeyClash>();
            foreach (GameKeyClash clash in GameKeyClashes.Of(bindings, mods, read => On(read, after)))
            {
                if (known.Contains(clash.ToString()))
                {
                    continue;
                }

                if (clash.Meeting == GameKeyMeeting.SetsOff)
                {
                    // The mod's key keeps acting, and the game's acts with it: asked first (Q97).
                    setOff.Add(clash);
                    continue;
                }

                if (!clash.Action.CanChange)
                {
                    return new GameKeyChoiceVerdict(option, chosen, before, GameKeyRefusal.Fixed, clash, partner, Array.Empty<GameKeyLoss>(), Array.Empty<GameKeyClash>());
                }

                foreach (KeySlot slot in clash.Action.Slots)
                {
                    if (bindings.Of(slot).Any(chord => IsTheSame(chord, clash.Chord)) && !losing.Any(loss => loss.Slot == slot))
                    {
                        losing.Add(new GameKeyLoss(slot, clash.Chord));
                    }
                }
            }

            GameKeyClash[] chosenFirst = setOff.OrderBy(clash => clash.Read.GameKey == option.Id ? 0 : 1).ToArray();
            return new GameKeyChoiceVerdict(option, chosen, before, GameKeyRefusal.None, null, partner, losing, chosenFirst);
        }

        /// <summary>The key a read is on: the one given for its key of the game's; none for a read of any other.</summary>
        private static Key? On(GameKeyRead read, IReadOnlyDictionary<GameKeyId, Key?> keys) =>
            read.GameKey is GameKeyId gameKey && keys.TryGetValue(gameKey, out Key? key) ? key : null;

        private static bool IsTheSame(KeyChord one, KeyChord other) =>
            one.Key == other.Key && one.Modifiers == other.Modifiers && one.Mode == other.Mode && one.RestsOutsideItsMode == other.RestsOutsideItsMode;
    }

    /// <summary>What the rules say of a key a player chose for one of the game's keys (<see cref="GameKeyChoiceRules"/>).</summary>
    internal sealed class GameKeyChoiceVerdict
    {
        internal GameKeyChoiceVerdict(
            GameKeyOption option,
            KeyChord chord,
            Key? before,
            GameKeyRefusal refusal,
            GameKeyClash? fixedBy,
            GameKeyOption? partner,
            IReadOnlyList<GameKeyLoss> losing,
            IReadOnlyList<GameKeyClash> setOffBy)
        {
            Option = option;
            Chord = chord;
            Before = before;
            Refusal = refusal;
            FixedBy = fixedBy;
            Partner = partner;
            Losing = losing;
            SetOffBy = setOffBy;
        }

        /// <summary>The game's key a new key was chosen for.</summary>
        internal GameKeyOption Option { get; }

        /// <summary>The key as it was pressed.</summary>
        internal KeyChord Chord { get; }

        /// <summary>The key it has now; none for none.</summary>
        internal Key? Before { get; }

        internal GameKeyRefusal Refusal { get; }

        /// <summary>Where a fixed key of the mod's refuses it: which, on what, and the read it would meet.</summary>
        internal GameKeyClash? FixedBy { get; }

        /// <summary>The key of the same group that has the new key now, and gets the old one.</summary>
        internal GameKeyOption? Partner { get; }

        /// <summary>The mod's keys that would meet it, each of which then has no key.</summary>
        internal IReadOnlyList<GameKeyLoss> Losing { get; }

        /// <summary>
        /// The mod's keys whose Shift or Ctrl would set off the chosen key, or the swapped one,
        /// where the game reads it: the chosen key's first, each in the catalog's order. They
        /// keep their keys; the question names them (Q97, round 157).
        /// </summary>
        internal IReadOnlyList<GameKeyClash> SetOffBy { get; }

        internal bool IsAllowed => Refusal == GameKeyRefusal.None;

        /// <summary>Whether it is the key the game's code gives it: Backspace's.</summary>
        internal bool PutsBack => Chord.Key == Option.AtStart;

        /// <summary>Whether nothing changes: the key it has, which no key of the mod's meets.</summary>
        internal bool ChangesNothing => Before == Chord.Key && Partner == null && Losing.Count == 0 && SetOffBy.Count == 0;

        /// <summary>The mod's keys with those that lose theirs: the game's keys change apart, through the game.</summary>
        internal KeyChoices Apply(KeyChoices choices)
        {
            if (!IsAllowed)
            {
                throw new InvalidOperationException($"{Option.Id} cannot have {Chord}: {Refusal}.");
            }

            KeyChoices after = choices ?? throw new ArgumentNullException(nameof(choices));
            foreach (GameKeyLoss loss in Losing)
            {
                after = after.WithNoKey(loss.Slot);
            }

            return after;
        }
    }

    /// <summary>A key of the mod's that a key of the game's would meet, and which then has no key.</summary>
    internal sealed class GameKeyLoss
    {
        internal GameKeyLoss(KeySlot slot, KeyChord chord)
        {
            Slot = slot;
            Chord = chord;
        }

        internal KeySlot Slot { get; }

        /// <summary>Its key that would meet the game's.</summary>
        internal KeyChord Chord { get; }
    }

    /// <summary>Why a key cannot be one of the game's keys.</summary>
    internal enum GameKeyRefusal
    {
        None,

        /// <summary>Shift or Ctrl was held: the game's keys take no notice of them.</summary>
        HeldWith,

        /// <summary>A fixed key of the mod's would meet it where the game reads it.</summary>
        Fixed,
    }
}
