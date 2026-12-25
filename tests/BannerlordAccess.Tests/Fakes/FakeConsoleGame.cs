using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The game's dialog for a text, as its view model is (v1.5.7): its setters tell of a
    /// change. When it has closed, its texts are gone.
    /// </summary>
    [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.Inquiries.TextQueryPopUpVM")]
    internal sealed class FakeTextDialog
    {
        [OnlyInTheFake]
        private readonly Action<object, string> _changed;

        /// <summary>The game keeps its own on the base type of its dialogs, where a read by name does not see it.</summary>
        [OnlyInTheFake]
        private string? _popUpLabel;

        private string? _inputText = string.Empty;

        public FakeTextDialog(Action<object, string> changed)
        {
            _changed = changed;
        }

        public string? TitleText { get; set; }

        public string? PopUpLabel
        {
            get => _popUpLabel;
            set => Set(ref _popUpLabel, value, "PopUpLabel");
        }

        public string? InputText
        {
            get => _inputText;
            set => Set(ref _inputText, value, "InputText");
        }

        public bool IsInputObfuscated { get; set; }

        public bool IsButtonOkShown { get; set; }

        public string? ButtonOkLabel { get; set; }

        public bool IsButtonCancelShown { get; set; }

        public string? ButtonCancelLabel { get; set; }

        public FakeHint DoneButtonDisabledReasonHint { get; } = new FakeHint();

        private void Set(ref string? field, string? value, string name)
        {
            if (value != field)
            {
                field = value;
                _changed(this, name);
            }
        }
    }

    /// <summary>
    /// The game behind the mod's console: its dialog for a text, which comes up and goes as the
    /// game's does, with the narration told of each, and commands that a test scripts.
    /// </summary>
    internal sealed class FakeConsoleGame : IConsoleGame
    {
        private readonly Func<NarrationCoordinator> _narration;
        private Action? _closedByThePlayer;

        /// <param name="narration">What is told of the dialog. It is asked for when it is needed: the mod's root makes its own.</param>
        public FakeConsoleGame(Func<NarrationCoordinator> narration)
        {
            _narration = narration;
        }

        /// <summary>The dialog that is up, the console's or one of the game's own.</summary>
        public FakeTextDialog? Window { get; private set; }

        public List<string> Ran { get; } = new List<string>();

        /// <summary>What a command answers. It may throw.</summary>
        public Func<string, string?> Answer { get; set; } = command => "Ok.";

        public string[] Commands { get; set; } = { "campaign.add_gold", "campaign.add_item", "campaign.show", "config.cheat_mode" };

        public bool HasADialogUp => Window != null;

        /// <summary>The game brings up no dialog, as before it has made what shows them.</summary>
        public bool BringsUpNoDialog { get; set; }

        public void OpenTheWindow(string title, string text, Action closedByThePlayer)
        {
            if (BringsUpNoDialog)
            {
                return;
            }

            _closedByThePlayer = closedByThePlayer;
            NarrationCoordinator narration = _narration();
            var dialog = new FakeTextDialog((viewModel, property) => narration.OnViewModelPropertyChanged(viewModel, property))
            {
                TitleText = title,
                PopUpLabel = text,
                IsButtonCancelShown = true,
                ButtonCancelLabel = "Close",
            };
            Window = dialog;
            narration.OnMovieLoaded("TextQueryPopup", dialog, () => Window == dialog, () => Window == dialog);
        }

        public void CloseTheWindow()
        {
            FakeTextDialog? dialog = Window;
            Window = null;
            _narration().OnMovieReleased(dialog);
        }

        /// <summary>Escape, which the game reads: the action of the button first, then the dialog goes.</summary>
        public void PressEscape()
        {
            _closedByThePlayer!();
            CloseTheWindow();
        }

        /// <summary>The player types: the field has the new text.</summary>
        public void Type(string text) => Window!.InputText = text;

        public string? Run(string command)
        {
            Ran.Add(command);
            return Answer(command);
        }

        public IReadOnlyList<string> WhatFits(string typed) => WhatFits(Commands, typed);

        /// <summary>
        /// What the engine hands out for a typed text (measured in the running game, v1.5.7): without a
        /// period the groups whose names hold it, each with its period at the end, and the commands that
        /// stand outside a group; with one that group's commands, where the rest may stand anywhere in
        /// the name. Capital letters count as small ones.
        /// </summary>
        public static IReadOnlyList<string> WhatFits(IEnumerable<string> commands, string typed)
        {
            string group = typed.Substring(0, typed.IndexOf('.') + 1);
            string part = typed.Substring(group.Length);
            return commands
                .Where(command => command.StartsWith(group, StringComparison.OrdinalIgnoreCase))
                .Select(command => group.Length > 0 ? command : command.Substring(0, command.IndexOf('.') + 1) is { Length: > 0 } ofIt ? ofIt : command)
                .Distinct()
                .Where(name => name.IndexOf(part, group.Length, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToArray();
        }
    }
}
