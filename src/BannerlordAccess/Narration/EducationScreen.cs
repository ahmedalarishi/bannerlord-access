using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// A page of a child's education (round 160). Read from the game's code and its prefab, v1.5.7
    /// (EducationVM and its parts, EducationScreen.xml): one view model shows every page, and the
    /// game changes it in place. What a page asks for stands on top of the screen until an option is
    /// chosen; the chosen option's text and what it gives stand at the bottom. Where a page has one
    /// option alone, the game has chosen it and hides the list. The summary behind the pages has
    /// no options: it shows what each page gave.
    /// </summary>
    internal sealed class EducationScreen : ScreenRows
    {
        private readonly object _education;

        internal EducationScreen(object education, LogService log)
            : base(log)
        {
            _education = education;
        }

        private bool IsTheSummary => Is(_education, "Review.IsEnabled");

        private bool HasOneOption => Is(_education, "OnlyHasOneOption");

        /// <summary>By the number that the game keeps of its page. The word of the button for the way back tells it too, but in the game's language.</summary>
        private bool IsTheFirst => Number(_education, "_currentPageIndex") == 0;

        /// <summary>
        /// What the page shows behind its title and its text: that the stage is complete, what the
        /// page asks for, or the answer it has. A lone option goes by its texts, for its name is on
        /// the hidden list.
        /// </summary>
        internal string? WhereItStands()
        {
            if (IsTheSummary)
            {
                return Text(_education, "Review.StageCompleteText");
            }

            if (!Is(_education, "CanAdvance"))
            {
                return Text(_education, "ChooseText");
            }

            if (HasOneOption)
            {
                return Said(Text(_education, "OptionDescriptionText"), Text(_education, "OptionEffectText"));
            }

            object? chosen = List(_education, "Options").Find(option => Is(option, "IsSelected"));
            return chosen == null ? null : Option(chosen);
        }

        /// <summary>The page's keys in parts, so that the next page says no more than what is new on it.</summary>
        internal IReadOnlyList<string> Keys() => new[]
        {
            WayOn(),
            IsTheFirst ? "Escape leaves it for later." : "Escape goes back a page.",
            "F1 reads what the child has.",
        };

        private string WayOn()
        {
            if (IsTheSummary)
            {
                return $"Up and down browse, Enter presses {Text(_education, "NextText")}.";
            }

            return HasOneOption ? "Enter continues." : "Up and down browse, Space selects, Enter continues.";
        }

        /// <summary>The options of a page, and on the summary what each page gave.</summary>
        internal ListSource Rows() => PanelRow.ToSource(() =>
        {
            if (IsTheSummary)
            {
                return List(_education, "Review.ReviewList").ConvertAll(WhatAPageGave);
            }

            return HasOneOption ? new List<PanelRow>() : List(_education, "Options").ConvertAll(ToChoose);
        });

        private PanelRow ToChoose(object option) => new PanelRow(
            () => Option(option), activate: () => Run(option, "ExecuteAction"), item: () => option, identity: option);

        private string Option(object option) => Choice(option, "ActionText");

        private PanelRow WhatAPageGave(object page)
        {
            string title = Text(page, "Title");
            return Line(title, () => LabelValue.Join(title, Text(page, "GainText")));
        }
    }
}
