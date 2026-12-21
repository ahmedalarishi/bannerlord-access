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
    ///
    /// After the mod's keys come the game's own (round 156, stage three), group by group as the
    /// game's Keybindings tab lists them, in its words (<see cref="IGameKeyOptions"/>). A key
    /// chosen for one is judged by <see cref="GameKeyChoiceRules"/> and changed as the game's tab
    /// changes it, which keeps it in the game's own key file, by the owner's word. Backspace
    /// puts back its keyboard key, and the last row puts back the game's keyboard keys too; a
    /// controller's keys are never touched. While the game's own options are open, its keys
    /// stay as they are: their Done would put back the keys they show.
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
        private readonly IGameKeyOptions? _theGames;
        private readonly Func<GameKeyId, string> _gameKeyName;
        private readonly IReadOnlyList<KeySlot> _slots;

        /// <summary>The row a new key is waited for, while one is.</summary>
        private KeySlot? _choosingFor;

        /// <summary>The key of the game's a new key is waited for, while one is.</summary>
        private GameKeyOption? _choosingForTheGame;

        /// <summary>A question that awaits Enter or Escape, while one does.</summary>
        private Question? _asked;

        /// <param name="modes">The modes the key tables are read with: they all rest while a key is chosen.</param>
        /// <param name="keyboard">The keyboard, where the key is waited for.</param>
        /// <param name="save">Keeps the choices in keys.txt. It may throw. Left out, nothing is kept.</param>
        /// <param name="gameName">The game's own name for what one of its reads does. Left out, its name in the game's code.</param>
        /// <param name="theGames">The game's own key tab. Left out, the tab has the mod's keys alone.</param>
        /// <param name="gameKeyName">The game's own name for one of its keys. Left out, its name in the game's code.</param>
        internal ControlsTab(
            KeyBindings bindings, KeyModes modes, IInputSource keyboard, IScreenReaderService speech, LogService log,
            Action<KeyChoices>? save = null, Func<GameKeyRead, string>? gameName = null,
            IGameKeyOptions? theGames = null, Func<GameKeyId, string>? gameKeyName = null)
        {
            _bindings = bindings ?? throw new ArgumentNullException(nameof(bindings));
            _modes = modes ?? throw new ArgumentNullException(nameof(modes));
            _capture = new KeyCapture(keyboard ?? throw new ArgumentNullException(nameof(keyboard)));
            _speech = speech ?? throw new ArgumentNullException(nameof(speech));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _save = save;
            _gameName = gameName ?? KeyChoiceWords.NameInTheCode;
            _theGames = theGames;
            _gameKeyName = gameKeyName ?? (gameKey => KeyChoiceWords.NameInTheCode(gameKey.Name));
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
        internal bool IsChoosing => _choosingFor != null || _choosingForTheGame != null || _asked != null;

        /// <summary>A row for each slot, with a heading where a new place or mode begins, then the game's keys, and last the row that puts every key back.</summary>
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

            foreach (PanelRow row in TheGamesRows())
            {
                yield return row;
            }

            yield return new PanelRow(() => KeyChoiceWords.PutAllKeysBack, activateForResult: PutAllBack);
        }

        /// <summary>The game's keys, as its own tab lists them now: a heading where a new group begins.</summary>
        private IEnumerable<PanelRow> TheGamesRows()
        {
            if (_theGames == null)
            {
                yield break;
            }

            string? above = null;
            foreach (GameKeyOption option in _theGames.Keys())
            {
                string group = option.Group;
                if (group != above)
                {
                    yield return PanelRow.Heading(() => GameKeyChoiceWords.Heading(GroupName(group)));
                    above = group;
                }

                var key = new TheGamesKey(option, () => Explain(option));
                yield return new PanelRow(
                    () => RowOf(option),
                    activateForResult: () => Choose(option),
                    item: () => key,
                    putBack: () => PutBack(option));
            }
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
                    string answer = _asked is Question asked ? Answer(asked, key)
                        : _choosingFor is KeySlot slot ? Judge(slot, key)
                        : Judge(_choosingForTheGame!.Value, key);
                    _speech.Announce(answer, AnnouncementPriority.Interrupt);
                }
            }
            catch (Exception exception)
            {
                // The keys must never stay at rest: whatever failed, they act again.
                _log.Error($"A key of the Controls tab could not be chosen or put back ({_asked?.What ?? _choosingFor?.Id ?? _choosingForTheGame?.Id.ToString()}); every key acts as before.", exception);
                Stop();
                _speech.Announce(KeyChoiceWords.Failed, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>Stops waiting for a key or an answer, and gives the keys back: the screen closes, or a choice is made.</summary>
        internal void Stop()
        {
            _choosingFor = null;
            _choosingForTheGame = null;
            _asked = null;
            _capture.Stop();
            _modes.IsChoosingAKey = false;
        }

        /// <summary>Enter or Space on a row: the wait for the new key begins.</summary>
        private string Choose(KeySlot slot)
        {
            _choosingFor = slot;
            _choosingForTheGame = null;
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

        /// <summary>The row before Close: every key's default back, the game's keyboard keys too, once Enter says so.</summary>
        private string PutAllBack()
        {
            if (_bindings.Choices.Count == 0 && MovedKeysOfTheGames().Count == 0)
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
                    IReadOnlyList<GameKeyOption> moved = MovedKeysOfTheGames();
                    bool stay = moved.Count > 0 && _theGames!.IsTheGamesScreenOpen;
                    int putBack = stay ? 0 : moved.Count(option => TryChange(option, option.AtStart));
                    _log.Info($"Every key put back on the Controls tab: {dropped} choice{(dropped == 1 ? string.Empty : "s")} dropped"
                        + (_theGames == null ? string.Empty : $", {putBack} of the game's keys put back")
                        + (stay ? ", the game's own options being open" : string.Empty)
                        + (putBack < moved.Count && !stay ? $", {moved.Count - putBack} of them not taken by the game" : string.Empty)
                        + ".");
                    if (stay)
                    {
                        return GameKeyChoiceWords.TheGamesKeysStay + unsaved;
                    }

                    return (putBack < moved.Count ? KeyChoiceWords.AllPutBack + " " + GameKeyChoiceWords.NotTaken : KeyChoiceWords.AllPutBack) + unsaved;
                },
                () => KeyChoiceWords.NothingPutBack));
        }

        /// <summary>The game's keys whose keyboard key is not the one they start with.</summary>
        private IReadOnlyList<GameKeyOption> MovedKeysOfTheGames() =>
            _theGames == null ? Array.Empty<GameKeyOption>() : _theGames.Keys().Where(option => _bindings.KeyOfTheGames(option.Id) != option.AtStart).ToArray();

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
            _choosingForTheGame = null;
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

        /// <summary>The name the game's tab gives a group; where its texts have none, the group's name in the game's code, logged once.</summary>
        private string GroupName(string group)
        {
            if (_theGames!.TryReadGroupName(group, out string name) && !string.IsNullOrWhiteSpace(name))
            {
                return name;
            }

            string inTheCode = KeyChoiceWords.NameInTheCode(group);
            _log.WarnOnce($"The game's texts have no name for its key group {group}: the Controls tab names it as the game's code does, \"{inTheCode}\".");
            return inTheCode;
        }

        /// <summary>A row of the game's: its name, and the key it has now, as the game's tab says them.</summary>
        private string RowOf(GameKeyOption option) => GameKeyChoiceWords.Row(_gameKeyName(option.Id), KeyName(_bindings.KeyOfTheGames(option.Id)));

        /// <summary>A key the game binds, as its tab says it; "no key" for none, and its number, logged once, where neither the game nor the mod has a name for it.</summary>
        private string KeyName(Key? key)
        {
            if (!(key is Key bound))
            {
                return KeyChoiceWords.NoKey;
            }

            if (NameOf(bound) is string name)
            {
                return name;
            }

            _log.WarnOnce($"The game's texts and the mod have no name for the key {(int)bound}: the Controls tab says its number.");
            return GameKeyChoiceWords.KeyNumber((int)bound);
        }

        /// <summary>A key as the game's tab says it; none where neither the game nor the mod has a name for it.</summary>
        private string? NameOf(Key key) => TheGamesKeys.Said(_bindings.Game, key);

        /// <summary>Period on a row of the game's: its explanation, as the game's tab shows it, and the key it starts with.</summary>
        private string Explain(GameKeyOption option) =>
            GameKeyChoiceWords.Explain(_theGames!.TryReadDescription(option.Id, out string description) ? description : string.Empty, KeyName(option.AtStart));

        /// <summary>Enter or Space on a row of the game's: the wait for the new key begins, unless the game's own options are open.</summary>
        private string Choose(GameKeyOption option)
        {
            if (_theGames!.IsTheGamesScreenOpen)
            {
                return GameKeyChoiceWords.TheGamesScreenIsOpen;
            }

            _choosingFor = null;
            _choosingForTheGame = option;
            _asked = null;
            _capture.Start();
            _modes.IsChoosingAKey = true;
            return GameKeyChoiceWords.Prompt(_gameKeyName(option.Id));
        }

        /// <summary>Backspace on a row of the game's: its keyboard key back, or first the question where another key has it now.</summary>
        private string PutBack(GameKeyOption option)
        {
            if (_theGames!.IsTheGamesScreenOpen)
            {
                return GameKeyChoiceWords.TheGamesScreenIsOpen;
            }

            if (_bindings.KeyOfTheGames(option.Id) == option.AtStart)
            {
                return GameKeyChoiceWords.HasItsDefault(_gameKeyName(option.Id));
            }

            return Decide(GameKeyChoiceRules.Judge(_bindings, option, option.AtStart, _theGames.Keys()));
        }

        /// <summary>The key pressed for a key of the game's, as the rules judge it.</summary>
        private string Judge(GameKeyOption option, KeyChord pressed)
        {
            if (IsKeyOf(ScreenActions.Back, pressed))
            {
                Stop();
                return GameKeyChoiceWords.Cancelled(RowOf(option));
            }

            if (NameOf(pressed.Key) == null)
            {
                Stop();
                return KeyChoiceWords.NoName;
            }

            return Decide(GameKeyChoiceRules.Judge(_bindings, option, pressed, _theGames!.Keys()));
        }

        /// <summary>A verdict on a key for one of the game's: refused, nothing to do, held at once, or said first, for Enter or Escape.</summary>
        private string Decide(GameKeyChoiceVerdict verdict)
        {
            GameKeyOption option = verdict.Option;
            string key = KeyName(verdict.Chord.Key);
            if (!verdict.IsAllowed)
            {
                Stop();
                return verdict.Refusal == GameKeyRefusal.HeldWith
                    ? GameKeyChoiceWords.HeldWith(verdict.Chord.SpokenAs(key))
                    : GameKeyChoiceWords.Fixed(key, verdict.FixedBy!.Chord.Spoken, verdict.FixedBy.Action);
            }

            if (verdict.ChangesNothing)
            {
                Stop();
                return RowOf(option) + ".";
            }

            if (verdict.Partner == null && verdict.Losing.Count == 0 && verdict.SetOffBy.Count == 0)
            {
                return HoldTheGames(verdict);
            }

            string? partner = verdict.Partner is GameKeyOption other ? _gameKeyName(other.Id) : null;
            return Ask(new Question(
                option.Id + "=" + verdict.Chord,
                GameKeyChoiceWords.Question(key, _gameKeyName(option.Id), verdict.PutsBack, partner, KeyName(verdict.Before), verdict.Losing, SetOff(verdict)),
                () => HoldTheGames(verdict),
                () => GameKeyChoiceWords.Cancelled(RowOf(option))));
        }

        /// <summary>What the question says of each key of the game's that a Shift or a Ctrl alone would set off, in the verdict's order.</summary>
        private string[] SetOff(GameKeyChoiceVerdict verdict) =>
            verdict.SetOffBy
                .GroupBy(clash => clash.Read.GameKey)
                .Select(clashes => GameKeyChoiceWords.SetOff(
                    KeyName(clashes.First().ReadOn), KeyName(KeyReader.OtherSide(clashes.First().ReadOn)), _gameKeyName(clashes.Key!.Value), clashes.ToArray()))
                .ToArray();

        /// <summary>
        /// A new key for one of the game's, taken: the game changes it, the key of the same group
        /// that had it gets the old one, and the mod's keys that would meet it lose theirs. Where
        /// the game takes one but not the other, the first is put back, so that no two keys of a
        /// group share one.
        /// </summary>
        private string HoldTheGames(GameKeyChoiceVerdict verdict)
        {
            Stop();
            GameKeyOption option = verdict.Option;
            Key key = verdict.Chord.Key;
            if (verdict.Before != key && !TryChange(option, key))
            {
                return GameKeyChoiceWords.NotTaken + " " + RowOf(option) + ".";
            }

            if (verdict.Partner is GameKeyOption partner && !TryChange(partner, verdict.Before))
            {
                TryChange(option, verdict.Before);
                return GameKeyChoiceWords.NotTaken + " " + RowOf(option) + ".";
            }

            string unsaved = verdict.Losing.Count == 0 ? string.Empty : Take(verdict.Apply(_bindings.Choices));
            _log.Info($"Key of the game's chosen on the Controls tab: {option.Id}={verdict.Chord}"
                + (verdict.Partner is GameKeyOption swapped ? $", swapped with {swapped.Id}, which has {verdict.Before?.ToString() ?? KeyFile.NoKey} now" : string.Empty)
                + (verdict.Losing.Count == 0 ? string.Empty : ", which " + string.Join(" and ", verdict.Losing.Select(loss => loss.Slot.Id)) + " lost")
                + (verdict.SetOffBy.Count == 0 ? string.Empty : ", set off by " + string.Join(", ", verdict.SetOffBy.Select(clash => clash.Action.Id).Distinct()))
                + ".");
            return RowOf(option) + "." + (verdict.Partner is GameKeyOption other ? " " + RowOf(other) + "." : string.Empty) + unsaved;
        }

        /// <summary>A key of the game's on a new key, through the game: a refusal is logged.</summary>
        private bool TryChange(GameKeyOption option, Key? key)
        {
            if (_theGames!.TryChange(option.Id, key))
            {
                return true;
            }

            _log.Warn($"The game did not take {key?.ToString() ?? KeyFile.NoKey} for its key {option.Id} on the Controls tab; it keeps the key it had.");
            return false;
        }

        /// <summary>Whether the key pressed is one of the action's, whatever was held with it: the question's Enter and Escape are the screens' own.</summary>
        private static bool IsKeyOf(KeyAction action, KeyChord pressed) => action.Defaults.Any(chord => chord.Key == pressed.Key);

        /// <summary>The item of a row of the game's own keys: Period reads its explanation (ModOptionsScreen).</summary>
        internal sealed class TheGamesKey
        {
            private readonly Func<string> _explain;

            internal TheGamesKey(GameKeyOption option, Func<string> explain)
            {
                Option = option;
                _explain = explain;
            }

            internal GameKeyOption Option { get; }

            internal string Explain() => _explain();
        }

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
