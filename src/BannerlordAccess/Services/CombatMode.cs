using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The combat mode of a scene (round 148, stage five of docs/INPUT-SYSTEM.md): while it is
    /// on, the keys that name it in Services/SceneActions are the mod's alone. Here stands when
    /// it is on, and what the player hears of it. <see cref="KeyModes"/> says what that makes of
    /// a key.
    ///
    /// By itself it goes with the game's mark of the scene. It is on in a fight, and in stealth,
    /// where the game fights without another mark; and from end to end in the few fights that
    /// the game does not mark at all, which SceneKind tells. A talk, a barter and a scene that
    /// is only watched come in between: they leave it as it was. A battle's deployment is no
    /// fight yet.
    ///
    /// The player can switch it by hand, and that holds until a fight begins or ends, or the
    /// scene does. Between the rounds of a tournament the game keeps its mark, so there it goes
    /// on holding. An ambush that is discovered is a fight that begins. A fight may end and a talk
    /// begin in one go, as after an arena's round; so each change of the mark is taken as the game
    /// makes it, and not only the mark that a frame finds.
    ///
    /// Each change is said once, and only when the scene has the keys: the word for a change
    /// under a screen of the game waits until that screen is gone.
    ///
    /// One of these lives as long as the game runs; each scene tells it when it begins and ends.
    /// </summary>
    internal sealed class CombatMode
    {
        internal const string OnLine = "Combat mode on.";
        internal const string OffLine = "Combat mode off.";
        internal const string SwitchedOffLine = "Combat mode is switched off in settings.txt.";
        internal const string NotAvailableLine = "Combat mode is not available: the game hears the fight's keys as well.";

        private readonly KeyModes _modes;
        private readonly IScreenReaderService _screenReader;

        private bool _isUnmarkedFight;
        private Stretch _stretch;

        /// <summary>The player's own switch, for as long as it holds. None: the mode goes by the stretch.</summary>
        private bool? _byHand;

        /// <summary>The game's photo mode is up, which has keys of its own: the mode rests.</summary>
        private bool _inPhotoMode;

        /// <summary>What the player knows: the mode as it was said last, or off, as a scene begins.</summary>
        private bool _said;

        private bool _saidNotAvailable;

        internal CombatMode(KeyModes modes, IScreenReaderService screenReader)
        {
            _modes = modes ?? throw new ArgumentNullException(nameof(modes));
            _screenReader = screenReader ?? throw new ArgumentNullException(nameof(screenReader));
        }

        /// <summary>The stretches of a scene that the mode tells apart: from one to another a fight begins or ends.</summary>
        private enum Stretch
        {
            NoFight,
            Stealth,
            Fight,
        }

        private bool IsOn => _byHand ?? _stretch != Stretch.NoFight;

        /// <summary>A scene begins, without the mode until its first frame says otherwise.</summary>
        /// <param name="isUnmarkedFight">The scene is a fight from end to end that the game does not mark as one (SceneKind).</param>
        internal void BeginScene(bool isUnmarkedFight)
        {
            _isUnmarkedFight = isUnmarkedFight;
            _stretch = Stretch.NoFight;
            _byHand = null;
            _inPhotoMode = false;
            _said = false;
            Apply();
        }

        /// <summary>The scene ends, and the mode with it, without a word.</summary>
        internal void EndScene() => BeginScene(isUnmarkedFight: false);

        /// <summary>The game has just changed its mark of the scene. Nothing is said yet: the next frame that has the keys does that.</summary>
        /// <param name="mark">The mark as it is now.</param>
        internal void MarkChanged(SceneMark mark)
        {
            Stretch stretch = StretchOf(mark);
            if (stretch != _stretch)
            {
                _stretch = stretch;
                _byHand = null;
            }

            Apply();
        }

        /// <summary>One frame of the scene, before its keys are read.</summary>
        /// <param name="mark">The game's mark of the scene, as it is in this frame: the mark that a scene begins with is told by no change.</param>
        /// <param name="inPhotoMode">The game's photo mode is up.</param>
        /// <param name="keysAreLive">The scene has the keys in this frame: what changed is said now.</param>
        internal void Follow(SceneMark mark, bool inPhotoMode, bool keysAreLive)
        {
            MarkChanged(mark);
            _inPhotoMode = inPhotoMode;
            Apply();
            if (keysAreLive && !inPhotoMode)
            {
                SayWhatChanged();
            }
        }

        /// <summary>The player's key for it.</summary>
        internal void Toggle()
        {
            if (_modes.Use != KeyModeUse.InUse)
            {
                _screenReader.Announce(
                    _modes.Use == KeyModeUse.SwitchedOff ? SwitchedOffLine : NotAvailableLine, AnnouncementPriority.Interrupt);
                return;
            }

            _byHand = !IsOn;
            Apply();
            Say(AnnouncementPriority.Interrupt);
        }

        private Stretch StretchOf(SceneMark mark)
        {
            switch (mark)
            {
                case SceneMark.Conversation:
                case SceneMark.Barter:
                case SceneMark.CutScene:
                    return _stretch;
                case SceneMark.Battle:
                case SceneMark.Tournament:
                case SceneMark.Duel:
                    return Stretch.Fight;
                case SceneMark.Stealth:
                    return Stretch.Stealth;
                default:
                    return _isUnmarkedFight ? Stretch.Fight : Stretch.NoFight;
            }
        }

        private void Apply() => _modes.Set(KeyMode.Combat, IsOn && !_inPhotoMode);

        private void SayWhatChanged()
        {
            switch (_modes.Use)
            {
                case KeyModeUse.InUse:
                    if (IsOn != _said)
                    {
                        Say(AnnouncementPriority.High);
                    }

                    break;

                case KeyModeUse.NotAvailable:
                    _said = false;
                    if (IsOn && !_saidNotAvailable)
                    {
                        _saidNotAvailable = true;
                        _screenReader.Announce(NotAvailableLine, AnnouncementPriority.High);
                    }

                    break;

                default:
                    // Switched off by a line of settings.txt, which the log named at the start.
                    _said = false;
                    break;
            }
        }

        private void Say(AnnouncementPriority priority)
        {
            _said = IsOn;
            _screenReader.Announce(IsOn ? OnLine : OffLine, priority);
        }
    }
}
