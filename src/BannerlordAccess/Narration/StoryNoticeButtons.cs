using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The buttons of the story notice that is up, for as long as that one is (round 159, the
    /// owner's choice): the arrows go to them as to the rows of a screen, Enter or Space presses
    /// the one under the cursor, and Escape the one that calls the notice off. A question presses
    /// none before one is chosen, so an Enter out of habit executes nobody. A notice with one
    /// button has it on Enter from anywhere.
    ///
    /// After a press the notice stays up with a new title, and Enter closes it: only then the game
    /// does what the button means. That a button was pressed is known to the notice's picture and
    /// to nothing else: at the click it goes into its last state, in which no button can be clicked
    /// and a click anywhere closes (SceneWidget and HeroExecutionSceneNotificationData, read from
    /// the game's code, v1.5.7). So the buttons themselves are asked at every key, and a click of
    /// the mouse counts as well.
    /// </summary>
    internal sealed class StoryNoticeButtons
    {
        private readonly object _viewModel;
        private readonly string _isUp;
        private readonly StoryNoticeQuestion _question;
        private readonly IMovieButtons? _movie;
        private readonly LogService _log;
        private readonly ListNavigator _list;

        /// <summary>A button was pressed here, whatever came of it: the notice waits for none any more.</summary>
        private bool _wasPressed;
        private bool _hasFailed;
        private bool _saidThatItIsNotReady;

        /// <param name="viewModel">The notice's.</param>
        /// <param name="isUp">The flag that a notice is up.</param>
        /// <param name="question">What it is made of.</param>
        /// <param name="movie">The way to the buttons themselves; null where there is none.</param>
        /// <param name="log">Where a press is noted, and a failed one.</param>
        internal StoryNoticeButtons(object viewModel, string isUp, StoryNoticeQuestion question, IMovieButtons? movie, LogService log)
        {
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            _isUp = isUp ?? throw new ArgumentNullException(nameof(isUp));
            _question = question ?? throw new ArgumentNullException(nameof(question));
            _movie = movie;
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _list = new ListNavigator(PanelRow.ToSource(() => Shown().ConvertAll(button =>
                new PanelRow(() => Label(button), identity: button.Id, details: () => Text(button.NoteProperty)))));
        }

        /// <summary>Whether the notice has buttons at all, pressed or not.</summary>
        internal bool HasAny => Shown().Count > 0;

        /// <summary>
        /// Whether the notice waits for one of them now. Where it does not, Enter closes it. Before
        /// the picture is made none can have been pressed, and what is left of the notice before
        /// it is not asked.
        /// </summary>
        internal bool AreWaiting => !_wasPressed && Shown().Exists(button => !IsItsPictureMade || (_movie?.CanBeClicked(button.Id) ?? true));

        /// <summary>The notice as it stands now, with the keys to its buttons. Null where it has none, or where a press of one failed: it is then a notice like the others.</summary>
        internal string? Now => !HasAny || _hasFailed ? null : AreWaiting ? TheQuestion() : TheAnswer();

        /// <summary>What takes the player on from here.</summary>
        internal string WayOn => AreWaiting ? StoryNoticeWords.WayTo(Labels()) : StoryNoticeWords.EnterClosesIt;

        /// <summary>The button the cursor is on; null above them.</summary>
        internal StoryNoticeQuestion.Button? UnderTheCursor
        {
            get
            {
                List<StoryNoticeQuestion.Button> shown = Shown();
                int row = _list.CurrentIndex;
                return row >= 0 && row < shown.Count ? shown[row] : null;
            }
        }

        /// <summary>The button of Enter: the one under the cursor, or the only one there is.</summary>
        internal StoryNoticeQuestion.Button? OfEnter => UnderTheCursor ?? (Shown() is { Count: 1 } only ? only[0] : null);

        /// <summary>The button of Escape; null where the notice cannot be called off.</summary>
        internal StoryNoticeQuestion.Button? OfEscape => Shown().Find(button => button.IsEscapes);

        /// <summary>Why a key pressed no button: with several, none is chosen yet.</summary>
        internal string NoneChosen => Shown().Count > 1 ? StoryNoticeWords.NoneChosenYet(Labels()) : ScreenRefusals.AStoryNoticeIsUp(WayOn);

        // ---- the keys that go to a button or read one ----

        internal string? Next() => _list.MoveNext();

        /// <summary>From the first button back to the notice's own text, as on every screen.</summary>
        internal string? Previous() => _list.IsAtTop ? ReadTheNotice() : _list.MovePrevious();

        internal string? Last() => _list.MoveToLast();

        internal string? ReadTheNotice()
        {
            _list.MoveToHeader();
            return TheQuestion();
        }

        /// <summary>What the mouse shows over the button, all of it. Null where the cursor is on none.</summary>
        internal string? Details() => UnderTheCursor is { } button ? Tooltip(button) ?? ListNavigator.NoDetails : null;

        // ---- a press ----

        /// <summary>Presses the button as a click of the mouse does. False where nothing came of it, and the refusal says why.</summary>
        internal bool TryPress(StoryNoticeQuestion.Button button, out string refusal)
        {
            // Said once: should the picture never come, the next press goes through, and the way out
            // is open.
            if (!_saidThatItIsNotReady && !IsItsPictureMade)
            {
                _saidThatItIsNotReady = true;
                refusal = StoryNoticeWords.NotReadyYet;
                return false;
            }

            string label = Label(button);
            _wasPressed = true;
            bool pressed = _movie?.CanBeClicked(button.Id) == null
                ? ReflectionAccess.InvokeParameterlessMethod(_viewModel, button.Method, _log)
                : _movie.Press(button.Id);
            if (!pressed)
            {
                _hasFailed = true;
                _log.Warn($"The button '{label}' of a story notice could not be pressed. Enter closes the notice now.");
                refusal = StoryNoticeWords.DidNotWork(label, isStillUp: Is(_isUp));
                return false;
            }

            _log.Info($"The button '{label}' of a story notice was pressed.");
            refusal = string.Empty;
            return true;
        }

        // ---- the notice, read anew each time ----

        /// <summary>The buttons the notice has, in their order; none while no notice is up.</summary>
        private List<StoryNoticeQuestion.Button> Shown() => Is(_isUp)
            ? _question.Buttons.Where(button => Is(button.ShownProperty)).ToList()
            : new List<StoryNoticeQuestion.Button>();

        /// <summary>The game makes it a frame after the notice came up, and its buttons fail before that (GauntletSceneNotification, read from the game's code, v1.5.7).</summary>
        private bool IsItsPictureMade => ReflectionAccess.ReadProperty<object>(_viewModel, _question.PictureProperty, _log) != null;

        private string TheQuestion()
        {
            var parts = new List<string> { "Notice", Text(_question.TitleProperty), Sentences.OfLines(Text(_question.DescriptionProperty)) };
            if (Shown() is { Count: 1 } only)
            {
                parts.Add(Text(only[0].NoteProperty)); // several have it on their rows
            }

            parts.AddRange(StoryNoticeWords.KeysTo(Labels(), OfEscape is { } escapes ? Label(escapes) : null));
            return Sentences.Join(parts);
        }

        private string TheAnswer()
        {
            string title = Text(_question.AnsweredTitleProperty);
            return Sentences.Join(new[] { title.Length > 0 ? title : Text(_question.TitleProperty), StoryNoticeWords.PressEnterToContinue });
        }

        private List<string> Labels() => Shown().ConvertAll(Label);

        private string Label(StoryNoticeQuestion.Button button)
        {
            string label = Text(button.LabelProperty);
            return label.Length > 0 ? label : FallbackNames.UnnamedItem();
        }

        private string? Tooltip(StoryNoticeQuestion.Button button)
        {
            if (button.TooltipProperty == null)
            {
                return null;
            }

            object? tooltip = ReflectionAccess.ReadProperty<object>(_viewModel, button.TooltipProperty, _log);
            string text = Sentences.OfLines(TooltipReader.ReadBasicTooltip(tooltip, _log, longerView: true));
            return text.Length > 0 ? text : null;
        }

        private bool Is(string property) => ReflectionAccess.ReadProperty<bool>(_viewModel, property, _log);

        private string Text(string property) => (ReflectionAccess.ReadProperty<string>(_viewModel, property, _log) ?? string.Empty).Trim();
    }
}
