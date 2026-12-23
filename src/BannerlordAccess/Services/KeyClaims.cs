using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Whose a key press is, the mod's or the game's (round 148, stage four of
    /// docs/INPUT-SYSTEM.md). A filter stands in front of the object that the game asks for
    /// every key, and asks here what the game is told. The mod claims a key for as long as it
    /// acts on it, and a claimed press is "not pressed" for the game.
    ///
    /// The safeguards are part of the plan, and each has its test:
    ///
    ///  - A press has one owner, from when the key goes down until it is up. The first time
    ///    the keyboard says yes to a question about it, the claims of that moment decide, and
    ///    every later answer follows. So a claim that ends while a key is held, or a Ctrl that
    ///    is let go before its letter, leaves no half key with the game. A key that goes down
    ///    again in the very next frame is a press of its own (round 158).
    ///  - A claim lapses by itself after a few frames. The part of the mod that acts on the
    ///    key renews it in every frame; if that part stops, for whatever reason, the game has
    ///    its key back.
    ///  - Escape, Shift, Ctrl, Alt and F11, the way to the mod's options, are never taken. The
    ///    mouse and the controller have no name in <see cref="Key"/>, so nothing can claim them.
    ///    A chord on such a key is left out and logged, and never stops the mod: since round 153
    ///    a key a player chose comes this way too.
    ///  - The keys a player chooses come in at once (<see cref="Reset"/>). A press that goes on
    ///    then keeps its owner until its key is up.
    ///  - A fault in here lets everything through from then on, and is logged.
    ///
    /// The game asks hundreds of questions in a frame, and nearly all are answered with "no":
    /// those are handed on at once. The keyboard itself is asked only whether a claimed key
    /// that is down is up again, once a frame, and for Shift and Ctrl where a claim names one.
    /// </summary>
    internal sealed class KeyClaims : IKeyJudge
    {
        /// <summary>
        /// How many frames a claim holds without being renewed. The game reads some keys before
        /// the mod's turn in a frame and some after it, and the order of a frame's steps is set
        /// beneath the game's managed code: a claim has to reach into the next frame whole.
        /// </summary>
        internal const int FramesAClaimHolds = 3;

        /// <summary>The game's own number of key codes (Input.NumberOfKeys, v1.5.7).</summary>
        private const int Codes = 256;

        private static readonly Key[] NeverTaken =
        {
            Key.Escape, Key.LeftShift, Key.RightShift, Key.LeftControl, Key.RightControl, Key.LeftAlt, Key.RightAlt, Key.F11,
        };

        /// <summary>Whether the key is one the game always has: a player cannot choose it (KeyChoiceRules).</summary>
        internal static bool IsNeverTaken(Key key) => Array.IndexOf(NeverTaken, key) >= 0;

        private readonly IInputSource _keyboard;
        private readonly LogService _log;
        private ClaimedKey[] _keys;

        /// <summary>The same keys by their code, so that a question costs one look.</summary>
        private readonly ClaimedKey?[] _byCode = new ClaimedKey?[Codes];

        private int _framesCounted;
        private long _questions;
        private int _questionsInThisFrame;
        private int _mostInAFrame;

        /// <param name="keyboard">The keyboard beneath the filter, as the mod itself reads it.</param>
        /// <param name="chords">Every chord that may be claimed. A claim on any other is nothing.</param>
        /// <param name="log">Where a fault is written.</param>
        internal KeyClaims(IInputSource keyboard, IEnumerable<KeyChord> chords, LogService log)
        {
            _keyboard = keyboard ?? throw new ArgumentNullException(nameof(keyboard));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _keys = Array.Empty<ClaimedKey>();
            Reset(chords ?? throw new ArgumentNullException(nameof(chords)));
        }

        private enum Owner
        {
            Nobody,
            Game,
            Mod,
        }

        /// <summary>How many frames began: while the game asks the filter, this grows with every frame.</summary>
        internal long Frames { get; private set; }

        /// <summary>A fault happened in here: nothing is kept from the game any more.</summary>
        internal bool IsBroken { get; private set; }

        /// <summary>
        /// The chords that may be claimed from now on, in place of those before (round 153: the
        /// keys a player chose). A key whose press goes on keeps its owner until it is up, so no
        /// half key is left with the game; one that nobody claims any more is let go after that.
        /// </summary>
        internal void Reset(IEnumerable<KeyChord> chords)
        {
            var fresh = new List<ClaimedKey>();
            foreach (IGrouping<Key, KeyChord> chordsOfAKey in chords.GroupBy(chord => chord.Key))
            {
                int code = (int)chordsOfAKey.Key;
                if (NeverTaken.Contains(chordsOfAKey.Key) || code < 0 || code >= Codes)
                {
                    _log.WarnOnce($"{chordsOfAKey.Key} is a key that is never taken from the game: a claim on it is left out, and the game has its every press.");
                    continue;
                }

                fresh.Add(new ClaimedKey(chordsOfAKey.Key, chordsOfAKey.Select(chord => new ClaimedChord(chord)).ToArray()));
            }

            foreach (ClaimedKey before in _keys.Where(key => key.Owner != Owner.Nobody))
            {
                ClaimedKey? now = fresh.Find(key => key.Key == before.Key);
                if (now == null)
                {
                    now = new ClaimedKey(before.Key, Array.Empty<ClaimedChord>());
                    fresh.Add(now);
                }

                now.Owner = before.Owner;
                now.PressesKept = before.PressesKept;
            }

            Array.Clear(_byCode, 0, _byCode.Length);
            _keys = fresh.ToArray();
            foreach (ClaimedKey key in _keys)
            {
                _byCode[(int)key.Key] = key;
            }
        }

        /// <summary>The mod acts on this chord in this frame, and wants its presses for itself.</summary>
        internal void Claim(KeyChord chord)
        {
            ClaimedKey? key = Find(chord.Key);
            if (key == null)
            {
                return;
            }

            foreach (ClaimedChord claimed in key.Chords)
            {
                if (claimed.Chord.Modifiers == chord.Modifiers && claimed.Chord.IsExact == chord.IsExact)
                {
                    claimed.HoldsUntil = Frames + FramesAClaimHolds;
                }
            }
        }

        /// <summary>
        /// The mod is about to act on the press of a key that went down, and the press must not
        /// act twice (round 158): it is the mod's from now on until the key is up. False where
        /// the game has it already, having asked before the claim stood, and where nothing can
        /// be kept from the game: the press is then the game's, if it does anything with that key
        /// (<see cref="KeyReader.WentDownAlone"/>).
        /// </summary>
        internal bool Keep(Key key)
        {
            ClaimedKey? claimed = Find(key);
            if (IsBroken || claimed == null)
            {
                return false;
            }

            if (claimed.Owner == Owner.Nobody)
            {
                GiveToTheMod(claimed);
            }

            return claimed.Owner == Owner.Mod;
        }

        /// <summary>
        /// What the game is told of a key: what the keyboard says, unless the press is the
        /// mod's. The same for every question, whether it went down, is down or came up.
        /// </summary>
        public bool Tell(Key key, bool keyboardSays)
        {
            _questionsInThisFrame++;
            if (!keyboardSays || IsBroken)
            {
                return keyboardSays;
            }

            ClaimedKey? claimed = Find(key);
            if (claimed == null)
            {
                return true;
            }

            try
            {
                if (claimed.Owner == Owner.Nobody)
                {
                    Decide(claimed);
                }

                return claimed.Owner == Owner.Game;
            }
            catch (Exception exception)
            {
                Break(exception);
                return true;
            }
        }

        /// <summary>The game has read its keyboard anew: a frame begins, and the presses that ended before it are over.</summary>
        public void NextFrame()
        {
            Frames++;
            _framesCounted++;
            _questions += _questionsInThisFrame;
            _mostInAFrame = Math.Max(_mostInAFrame, _questionsInThisFrame);
            _questionsInThisFrame = 0;
            if (IsBroken)
            {
                return;
            }

            try
            {
                bool letGo = false;
                foreach (ClaimedKey key in _keys)
                {
                    if (key.Owner != Owner.Nobody && IsOver(key.Key))
                    {
                        key.Owner = Owner.Nobody;
                        letGo |= key.Chords.Length == 0;
                    }
                }

                if (letGo)
                {
                    LetGoOfTheUnclaimed();
                }
            }
            catch (Exception exception)
            {
                Break(exception);
            }
        }

        /// <summary>
        /// Whether the press a key had is over: the frame of its release has passed, and the key
        /// is up, or has gone down again. That frame is still the press's own, also where the
        /// key goes down again within it: the press that begins there keeps the owner, or the
        /// game would see one half of it.
        /// </summary>
        private bool IsOver(Key key) => !_keyboard.IsKeyReleased(key) && (!_keyboard.IsKeyDown(key) || _keyboard.IsKeyPressed(key));

        /// <summary>What was counted since the last time, over whole frames; the count begins anew.</summary>
        internal KeyTally TakeTally()
        {
            var tally = new KeyTally(
                _framesCounted,
                _questions,
                _mostInAFrame,
                _keys.Where(key => key.PressesKept > 0).Select(key => (key.Key, key.PressesKept)).ToArray());
            _framesCounted = 0;
            _questions = 0;
            _mostInAFrame = 0;
            foreach (ClaimedKey key in _keys)
            {
                key.PressesKept = 0;
            }

            return tally;
        }

        /// <summary>A key that kept its owner past <see cref="Reset"/> and is up now: nobody claims it any more.</summary>
        private void LetGoOfTheUnclaimed()
        {
            foreach (ClaimedKey key in _keys.Where(key => key.Chords.Length == 0 && key.Owner == Owner.Nobody))
            {
                _byCode[(int)key.Key] = null;
            }

            _keys = _keys.Where(key => key.Chords.Length > 0 || key.Owner != Owner.Nobody).ToArray();
        }

        private ClaimedKey? Find(Key key)
        {
            int code = (int)key;
            return code >= 0 && code < Codes ? _byCode[code] : null;
        }

        private void Decide(ClaimedKey key)
        {
            foreach (ClaimedChord claimed in key.Chords)
            {
                if (claimed.HoldsUntil >= Frames && IsMet(claimed.Chord))
                {
                    GiveToTheMod(key);
                    return;
                }
            }

            key.Owner = Owner.Game;
        }

        private static void GiveToTheMod(ClaimedKey key)
        {
            key.Owner = Owner.Mod;
            key.PressesKept++;
        }

        private static bool SaysNothingOfWhatIsHeld(KeyChord chord) => chord.Modifiers == KeyModifiers.None && !chord.IsExact;

        /// <summary>Whether the chord is met by what is held. Shift and Ctrl are read only for a chord that says something about them.</summary>
        private bool IsMet(KeyChord chord) => SaysNothingOfWhatIsHeld(chord) || chord.IsMetBy(KeyReader.ModifiersOn(_keyboard));

        private void Break(Exception exception)
        {
            IsBroken = true;
            _log.Error(
                "The filter in front of the game's keys failed. From now on it keeps nothing from the game, and every key acts as it does without it.",
                exception);
        }

        /// <summary>A key that may be claimed, with whose its press is for as long as there is one.</summary>
        private sealed class ClaimedKey
        {
            internal ClaimedKey(Key key, ClaimedChord[] chords)
            {
                Key = key;
                Chords = chords;
            }

            internal Key Key { get; }

            internal ClaimedChord[] Chords { get; }

            internal Owner Owner { get; set; }

            internal int PressesKept { get; set; }
        }

        /// <summary>A chord that may be claimed, and the last frame in which its claim holds.</summary>
        private sealed class ClaimedChord
        {
            internal ClaimedChord(KeyChord chord)
            {
                Chord = chord;
            }

            internal KeyChord Chord { get; }

            internal long HoldsUntil { get; set; } = -1;
        }
    }

    /// <summary>
    /// What the game asked of its keyboard over a stretch of frames, and which presses were
    /// kept from it (round 148): for the log, which says with it what the filter costs.
    /// </summary>
    internal sealed class KeyTally
    {
        internal KeyTally(int frames, long questions, int mostInAFrame, IReadOnlyList<(Key Key, int Presses)> kept)
        {
            Frames = frames;
            Questions = questions;
            MostInAFrame = mostInAFrame;
            Kept = kept;
        }

        internal int Frames { get; }

        internal long Questions { get; }

        internal int MostInAFrame { get; }

        /// <summary>The keys whose presses the game did not see, each with how many.</summary>
        internal IReadOnlyList<(Key Key, int Presses)> Kept { get; }
    }
}
