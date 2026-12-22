using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// What the card of a hero on your side of the party screen offers (round 159, the owner's
    /// choice): "Talk", and on a captured lord "Execute Prisoner" as well. Left and Right go
    /// through the two as through a troop's upgrade paths, U does the one heard last, and one
    /// alone U does at once. The names, what shows, what is grey and why are the game's, read
    /// at every press (PartyCharacterVM and the PartyTroopTuple prefab, v1.5.7).
    ///
    /// The game's buttons do not act on their row. They act on the screen's CurrentCharacter,
    /// whose card was clicked last (PartyVM.ExecuteTalk and ExecuteExecution, v1.5.7): a mouse
    /// can only press them on that card. So U opens the card of its row first, as a click on the
    /// row does, and presses nothing where another one is the current one after it. Otherwise
    /// another lord would be talked to, or executed.
    /// </summary>
    internal sealed class PartyHeroCard : ScreenRows
    {
        /// <summary>
        /// The card's buttons, in its order. The one that recruits stands between the two on
        /// every prisoner of yours, and is grey on every hero
        /// (PartyScreenLogic.IsPrisonerRecruitable, v1.5.7): Period reads it with the others,
        /// and the arrows leave it out.
        /// </summary>
        private static readonly Button[] Buttons =
        {
            new Button(
                "IsTalkableCharacter",
                (hero, log) => ReflectionAccess.ReadPropertyAsText(hero, "TalkHint.HintText", log),
                "CanTalk",
                "ExecuteTalk",
                (card, hero) => card.Text(card._viewModel, "TalkLbl")),
            new Button("IsPrisonerOfPlayer", Tooltip("RecruitPrisonerHint")),
            new Button(
                "IsHeroPrisonerOfPlayer",
                Tooltip("ExecutePrisonerHint"),
                "IsExecutable",
                "ExecuteExecuteTroop",
                (card, hero) => card.WordsForAnExecution(hero)),
        };

        private readonly object _viewModel;

        // The button heard last, and on whose row: on another one's it is no choice.
        private object? _row;
        private Button? _heard;

        /// <param name="viewModel">The party screen's, which says whose card is the current one.</param>
        /// <param name="log">Where a failed read or press is told.</param>
        internal PartyHeroCard(object viewModel, LogService log)
            : base(log)
        {
            _viewModel = viewModel;
        }

        /// <summary>One button of the card, by the game's names.</summary>
        private sealed class Button
        {
            /// <param name="shown">The flag that the card has it.</param>
            /// <param name="hint">What the mouse shows over it: what it does, or why it cannot be pressed.</param>
            /// <param name="enabled">The flag that it can be pressed. Null, with the next two, where it never can on a hero.</param>
            /// <param name="method">What a press of it runs.</param>
            /// <param name="name">What it is called. The button itself is a picture.</param>
            public Button(
                string shown,
                Func<object, LogService, string?> hint,
                string? enabled = null,
                string? method = null,
                Func<PartyHeroCard, object, string>? name = null)
            {
                Shown = shown;
                Hint = hint;
                Enabled = enabled;
                Method = method;
                Name = name;
            }

            public string Shown { get; }

            public Func<object, LogService, string?> Hint { get; }

            public string? Enabled { get; }

            public string? Method { get; }

            public Func<PartyHeroCard, object, string>? Name { get; }
        }

        /// <summary>Whether this row's card has a button for Left, Right and U. Yours has none, and nor has a hero's on the other side.</summary>
        internal bool HasButtons(object row) => Offered(row).Count > 0;

        /// <summary>
        /// The cursor landed on a row: what was heard on it before counts no more. A player who
        /// comes back to a lord may not remember that it was the execution.
        /// </summary>
        internal void StartOver() => _heard = null;

        /// <summary>Left and Right: the button beside the one heard last, "Execute Prisoner, 2 of 2". Nothing is pressed.</summary>
        internal string Step(object hero, int direction)
        {
            List<Button> offered = Offered(hero);
            int place = PartyUpgrades.Beside(PlaceHeard(hero, offered), direction, offered.Count);
            _row = hero;
            _heard = offered[place];
            return $"{Words(_heard, hero)}, {RowWords.Position(place + 1, offered.Count)}";
        }

        /// <summary>
        /// U: presses the one button, or the one of two that was heard last on this row. Where
        /// that worked it says nothing, so that it does not talk over what comes up: the talk, a
        /// question of the game's before it, or the question before an execution.
        /// </summary>
        internal string Press(object hero)
        {
            List<Button> offered = Offered(hero);
            int place = offered.Count == 1 ? 0 : PlaceHeard(hero, offered);
            if (place < 0)
            {
                return HeroCardWords.ChooseFirst(offered.ConvertAll(button => NameOf(button, hero)));
            }

            Button chosen = offered[place];
            if (!OpenCardOf(hero))
            {
                string name = Text(hero, "Name");
                Log.Warn(
                    $"The party screen's button '{NameOf(chosen, hero)}' was not pressed for '{name}': the card of "
                    + $"'{Text(Read(_viewModel, "CurrentCharacter"), "Name")}' stayed the current one, and the button acts on that.");
                return HeroCardWords.NotOpened(name);
            }

            // Asked only now: the game looks anew whether it lets you talk to somebody as their
            // card opens, and a grey button pressed all the same would open the talk
            // (PartyVM.RefreshCurrentCharacterInformation and ExecuteTalk, v1.5.7).
            if (!Is(hero, chosen.Enabled!))
            {
                return Words(chosen, hero);
            }

            return ReflectionAccess.InvokeParameterlessMethod(hero, chosen.Method, Log)
                ? string.Empty
                : HeroCardWords.DidNotWork(NameOf(chosen, hero));
        }

        /// <summary>Period: what the mouse shows over each button of the card, a sentence each; null on a row without any.</summary>
        internal static string? Hints(object row, LogService log)
        {
            if (!ReflectionAccess.ReadProperty<bool>(row, "IsHero", log))
            {
                return null;
            }

            string hints = Sentences.Join(Buttons
                .Where(button => ReflectionAccess.ReadProperty<bool>(row, button.Shown, log))
                .Select(button => button.Hint(row, log) ?? string.Empty)
                .ToList());
            return hints.Length == 0 ? null : hints;
        }

        private static Func<object, LogService, string?> Tooltip(string property) =>
            (hero, log) => TooltipReader.ReadBasicTooltip(ReflectionAccess.ReadProperty<object>(hero, property, log), log);

        /// <summary>The buttons that show on this card and can be pressed on a hero's, grey now or not.</summary>
        private List<Button> Offered(object row) =>
            Buttons.Where(button => button.Method != null && Is(row, button.Shown)).ToList();

        /// <summary>The place of the button heard last on this row, among those offered; -1 where none was.</summary>
        private int PlaceHeard(object hero, List<Button> offered) =>
            ReferenceEquals(_row, hero) && _heard != null ? offered.IndexOf(_heard) : -1;

        /// <summary>A button as it reads: its name, and that it is grey with the game's reason, as any choice that cannot be made.</summary>
        private string Words(Button button, object hero)
        {
            string name = NameOf(button, hero);
            return Is(hero, button.Enabled!) ? name : ListNavigator.DisabledRow(name, button.Hint(hero, Log));
        }

        private string NameOf(Button button, object hero)
        {
            string name = button.Name!(this, hero);
            return name.Length > 0 ? name : RowWords.UnnamedChoice();
        }

        /// <summary>
        /// "Execute Prisoner", in the game's language. The tooltip has these words only while the
        /// button can be pressed; what the tooltip asks has them always.
        /// </summary>
        private string WordsForAnExecution(object hero)
        {
            ReflectionAccess.TryInvokeCompatibleMethod(
                Read(_viewModel, "PartyScreenLogic"),
                "GetExecutableReasonString",
                new[] { Read(hero, "Character"), true },
                Log,
                out object? words);
            return (words?.ToString() ?? string.Empty).Trim();
        }

        /// <summary>
        /// Makes this row's card the current one, as a click on the row does, and says whether it
        /// is. The current one is left alone: a click on an open card closes it
        /// (PartyVM.ExecuteSelectCharacterTuple, v1.5.7).
        /// </summary>
        private bool OpenCardOf(object hero)
        {
            if (!IsTheCurrentOne(hero))
            {
                Run(hero, "ExecuteSetSelected");
            }

            return IsTheCurrentOne(hero);
        }

        private bool IsTheCurrentOne(object hero) => ReferenceEquals(Read(_viewModel, "CurrentCharacter"), hero);
    }
}
