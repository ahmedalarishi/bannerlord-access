using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The base of a hand-built screen that is a class of its own (round 122): short names
    /// for reading the game's view models and for pressing their buttons, with the log
    /// handed along. Nothing read is kept.
    /// </summary>
    internal abstract class ScreenRows
    {
        protected const string NoActionHere = ListNavigator.NoActionHere;

        protected ScreenRows(LogService log)
        {
            Log = log;
        }

        protected LogService Log { get; }

        protected object? Read(object? target, string path) => ReflectionAccess.ReadProperty<object>(target, path, Log);

        /// <summary>Trimmed: some of the game's texts end in a space.</summary>
        protected string Text(object? target, string path) =>
            (ReflectionAccess.ReadPropertyAsText(target, path, Log) ?? string.Empty).Trim();

        protected bool Is(object? target, string path) => ReflectionAccess.ReadProperty<bool>(target, path, Log);

        protected int Number(object? target, string path) => ReflectionAccess.ReadProperty<int>(target, path, Log);

        protected float Decimal(object? target, string path) => ReflectionAccess.ReadProperty<float>(target, path, Log);

        protected List<object> List(object? target, string path) => ReflectionAccess.ReadList(target, path, Log);

        /// <summary>
        /// An item's name with its quality, "Rusty Falchion", which the smithy's list and the
        /// barter's table leave out; a weapon that the player forged goes by its name alone. Empty
        /// where there is no item (EquipmentElement.GetModifiedItemName, read from the game's code, v1.5.7).
        /// </summary>
        protected string NameWithQuality(object? equipmentElement) =>
            (ReflectionAccess.InvokeParameterlessFunction(equipmentElement, "GetModifiedItemName", Log)?.ToString() ?? string.Empty).Trim();

        /// <summary>What the mouse would show over this: the text of a tooltip; null when it has none.</summary>
        protected string? Tooltip(object? target, string path) => TooltipReader.ReadBasicTooltip(Read(target, path), Log);

        /// <summary>Runs a method of the game's. False where it could not or where it failed, which the log says.</summary>
        protected bool Run(object? target, string method) => ReflectionAccess.InvokeParameterlessMethod(target, method, Log);

        protected void Write(object? target, string property, object? value) =>
            ReflectionAccess.WriteProperty(target, property, value, Log);

        /// <summary>
        /// How many went away with a press, counted on the screen before it and after it. What
        /// the key asked for is not the answer: with Shift or Ctrl held the game moves more than
        /// one, never more than there are, and it may move none and say nothing.
        /// </summary>
        internal static int Gone(Func<int> count, Action press)
        {
            int before = count();
            press();
            return before - count();
        }

        /// <summary>The parts of a row behind one another, the empty ones left out.</summary>
        protected static string Listed(params string?[] parts) =>
            string.Join(", ", parts.Where(part => !string.IsNullOrEmpty(part)));

        /// <summary>The parts of an outcome, a sentence each, the empty ones left out.</summary>
        protected static string Said(params string?[] parts) =>
            Sentences.Join(parts.Where(part => !string.IsNullOrEmpty(part)).Select(part => part!).ToList());

        /// <summary>A word that a row says only while something is so.</summary>
        protected static string? When(bool condition, string words) => condition ? words : null;

        /// <summary>One of several to choose from: its name, and "selected" while it is the chosen one, without the period of its own then.</summary>
        protected string Choice(object? row, string namePath) => Is(row, "IsSelected")
            ? Listed(SentenceMarks.TrimFullStops(Text(row, namePath), ' '), RowWords.Selected())
            : Text(row, namePath);

        /// <summary>The words of a row of small pictures, which the mouse shows over each of them.</summary>
        protected string[] HintTexts(object? target, string listPath) =>
            List(target, listPath).ConvertAll(picture => Text(picture, "Hint.HintText")).ToArray();

        /// <summary>
        /// What Period reads on a row, and which page of the encyclopedia Ctrl plus Period opens
        /// (round 160): the functions that read them, as the row's item. The election popup's
        /// panel reads its numbers' tooltips so as well.
        /// </summary>
        /// <param name="page">The game's link to the page. Left out, the row has none.</param>
        internal static Func<object?> Details(Func<string?> read, Func<string?>? page = null) => () => new RowDetails(read, page);

        /// <summary>Whether a row's item is such a reader, on a screen where others are things of the game's.</summary>
        internal static bool IsDetails(object item) => item is RowDetails;

        /// <summary>The reader of a screen whose rows carry their Period as their item (Details); null where a row has nothing more.</summary>
        internal static string? ReadDetails(object details, LogService log) => (details as RowDetails)?.Read();

        /// <summary>The same for a screen where the items of other rows are things of the game's: those are read as the screen says.</summary>
        internal static Func<object, LogService, string?> ReadDetailsOr(Func<object, LogService, string?> ofAThing) =>
            (item, log) => IsDetails(item) ? ReadDetails(item, log) : ofAThing(item, log);

        /// <summary>The same for the page (ScreenDescriptor.ItemEncyclopediaLink); null where a row has none.</summary>
        internal static string? ReadPage(object details, LogService log) => (details as RowDetails)?.Page?.Invoke();

        private sealed class RowDetails
        {
            public RowDetails(Func<string?> read, Func<string?>? page)
            {
                Read = read;
                Page = page;
            }

            public Func<string?> Read { get; }

            public Func<string?>? Page { get; }
        }

        /// <summary>A line to hear, with nothing to press.</summary>
        protected static PanelRow Line(string identity, Func<string> text, Func<object?>? item = null) =>
            new PanelRow(text, refusal: () => NoActionHere, item: item, identity: identity);

        /// <summary>Makes a row a stop for the heading key.</summary>
        protected static void StartSection(List<PanelRow> rows, int index)
        {
            if (index < rows.Count)
            {
                rows[index] = rows[index].Marked(RowMarks.SectionStart);
            }
        }
    }
}
