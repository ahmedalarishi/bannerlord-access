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
    ///
    /// Backspace on a row puts its default back, with the same question where another action
    /// has that key now. The row before Close puts every key back, once Enter says so. Every
    /// change is kept in keys.txt at once (<see cref="KeyFile"/>); one that could not be kept
    /// holds until the game closes, and the answer says so.
    /// </summary>
    internal sealed class ControlsTab
    {
        private readonly KeyBindings _bindings;
        private readonly KeyModes _modes;
        private readonly KeyCapture _capture;
        private readonly IScreenReaderService _speech;
        private readonly LogService _log;
        private readonly Action<KeyChoices>? _save;
        private readonly Func<GameKeyRead, string> _gameName;
        private readonly IReadOnlyList<KeySlot> _slots;

        /// <summary>The row a new key is waited for, while one is.</summary>
        private KeySlot? _choosingFor;

        /// <summary>A question that awaits Enter or Escape, while one does.</summary>
        private Question? _asked;

        /// <param name="modes">The modes the key tables are read with: they all rest while a key is chosen.</param>
        /// <param name="keyboard">The keyboard, where the key is waited for.</param>
        /// <param name="save">Keeps the choices in keys.txt. It may throw. Left out, nothing is kept.</param>
        /// <param name="gameName">The game's own name for what one of its reads does. Left out, its name in the game's code.</param>
        internal ControlsTab(
            KeyBindings bindings, KeyModes modes, IInputSource keyboard, IScreenReaderService speech, LogService log,
            Action<KeyChoices>? save = null, Func<GameKeyRead, string>? gameName = null)
        {
            _bindings = bindings ?? throw new ArgumentNullException(nameof(bindings));
            _modes = modes ?? throw new ArgumentNullException(nameof(modes));
            _capture = new KeyCapture(keyboard ?? throw new ArgumentNullException(nameof(keyboard)));
            _speech = speech ?? throw new ArgumentNullException(nameof(speech));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _save = save;
            _gameName = gameName ?? KeyChoiceWords.NameInTheCode;
            _slots = KeySlot.InRowOrder(bindings.Actions);
        }

        /// <summary>The keys the player has: the options screen's words name them.</summary>
        internal KeyBindings Bindings => _bindings;

        /// <summary>The keys of the tab, said as the screen opens on it.</summary>
        internal string Hint =>
            "Tab switches tabs. Up and Down move through the keys, H jumps to the next heading. "
            + "Enter or Space chooses a new key. Backspace puts the default back. Period explains the key. Escape closes.";

        /// <summary>Said after the tab's name when it is turned to.</summary>
        internal string TurnedTo => "Enter or Space chooses a new key.";

        /// <summary>Whether a key is waited for, or the answer to a question: then no other key of the mod acts.</summary>
        internal bool IsChoosing => _choosingFor != null || _asked != null;

        /// <summary>A row for each slot, with a heading where a new place or mode begins, and last the row that puts every key back.</summary>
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
                    item: () => slot,
                    putBack: () => PutBack(slot));
            }

            yield return new PanelRow(() => KeyChoiceWords.PutAllKeysBack, activateForResult: PutAllBack);
        }

        /// <summary>One frame: the key waited for, once it is pressed.</summary>
        internal void Tick()
        {
            if (!IsChoosing)
            {
                return;
            }

            try
            {
                KeyChord? pressed = _capture.Tick();
                if (pressed is KeyChord key)
                {
                    string answer = _asked is Question asked ? Answer(asked, key) : Judge(_choosingFor!, key);
                    _speech.Announce(answer, AnnouncementPriority.Interrupt);
                }
            }
            catch (Exception exception)
            {
                // The keys must never stay at rest: whatever failed, they act again.
                _log.Error($"A key of the Controls tab could not be chosen or put back ({_asked?.What ?? _choosingFor?.Id}); every key acts as before.", exception);
                Stop();
                _speech.Announce(KeyChoiceWords.Failed, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>Stops waiting for a key or an answer, and gives the keys back: the screen closes, or a choice is made.</summary>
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

        /// <summary>Backspace on a row: its default back, or first the question where another action has that key now.</summary>
        private string PutBack(KeySlot slot)
        {
            if (!_bindings.Choices.TryGet(slot, out _))
            {
                return KeyChoiceWords.HasItsDefault(slot);
            }

            KeyChoiceVerdict verdict = KeyChoiceRules.Judge(_bindings, slot, slot.Defaults[0]);
            return verdict.Losing.Count == 0
                ? Hold(verdict)
                : Ask(new Question(
                    slot.Id + " put back",
                    KeyChoiceWords.PutBackQuestion(verdict, _bindings.Of),
                    () => Hold(verdict),
                    () => KeyChoiceWords.Cancelled(slot, _bindings.Of(slot))));
        }

        /// <summary>The row before Close: every key's default back, once Enter says so.</summary>
        private string PutAllBack()
        {
            if (_bindings.Choices.Count == 0)
            {
                return KeyChoiceWords.AllAtTheirDefaults;
            }

            return Ask(new Question(
                "every key put back",
                KeyChoiceWords.PutAllQuestion,
                () =>
                {
                    int dropped = _bindings.Choices.Count;
                    string unsaved = Take(KeyChoices.None);
                    _log.Info($"Every key put back on the Controls tab: {dropped} choice{(dropped == 1 ? string.Empty : "s")} dropped.");
                    return KeyChoiceWords.AllPutBack + unsaved;
                },
                () => KeyChoiceWords.NothingPutBack));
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

            string question = verdict.PutsTheKeysBack
                ? KeyChoiceWords.PutBackQuestion(verdict, _bindings.Of)
                : KeyChoiceWords.Question(verdict, _gameName);
            return Ask(new Question(
                slot.Id + "=" + verdict.Chord,
                question,
                () => Hold(verdict),
                () => KeyChoiceWords.Cancelled(slot, _bindings.Of(slot))));
        }

        /// <summary>A question that Enter or Escape answers: every key rests until then.</summary>
        private string Ask(Question question)
        {
            _choosingFor = null;
            _asked = question;
            _capture.Start();
            _modes.IsChoosingAKey = true;
            return question.Words;
        }

        /// <summary>The key pressed at a question: Enter says yes, Escape no, and any other says the question again.</summary>
        private string Answer(Question asked, KeyChord pressed)
        {
            if (IsKeyOf(ScreenActions.Confirm, pressed))
            {
                Stop();
                return asked.Yes();
            }

            if (IsKeyOf(ScreenActions.Back, pressed))
            {
                Stop();
                return asked.No();
            }

            _capture.Start();
            return asked.Words;
        }

        private string Hold(KeyChoiceVerdict verdict)
        {
            Stop();
            string unsaved = Take(verdict.Apply(_bindings.Choices));
            string done = verdict.PutsTheKeysBack
                ? $"Key put back on the Controls tab: {verdict.Slot.Id}"
                : $"Key chosen on the Controls tab: {verdict.Slot.Id}={verdict.Chord}";
            _log.Info(done
                + (verdict.Losing.Count == 0 ? string.Empty : ", which " + string.Join(" and ", verdict.Losing.Select(loser => loser.Id)) + " lost")
                + (verdict.PutsTheKeysBack || verdict.GameLoses.Count == 0 ? string.Empty : ", which the game's " + string.Join(" and ", verdict.GameLoses) + " lost")
                + ".");
            return KeyChoiceWords.Row(verdict.Slot, _bindings.Of(verdict.Slot)) + "." + unsaved;
        }

        /// <summary>The choices hold, and are kept in keys.txt: nothing to add to the answer, or that they could not be kept.</summary>
        private string Take(KeyChoices next)
        {
            _bindings.Choose(next);
            try
            {
                _save?.Invoke(next);
                return string.Empty;
            }
            catch (Exception exception)
            {
                _log.Error("keys.txt could not be written; the keys hold until the game closes.", exception);
                return " " + KeyChoiceWords.NotSaved;
            }
        }

        /// <summary>Whether the key pressed is one of the action's, whatever was held with it: the question's Enter and Escape are the screens' own.</summary>
        private static bool IsKeyOf(KeyAction action, KeyChord pressed) => action.Defaults.Any(chord => chord.Key == pressed.Key);

        /// <summary>A question of the tab: what it is about, for the log; what is said; and what Enter and Escape do.</summary>
        private sealed class Question
        {
            internal Question(string what, string words, Func<string> yes, Func<string> no)
            {
                What = what;
                Words = words;
                Yes = yes;
                No = no;
            }

            internal string What { get; }

            internal string Words { get; }

            internal Func<string> Yes { get; }

            internal Func<string> No { get; }
        }
    }
}
