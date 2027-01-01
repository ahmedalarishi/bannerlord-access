using System;
using System.Collections.Generic;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A story notice as the game keeps it (SceneNotificationVM and GauntletSceneNotification, read
    /// from the game's code, v1.5.7). One view model serves every notice: the words and the flags
    /// of the buttons come first, each told of, and the flag that the notice is up last. A close
    /// takes that flag down before the words go. The picture is made a frame after the notice came
    /// up. Until then the right button breaks off at once, and whatever closes the notice breaks
    /// off behind the close, before what it should lead to.
    /// </summary>
    [StandsFor("TaleWorlds.Core.ViewModelCollection.Information.SceneNotificationVM")]
    internal sealed class FakeSceneNotification
    {
        private readonly List<object> _affirmativeHintTooltipProperties = new List<object>();

        [OnlyInTheFake]
        private Words _now = new Words();

        [OnlyInTheFake]
        private bool _affirmed;

        /// <summary>What the game's data gives a notice. A notice without buttons has only a title.</summary>
        internal sealed class Words
        {
            public string Title { get; set; } = string.Empty;

            public string Description { get; set; } = string.Empty;

            /// <summary>The right button's text; null where the notice has none.</summary>
            public string? Affirmative { get; set; }

            public string AffirmativeNote { get; set; } = string.Empty;

            /// <summary>The title the notice takes on once that button is pressed.</summary>
            public string AffirmativeTitle { get; set; } = string.Empty;

            /// <summary>The left button's text; null where the notice has none.</summary>
            public string? Negative { get; set; }

            /// <summary>What the mouse shows over the right button, and what it shows with the key for more held. Null where there is nothing.</summary>
            public string? Tooltip { get; set; }

            public string? LongTooltip { get; set; }
        }

        public bool IsShown { get; private set; }

        /// <summary>The picture is loaded and fades in: nothing the mod waits for (round 154).</summary>
        public bool IsReady { get; set; }

        public string TitleText => _now.Title;

        public string DescriptionText => _now.Description;

        public string AffirmativeDescription => _now.AffirmativeNote;

        public string CancelDescription => string.Empty;

        public string ButtonOkLabel => _now.Affirmative ?? string.Empty;

        public string ButtonCancelLabel => _now.Negative ?? string.Empty;

        public bool IsButtonOkShown => _now.Affirmative != null;

        public bool IsButtonCancelShown => _now.Negative != null;

        public string AffirmativeTitleText => _now.AffirmativeTitle;

        public object? Scene { get; private set; }

        public FakeBasicTooltip? AffirmativeHint { get; private set; }

        /// <summary>Tells the mod of a change, as the game's property events do.</summary>
        [OnlyInTheFake]
        public Action<string>? Tell { get; set; }

        /// <summary>What the game did because of a button, in order.</summary>
        [OnlyInTheFake]
        public List<string> Did { get; } = new List<string>();

        /// <summary>The next press of a button breaks off with an error in the game: the right one before it does anything, the left one behind the close.</summary>
        [OnlyInTheFake]
        public bool Fails { get; set; }

        /// <summary>The next close breaks off with the notice still up.</summary>
        [OnlyInTheFake]
        public bool DoesNotClose { get; set; }

        /// <summary>What the game does behind the notice as the left button is pressed.</summary>
        [OnlyInTheFake]
        public Action? WhenForgotten { get; set; }

        /// <summary>What the game does as the right button is pressed. The notice is still up then.</summary>
        [OnlyInTheFake]
        public Action? WhenAffirmed { get; set; }

        /// <summary>The game shows a notice. Its picture is there from the next frame on.</summary>
        [OnlyInTheFake]
        public void ComesUp(Words words, bool withItsPicture = true)
        {
            _now = words;
            _affirmed = false;
            TellOfTheWords();
            _affirmativeHintTooltipProperties.Clear();
            if (words.Tooltip != null && words.LongTooltip != null)
            {
                _affirmativeHintTooltipProperties.Add(new FakeTooltipRow(string.Empty, words.Tooltip, onlyShort: true));
                _affirmativeHintTooltipProperties.Add(new FakeTooltipRow(string.Empty, words.LongTooltip, onlyExtended: true));
            }
            else if (words.Tooltip != null)
            {
                _affirmativeHintTooltipProperties.Add(new FakeTooltipRow(string.Empty, words.Tooltip));
            }

            AffirmativeHint = new FakeBasicTooltip(() => _affirmativeHintTooltipProperties);
            Tell?.Invoke("AffirmativeHint");
            IsShown = true;
            Tell?.Invoke("IsShown");
            if (withItsPicture)
            {
                ItsPictureComes();
            }
        }

        [OnlyInTheFake]
        public void ItsPictureComes()
        {
            Scene = new object();
            Tell?.Invoke("Scene");
        }

        /// <summary>Other words come while the notice is up. No notice of v1.5.7 does it.</summary>
        [OnlyInTheFake]
        public void AsksSomethingElse(string title)
        {
            _now.Title = title;
            Tell?.Invoke("TitleText");
        }

        public void ExecuteAffirmativeProcess()
        {
            FailWhereTheGameWould(Scene);
            _affirmed = true;
            Did.Add("affirmed");
            WhenAffirmed?.Invoke();
        }

        public void ExecuteNegativeProcess()
        {
            object? scene = Scene;
            Close();
            FailWhereTheGameWould(scene);
            Did.Add("forgotten");
            WhenForgotten?.Invoke();
        }

        /// <summary>What the right button means is done here, and only where it was pressed before (HeroExecutionSceneNotificationData).</summary>
        public void ExecuteClose()
        {
            if (DoesNotClose)
            {
                DoesNotClose = false;
                throw new InvalidOperationException("The notice did not close.");
            }

            object? scene = Scene;
            Close();
            FailWhereTheGameWould(scene);
            Did.Add(_affirmed ? "closed, and the deed is done" : "closed");
        }

        private void FailWhereTheGameWould(object? scene)
        {
            if (scene == null)
            {
                throw new InvalidOperationException("The notice has no scene yet.");
            }

            if (Fails)
            {
                Fails = false;
                throw new InvalidOperationException("Something in the game went wrong.");
            }
        }

        [OnlyInTheFake]
        private void Close()
        {
            IsShown = false;
            Tell?.Invoke("IsShown");
            _now = new Words();
            Scene = null;
            Tell?.Invoke("Scene");
            TellOfTheWords();
        }

        private void TellOfTheWords()
        {
            foreach (string property in new[]
            {
                "TitleText", "DescriptionText", "AffirmativeDescription", "CancelDescription", "IsButtonOkShown", "IsButtonCancelShown",
                "ButtonOkLabel", "ButtonCancelLabel", "AffirmativeTitleText",
            })
            {
                Tell?.Invoke(property);
            }
        }
    }
}
