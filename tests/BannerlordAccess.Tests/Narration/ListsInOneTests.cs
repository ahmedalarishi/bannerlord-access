using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Two lists as one (round 163): a page's controls over its own list, and a row of the mod's own
    /// behind a menu's options. Whatever a list has for a row, the row keeps in the joined one.
    /// </summary>
    public class ListsInOneTests
    {
        /// <summary>What a joined list does not hand on, each with its reason.</summary>
        private static readonly Dictionary<string, string> LeftOut = new Dictionary<string, string>
        {
            [nameof(ListSource.FocusIndexAfterRebuild)] = "neither list turns into another at a key (ScreenDescriptor.Validate)",
        };

        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly List<string> _done = new List<string>();

        private ListSource Join(ListSource first, ListSource second) => ListsInOne.Join(first, second, new LogService(_sink));

        /// <summary>A list whose every answer names the list, the question and the row it was asked of.</summary>
        private ListSource Full(string name, int rows) => new ListSource(
            count: () => rows,
            textAt: row => $"{name} text {row}",
            isDisabledAt: row => row == 0,
            isHiddenAt: row => row == 1,
            activateAt: _ => { },
            itemAt: row => $"{name} item {row}",
            adjustAt: (row, step) => $"{name} adjust {row} by {step}",
            disabledReasonAt: row => $"{name} reason {row}",
            alternateAt: row => $"{name} alternate {row}",
            activateForResultAt: row => $"{name} result {row}",
            activationRefusalAt: row => $"{name} refusal {row}",
            focusAt: row => _done.Add($"{name} focus {row}"),
            focusIndexAfterRebuild: row => row,
            popupOutcomeAt: row => $"{name} outcome {row}",
            detailsAt: row => $"{name} details {row}",
            marksAt: row => row == 0 ? RowMarks.Heading : RowMarks.Submenu,
            leave: () => _done.Add($"{name} leave"),
            identities: () => Enumerable.Range(0, rows).Select(row => (object?)$"{name} {row}").ToList(),
            soundAt: row => $"{name} sound {row}",
            whatHappened: () => name == "second" ? "second happened" : null,
            allMarks: () => Enumerable.Range(0, rows).Select(row => row == 0 ? RowMarks.Heading : RowMarks.Submenu).ToList(),
            putBackAt: row => $"{name} back {row}",
            enterAt: row => () => $"{name} enter {row}",
            stockAt: row => new RowStock(() => row, gone => $"{name} {gone} gone"),
            whichList: () => $"{name} list");

        /// <summary>A list with nothing but what each has to have.</summary>
        private ListSource Bare(string name, int rows) => new ListSource(
            count: () => rows,
            textAt: row => $"{name} text {row}",
            isDisabledAt: _ => false,
            isHiddenAt: _ => false,
            activateAt: row => _done.Add($"{name} pressed {row}"));

        [Theory]
        [InlineData(1, "first", 1)]
        [InlineData(3, "second", 1)]
        public void ARow_KeepsAllThatItsListHasForIt(int row, string list, int inItsList)
        {
            ListSource joined = Join(Full("first", rows: 2), Full("second", rows: 3));

            Assert.Equal(5, joined.Count());
            Assert.Equal(
                new[]
                {
                    $"{list} text {inItsList}", $"{list} item {inItsList}", $"{list} adjust {inItsList} by -1", $"{list} reason {inItsList}",
                    $"{list} alternate {inItsList}", $"{list} result {inItsList}", $"{list} refusal {inItsList}", $"{list} outcome {inItsList}",
                    $"{list} details {inItsList}", $"{list} sound {inItsList}", $"{list} back {inItsList}", $"{list} enter {inItsList}",
                },
                new[]
                {
                    joined.TextAt(row), joined.ItemAt!(row), joined.AdjustAt!(row, -1), joined.DisabledReasonAt!(row),
                    joined.AlternateAt!(row), joined.ActivateForResultAt!(row), joined.ActivationRefusalAt!(row), joined.PopupOutcomeAt!(row),
                    joined.DetailsAt!(row), joined.SoundAt!(row), joined.PutBackAt!(row), joined.EnterAt!(row)!(),
                });
            Assert.Equal(inItsList, joined.StockAt!(row)!.Left());
            joined.FocusAt!(row);
            Assert.Equal(new[] { $"{list} focus {inItsList}" }, _done);
        }

        [Fact]
        public void APress_GoesToTheRowsOwnList()
        {
            var keys = new ListNavigator(Join(Bare("first", rows: 2), Bare("second", rows: 2)));
            keys.Activate(1);
            keys.Activate(3);

            Assert.Equal(new[] { "first pressed 1", "second pressed 1" }, _done);
        }

        [Fact]
        public void TheRowsStates_AreTheirOwnLists()
        {
            ListSource joined = Join(Full("first", rows: 2), Full("second", rows: 2));

            Assert.Equal(new[] { true, false, true, false }, Enumerable.Range(0, 4).Select(joined.IsDisabledAt));
            Assert.Equal(new[] { false, true, false, true }, Enumerable.Range(0, 4).Select(joined.IsHiddenAt));
            RowMarks[] marks = { RowMarks.Heading, RowMarks.Submenu, RowMarks.Heading, RowMarks.Submenu };
            Assert.Equal(marks, Enumerable.Range(0, 4).Select(joined.MarksAt!));
            Assert.Equal(marks, joined.AllMarks!());
            Assert.Equal(new object[] { "first 0", "first 1", "second 0", "second 1" }, joined.Identities!()!);
        }

        /// <summary>The way over the first row belongs to no row: the list that has something for it answers. Both let go, and either can tell what happened.</summary>
        [Fact]
        public void WhatBelongsToNoRow_IsAskedOfBoth()
        {
            ListSource joined = Join(Bare("first", rows: 1), Full("second", rows: 1));
            Assert.Equal("second adjust -1 by 1", joined.AdjustAt!(-1, +1));
            Assert.Equal("second happened", joined.WhatHappened!());

            Join(Full("first", rows: 1), Full("second", rows: 1)).Leave!();
            Assert.Equal(new[] { "first leave", "second leave" }, _done);
        }

        /// <summary>Where either of them turns into another list, the joined one is another: the options of a menu do, with the mod's own row behind them.</summary>
        [Fact]
        public void WhereEitherIsAnotherList_TheJoinedOneIsAnotherToo()
        {
            string? turned = "a menu";
            ListSource turns = new ListSource(() => 2, _ => "row", _ => false, _ => false, _ => { }, whichList: () => turned);
            foreach (ListSource joined in new[] { Join(turns, Bare("second", rows: 2)), Join(Bare("first", rows: 2), turns) })
            {
                turned = "a menu";
                object? before = joined.WhichList!();
                Assert.Equal(before, joined.WhichList!());

                turned = "the next";
                Assert.NotEqual(before, joined.WhichList!());
            }
        }

        /// <summary>Two plain lists make a plain list: what neither has is not there, for much is asked by its being there.</summary>
        [Fact]
        public void WhatNeitherListHas_TheJoinedOneHasNotEither()
        {
            ListSource joined = Join(Bare("first", rows: 1), Bare("second", rows: 1));

            string[] there = typeof(ListSource).GetProperties().Where(property => property.GetValue(joined) != null).Select(property => property.Name).ToArray();
            Assert.Equal(
                new[]
                {
                    nameof(ListSource.Count), nameof(ListSource.TextAt), nameof(ListSource.IsDisabledAt), nameof(ListSource.IsHiddenAt),
                    nameof(ListSource.ActivateAt),
                },
                there);
        }

        /// <summary>Whoever gives a list something new has to say here what becomes of it.</summary>
        [Fact]
        public void EverythingAListCanHave_IsHandedOn_OrLeftOutForAReason()
        {
            ListSource joined = Join(Full("first", rows: 1), Full("second", rows: 1));

            string[] missing = typeof(ListSource).GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(property => property.GetValue(joined) == null)
                .Select(property => property.Name)
                .ToArray();
            Assert.Equal(LeftOut.Keys, missing);
        }

        /// <summary>A row of a list that names nobody is told by its place, and never taken for one that has a name.</summary>
        [Fact]
        public void WhereOneListNamesNobody_ItsRowsHaveNoIdentity()
        {
            ListSource namesNobodyNow = new ListSource(
                () => 1, _ => "nobody", _ => false, _ => false, _ => { }, identities: () => null);

            Assert.Equal(new object?[] { null, null, "second 0" }, Join(Bare("first", rows: 2), Full("second", rows: 1)).Identities!()!);
            Assert.Equal(new object?[] { "first 0", null, null }, Join(Full("first", rows: 1), Bare("second", rows: 2)).Identities!()!);
            Assert.Equal(new object?[] { null, "second 0" }, Join(namesNobodyNow, Full("second", rows: 1)).Identities!()!);
            Assert.Null(Join(namesNobodyNow, namesNobodyNow).Identities!());
        }

        /// <summary>A list may mark its rows and have no quick way to all the marks: they are asked row by row then.</summary>
        [Fact]
        public void WhereAListHasNoQuickWayToItsMarks_TheyAreAskedRowByRow()
        {
            var marked = new ListSource(
                () => 2, _ => "marked", _ => false, _ => false, _ => { }, marksAt: row => row == 0 ? RowMarks.Heading : RowMarks.None);

            Assert.Equal(new[] { RowMarks.None, RowMarks.Heading, RowMarks.None }, Join(Bare("first", rows: 1), marked).AllMarks!());
        }

        /// <summary>A list that fails to be counted takes the other one with it no more than it has to, and the log names it.</summary>
        [Fact]
        public void AListThatCannotBeCounted_LeavesTheOtherInReach()
        {
            var broken = new ListSource(
                () => throw new InvalidOperationException("planted at the count"), _ => "broken", _ => false, _ => false, _ => { });

            Assert.Equal(1, Join(Bare("first", rows: 1), broken).Count());
            ListSource behind = Join(broken, Bare("second", rows: 1));
            Assert.Equal((1, "second text 0"), (behind.Count(), behind.TextAt(0)));
            Assert.Contains(_sink.Entries, entry => entry.Level == LogLevel.Error && entry.Message.Contains("planted at the count"));
        }
    }
}
