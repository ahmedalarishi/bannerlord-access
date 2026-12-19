using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The Controls tab of the mod's options screen (round 153, stage two of
    /// docs/INPUT-SYSTEM.md): a row for each key a player can change (<see cref="KeySlot"/>),
    /// under the place where it works, and the keys that act only in a mode under that mode.
    /// Its rows come from the catalog, so a new key of a place whose keys can change has its row
    /// without a line here. A row reads the key it has now from the bindings.
    ///
    /// Enter or Space on a row waits for the new key (<see cref="KeyCapture"/>), and every key
    /// of the mod rests meanwhile. The rules judge it (<see cref="KeyChoiceRules"/>): a key that
    /// nobody has holds at once, one they refuse is refused with the reason, and one that another
    /// action has, or the game reads there, is said first, by the owner's word, and Enter or
    /// Escape decides. Escape while it waits cancels, and leaves the screen open.
    /// </summary>
    internal sealed class ControlsTab
    {
        private readonly KeyBindings _bindings;
        private readonly KeyModes _modes;
        private readonly KeyCapture _capture;
        private readonly IScreenReaderService _speech;
        private readonly LogService _log;
        private readonly Func<GameKeyRead, string> _gameName;
        private readonly IReadOnlyList<KeySlot> _slots;

        /// <summary>The row a key is chosen for, while one is.</summary>
        private KeySlot? _choosingFor;

        /// <summary>A key that others lose, while Enter or Escape is awaited for it.</summary>
        private KeyChoiceVerdict? _asked;

        /// <param name="modes">The modes the key tables are read with: they all rest while a key is chosen.</param>
        /// <param name="keyboard">The keyboard, where the key is waited for.</param>
        /// <param name="gameName">The game's own name for what one of its reads does. Left out, its name in the game's code.</param>
        internal ControlsTab(
            KeyBindings bindings, KeyModes modes, IInputSource keyboard, IScreenReaderService speech, LogService log,
            Func<GameKeyRead, string>? gameName = null)
        {
            _bindings = bindings ?? throw new ArgumentNullException(nameof(bindings));
            _modes = modes ?? throw new ArgumentNullException(nameof(modes));
            _capture = new KeyCapture(keyboard ?? throw new ArgumentNullException(nameof(keyboard)));
            _speech = speech ?? throw new ArgumentNullException(nameof(speech));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _gameName = gameName ?? KeyChoiceWords.NameInTheCode;
            _slots = KeySlot.InRowOrder(bindings.Actions);
        }

        /// <summary>The keys of the tab, said as the screen opens on it.</summary>
        internal string Hint =>
            "Tab switches tabs. Up and Down move through the keys, H jumps to the next heading. "
            + "Enter or Space chooses a new key. Period explains the key. Escape closes.";

        /// <summary>Said after the tab's name when it is turned to.</summary>
        internal string TurnedTo => "Enter or Space chooses a new key.";

        /// <summary>Whether a key is being chosen: then no other key of the mod acts.</summary>
        internal bool IsChoosing => _choosingFor != null;

        /// <summary>A row for each slot, with a heading where a new place or mode begins.</summary>
        internal IEnumerable<PanelRow> Rows()
        {
            string? above = null;
            foreach (KeySlot slot in _slots)
            {
                string heading = slot.Heading;
                if (heading != above)
                {
                    yield return PanelRow.Heading(() => heading);
                    above = heading;
                }

                yield return new PanelRow(
                    () => KeyChoiceWords.Row(slot, _bindings.Of(slot)),
                    activateForResult: () => Choose(slot),
                    item: () => slot);
            }
        }

        /// <summary>One frame: the key waited for, once it is pressed.</summary>
        internal void Tick()
        {
            KeySlot? slot = _choosingFor;
            if (slot == null)
            {
                return;
            }

            try
            {
                KeyChord? pressed = _capture.Tick();
                if (pressed is KeyChord key)
                {
                    _speech.Announce(_asked == null ? Judge(slot, key) : Answer(_asked, key), AnnouncementPriority.Interrupt);
                }
            }
            catch (Exception exception)
            {
                // The keys must never stay at rest: whatever failed, they act again.
                _log.Error($"Choosing a key for {slot.Id} failed; every key acts as before.", exception);
                Stop();
                _speech.Announce(KeyChoiceWords.Failed, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>Stops waiting for a key, and gives the keys back: the screen closes, or a choice is made.</summary>
        internal void Stop()
        {
            _choosingFor = null;
            _asked = null;
            _capture.Stop();
            _modes.IsChoosingAKey = false;
        }

        /// <summary>Enter or Space on a row: the wait for the new key begins.</summary>
        private string Choose(KeySlot slot)
        {
            _choosingFor = slot;
            _asked = null;
            _capture.Start();
            _modes.IsChoosingAKey = true;
            return KeyChoiceWords.Prompt(slot);
        }

        /// <summary>The key pressed for the slot, as the rules judge it.</summary>
        private string Judge(KeySlot slot, KeyChord pressed)
        {
            if (IsKeyOf(ScreenActions.Back, pressed))
            {
                Stop();
                return KeyChoiceWords.Cancelled(slot, _bindings.Of(slot));
            }

            if (!Enum.IsDefined(typeof(Key), pressed.Key))
            {
                Stop();
                return KeyChoiceWords.NoName;
            }

            KeyChoiceVerdict verdict = KeyChoiceRules.Judge(_bindings, slot, pressed);
            if (!verdict.IsAllowed)
            {
                Stop();
                return KeyChoiceWords.Refusal(verdict);
            }

            if (verdict.Losing.Count == 0 && (verdict.PutsTheKeysBack || verdict.GameLoses.Count == 0))
            {
                return Hold(verdict);
            }

            _asked = verdict;
            _capture.Start();
            return KeyChoiceWords.Question(verdict, _gameName);
        }

        /// <summary>The key pressed at the question: Enter holds the choice, Escape cancels it, and any other says the question again.</summary>
        private string Answer(KeyChoiceVerdict asked, KeyChord pressed)
        {
            if (IsKeyOf(ScreenActions.Confirm, pressed))
            {
                return Hold(asked);
            }

            if (IsKeyOf(ScreenActions.Back, pressed))
            {
                Stop();
                return KeyChoiceWords.Cancelled(asked.Slot, _bindings.Of(asked.Slot));
            }

            _capture.Start();
            return KeyChoiceWords.Question(asked, _gameName);
        }

        private string Hold(KeyChoiceVerdict verdict)
        {
            Stop();
            _bindings.Choose(verdict.Apply(_bindings.Choices));
            _log.Info($"Key chosen on the Controls tab: {verdict.Slot.Id}={verdict.Chord}"
                + (verdict.Losing.Count == 0 ? string.Empty : ", which " + string.Join(" and ", verdict.Losing.Select(loser => loser.Id)) + " lost")
                + (verdict.PutsTheKeysBack || verdict.GameLoses.Count == 0 ? string.Empty : ", which the game's " + string.Join(" and ", verdict.GameLoses) + " lost")
                + ".");
            return KeyChoiceWords.Row(verdict.Slot, _bindings.Of(verdict.Slot)) + ".";
        }

        /// <summary>Whether the key pressed is one of the action's, whatever was held with it: the question's Enter and Escape are the screens' own.</summary>
        private static bool IsKeyOf(KeyAction action, KeyChord pressed) => action.Defaults.Any(chord => chord.Key == pressed.Key);
    }
}
