using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The names in character creation (round 150, the owner's choice): the hero's on the
    /// review, and the clan's on its own stage. The game shows a text box there, and only a
    /// click reaches it. Space on the name's row opens the game's own dialog for a name, with the
    /// name in it: Enter keeps the new one, Escape the old. The dice beside the hero's box is the
    /// row "Randomize". Read from the game's code, v1.5.7 (CharacterCreationReviewStageVM,
    /// CharacterCreationClanNamingStageVM, and their prefabs): the box writes the stage's name,
    /// and the stage hands it on to the hero or the clan; the dice draws a first name of the
    /// hero's culture.
    /// </summary>
    internal sealed class CreationNames
    {
        /// <summary>The dice beside the hero's name, which has no word on the screen.</summary>
        internal const string Randomize = "Randomize";

        /// <summary>Who the name's row is, whatever place it stands at.</summary>
        private const string NameRow = "name";

        private readonly object _stage;
        private readonly INameDialog _dialog;
        private readonly NameKind _kind;

        /// <summary>The words the screen shows with the box: the review's question, the clan stage's title.</summary>
        private readonly string _labelProperty;

        private readonly string _nameProperty;
        private readonly LogService _log;

        /// <summary>The name was changed in the dialog, and that was not said yet.</summary>
        private bool _isRenamed;

        private CreationNames(object stage, INameDialog dialog, NameKind kind, string labelProperty, string nameProperty, LogService log)
        {
            _stage = stage;
            _dialog = dialog;
            _kind = kind;
            _labelProperty = labelProperty;
            _nameProperty = nameProperty;
            _log = log;
        }

        /// <summary>The review: the hero's name, Randomize, then each choice, which Space reads with its details.</summary>
        internal static ListSource Review(object stage, INameDialog dialog, LogService log)
        {
            var names = new CreationNames(stage, dialog, NameKind.Hero, "NameTextQuestion", "Name", log);
            return PanelRow.ToSource(
                () =>
                {
                    var rows = new List<PanelRow>
                    {
                        names.Row(),
                        new PanelRow(() => Randomize, activateForResult: names.Randomized, identity: Randomize),
                    };
                    foreach (object choice in ReflectionAccess.ReadList(stage, "ReviewList", log))
                    {
                        object item = choice;
                        // A press does nothing in the game. The screen reads the choice again after
                        // it, with its details (ItemActivateAnnounceProperties).
                        rows.Add(new PanelRow(() => Choice(item, log), activate: () => { }, item: () => item, identity: item));
                    }

                    return rows;
                },
                whatHappened: names.WhatHappened);
        }

        /// <summary>The clan's stage: the clan's name alone.</summary>
        internal static ListSource Clan(object stage, INameDialog dialog, LogService log)
        {
            var names = new CreationNames(stage, dialog, NameKind.Clan, "Title", "ClanName", log);
            return PanelRow.ToSource(() => new List<PanelRow> { names.Row() }, whatHappened: names.WhatHappened);
        }

        /// <summary>A choice as the review shows it: what was chosen, and the choice.</summary>
        private static string Choice(object item, LogService log) => LabelValue.Join(
            ReflectionAccess.ReadProperty<string>(item, "Title", log),
            ReflectionAccess.ReadProperty<string>(item, "Text", log));

        private PanelRow Row() => new PanelRow(Text, activate: Ask, identity: NameRow);

        private string Label() => ReflectionAccess.ReadProperty<string>(_stage, _labelProperty, _log) ?? string.Empty;

        private string Name() => ReflectionAccess.ReadProperty<string>(_stage, _nameProperty, _log) ?? string.Empty;

        private string Text() => LabelValue.Join(Label(), Name());

        private void Ask() => _dialog.Ask(_kind, Label(), Name(), named =>
        {
            ReflectionAccess.WriteProperty(_stage, _nameProperty, named, _log);
            _isRenamed = true;
        });

        /// <summary>The dice, as its button does: the game draws a name, and the new name is said.</summary>
        private string? Randomized() =>
            ReflectionAccess.InvokeParameterlessMethod(_stage, "ExecuteRandomizeName", _log) ? Name() : null;

        private string? WhatHappened()
        {
            bool isRenamed = _isRenamed;
            _isRenamed = false;
            return isRenamed ? Text() : null;
        }
    }
}
