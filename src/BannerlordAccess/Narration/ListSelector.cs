using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// A list of the game's as one row (round 158, the owner's wish for the five lists of the
    /// kingdom screen): "Clans, selector, dey Meroc, influence 1650, 1 of 9". Left and Right
    /// choose the entry beside it in the game, as a click on it does, and stop at both ends; the
    /// rows below it belong to the entry chosen. A list the screen shows in parts, each under a
    /// heading, is one walk too: a part is named as the walk comes into it, and a part with
    /// nothing in it keeps its heading as a row of its own. A list with nothing in it at all has
    /// no selector.
    ///
    /// It is for lists whose entries the game marks as chosen and chooses at a click, as its
    /// KingdomItemVM does (read from the game's code, v1.5.7), or in the way their part names.
    /// Which one is chosen is the game's to say, and is read anew on every call: nothing is kept
    /// between two of them.
    /// </summary>
    internal sealed class ListSelector
    {
        private readonly Func<string> _name;

        private readonly Func<string> _nothingChosen;

        private readonly LogService _log;

        private readonly Part[] _parts;

        /// <param name="name">What the list is called.</param>
        /// <param name="nothingChosen">The screen's words while the game has chosen no entry.</param>
        /// <param name="log">Where a failed read or click is told.</param>
        /// <param name="parts">The parts the screen shows the list in, in the screen's order: one for a list without parts.</param>
        public ListSelector(Func<string> name, Func<string> nothingChosen, LogService log, params Part[] parts)
        {
            _name = name;
            _nothingChosen = nothingChosen;
            _log = log;
            _parts = parts;
        }

        /// <summary>One part of the list, as the screen shows it: a list of the game's, with or without a heading over it.</summary>
        internal sealed class Part
        {
            /// <param name="entries">The game's list, read anew on every call.</param>
            /// <param name="words">An entry as the screen's row shows it.</param>
            /// <param name="heading">The heading over the part, with its count where the screen has one.</param>
            /// <param name="description">What an entry is, a sentence after its place.</param>
            /// <param name="choose">How the game chooses an entry; left out, a click on it (OnSelect).</param>
            /// <param name="behind">
            /// What Period and Ctrl plus Period find behind an entry, such as the picture on its row
            /// (round 164); left out, the entry itself.
            /// </param>
            public Part(
                Func<List<object>> entries,
                Func<object, string> words,
                Func<string>? heading = null,
                Func<object, string>? description = null,
                Action<object>? choose = null,
                Func<object, object?>? behind = null)
            {
                Entries = entries;
                Words = words;
                Heading = heading;
                Description = description;
                Choose = choose;
                Behind = behind;
            }

            public Func<List<object>> Entries { get; }

            public Func<object, string> Words { get; }

            public Func<string>? Heading { get; }

            public Func<object, string>? Description { get; }

            public Action<object>? Choose { get; }

            public Func<object, object?>? Behind { get; }
        }

        /// <summary>The list's rows, for a source that builds its rows anew on every call: the selector, and the heading of each part that is empty.</summary>
        /// <param name="identity">Which row the selector is, in a list whose rows say so (PanelRow.Identity). Each heading then says it too.</param>
        public void AddTo(List<PanelRow> rows, object? identity = null)
        {
            bool hasTheSelector = false;
            for (int place = 0; place < _parts.Length; place++)
            {
                Part part = _parts[place];
                bool isEmpty = part.Entries().Count == 0;
                if (isEmpty && part.Heading != null)
                {
                    rows.Add(PanelRow.Heading(part.Heading, identity: identity == null ? null : (identity, place)));
                }
                else if (!isEmpty && !hasTheSelector)
                {
                    rows.Add(Row(identity));
                    hasTheSelector = true;
                }
            }
        }

        private PanelRow Row(object? identity) => new PanelRow(
            text: () => $"{_name()}, {OptionWords.Selector()}, {ChosenWords(step: 0)}",
            adjust: Step,
            item: BehindTheChosenOne,
            refusal: () => ListNavigator.ArrowsChangeIt,
            focus: ClickTheChosenOne,
            marks: RowMarks.SectionStart | RowMarks.Scale,
            identity: identity);

        /// <summary>
        /// One press of Left or Right: the entry beside the chosen one, or the first or the last
        /// while none is chosen. The answer is what the game has chosen then.
        /// </summary>
        private string Step(int direction)
        {
            int step = direction > 0 ? 1 : -1;
            List<(Part Part, object Entry)> walk = Walk();
            int chosen = PlaceOfTheChosenOne(walk);
            int target = chosen >= 0 ? chosen + step : (step > 0 ? 0 : walk.Count - 1);
            if (target >= 0 && target < walk.Count)
            {
                ClickOn(walk[target]);
            }

            return ChosenWords(step);
        }

        /// <summary>
        /// The entry the game has chosen: "dey Meroc, influence 1650, 1 of 9". The part it stands
        /// in leads, as "Active Policies (1): Serfdom", in the row itself and after a step that
        /// came into it. Where the step came from is told by its direction alone, so a press more
        /// at an end says the same words again, at which a held arrow ends.
        /// </summary>
        /// <param name="step">The step that led here, or nought for the row itself.</param>
        private string ChosenWords(int step)
        {
            List<(Part Part, object Entry)> walk = Walk();
            int chosen = PlaceOfTheChosenOne(walk);
            if (chosen < 0)
            {
                return _nothingChosen();
            }

            (Part part, object entry) = walk[chosen];
            string words = part.Words(entry);
            bool isInThePartAlready = step != 0 && ReferenceEquals(walk.ElementAtOrDefault(chosen - step).Part, part);
            if (part.Heading != null && !isInThePartAlready)
            {
                words = LabelValue.Join(part.Heading(), words);
            }

            return Sentences.Join(new[]
            {
                $"{words}, {RowWords.Position(chosen + 1, walk.Count)}",
                part.Description?.Invoke(entry) ?? string.Empty,
            });
        }

        /// <summary>
        /// Landing on the row clicks the chosen entry again. The game chooses nothing new by that,
        /// and takes the mark off an army that is new, as at any click on one
        /// (KingdomArmyItemVM.OnSelect, read from the game's code, v1.5.7).
        /// </summary>
        private void ClickTheChosenOne()
        {
            List<(Part Part, object Entry)> walk = Walk();
            int chosen = PlaceOfTheChosenOne(walk);
            if (chosen >= 0)
            {
                ClickOn(walk[chosen]);
            }
        }

        /// <summary>What a click on an entry does: as its part says, or its OnSelect (KingdomItemVM, read from the game's code, v1.5.7).</summary>
        private void ClickOn((Part Part, object Entry) stop)
        {
            if (stop.Part.Choose != null)
            {
                stop.Part.Choose(stop.Entry);
                return;
            }

            ReflectionAccess.InvokeParameterlessMethod(stop.Entry, "OnSelect", _log);
        }

        /// <summary>What the keys for a row's thing find: the entry chosen, or what its part says stands behind it.</summary>
        private object? BehindTheChosenOne()
        {
            List<(Part Part, object Entry)> walk = Walk();
            (Part? part, object? entry) = walk.ElementAtOrDefault(PlaceOfTheChosenOne(walk));
            return part?.Behind == null || entry == null ? entry : part.Behind(entry);
        }

        /// <summary>Every entry with its part, through all parts in the screen's order.</summary>
        private List<(Part Part, object Entry)> Walk() =>
            _parts.SelectMany(part => part.Entries().Select(entry => (part, entry))).ToList();

        /// <summary>Where the entry stands that the game marks as chosen (KingdomItemVM, read from the game's code, v1.5.7); -1 while there is none.</summary>
        private int PlaceOfTheChosenOne(List<(Part Part, object Entry)> walk) =>
            walk.FindIndex(stop => ReflectionAccess.ReadProperty<bool>(stop.Entry, "IsSelected", _log));
    }
}
