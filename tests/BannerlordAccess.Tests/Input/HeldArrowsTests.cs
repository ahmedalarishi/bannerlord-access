using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// An arrow that is held on a list goes on (round 149, the owner's wish): Up and Down
    /// through the rows, Left and Right along an amount or a slider. The first step is the
    /// press's. Half a second later comes the next, and then ten a second, up to the end.
    /// Windows repeats a held key to the screen reader as well, which cuts off what is being
    /// said at each repeat, so the row is read once more when the key is let go. Nothing that
    /// opens, closes, switches or turns a tab goes on.
    /// </summary>
    public class HeldArrowsTests
    {
        private const int FramesASecond = 100;

        private sealed class AScreen
        {
        }

        private sealed class AnotherScreen
        {
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly List<PanelRow> _rows = new List<PanelRow>();
        private readonly AScreen _screen = new AScreen();
        private readonly NarrationCoordinator _coordinator;
        private readonly NavigationHotkeys _keys;

        public HeldArrowsTests()
        {
            _coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
            _keys = KeyTables.Navigation(_coordinator, _input);
        }

        private void Open(Action<ScreenDescriptor>? configure = null)
        {
            var screen = new ScreenDescriptor("List") { CustomListSource = (vm, log) => PanelRow.ToSource(() => _rows) };
            configure?.Invoke(screen);
            _registry.Register(typeof(AScreen).FullName!, screen);
            _coordinator.OnMovieLoaded("List", _screen);
        }

        private void RowsNamed(int count) =>
            _rows.AddRange(Enumerable.Range(1, count).Select(number => new PanelRow(() => "Row " + number)));

        /// <summary>A row with an amount between nothing and so much, that says itself as a screen's row does.</summary>
        private PanelRow Amount(int[] value, int most, RowMarks marks = RowMarks.Scale) => new PanelRow(
            () => $"Amount: {value[0]} of {most}, the row",
            adjust: step =>
            {
                value[0] = Math.Max(0, Math.Min(most, value[0] + step));
                return $"{value[0]} of {most}";
            },
            marks: marks);

        /// <summary>Everything said during this.</summary>
        private string[] Said(Action action)
        {
            int before = _reader.Announced.Count;
            action();
            return _reader.Announced.Skip(before).Select(line => line.Text).ToArray();
        }

        private void Frame(params Key[] keys)
        {
            _input.Press(keys);
            _keys.Tick(1f / FramesASecond);
        }

        /// <summary>A key goes down and stays down for so long, the frame of its press counted.</summary>
        private string[] Hold(Key key, double seconds) => Said(() =>
        {
            Frame(key);
            _input.Hold(key);
            for (int frame = 1; frame < (int)Math.Round(seconds * FramesASecond); frame++)
            {
                Frame();
            }
        });

        private string[] LetGo() => Said(() =>
        {
            _input.ReleaseAll();
            Frame();
        });

        private static string[] Places(int from, int to, int of) =>
            Enumerable.Range(from, to - from + 1).Select(place => $"Row {place}, {place} of {of}").ToArray();

        [Fact]
        public void DownThatIsHeld_WaitsHalfASecond_ThenGoesOnTenRowsASecond()
        {
            RowsNamed(40);
            Open();

            Assert.Equal(Places(1, 1, 40), Hold(Key.Down, 0.45));
            LetGo();
            Assert.Equal(Places(2, 3, 40), Hold(Key.Down, 0.55)); // the press, and one more at half a second
            LetGo();
            Assert.Equal(Places(4, 14, 40), Hold(Key.Down, 1.45)); // the press, and ten more from half a second on
        }

        [Fact]
        public void AKeyThatIsLetGoAfterItWentOn_HasItsRowReadOnceMore()
        {
            RowsNamed(40);
            Open();

            string[] said = Hold(Key.Down, 1.05);

            Assert.Equal("Row 7, 7 of 40", said.Last());
            Assert.Equal(new[] { "Row 7, 7 of 40" }, LetGo());
            Assert.Empty(Said(() => Frame()));
        }

        [Fact]
        public void ATap_AndAKeyHeldForLessThanHalfASecond_SayTheirLineAndNoMore()
        {
            RowsNamed(5);
            Open();

            Hold(Key.Down, 0.01);
            Assert.Empty(LetGo());
            Assert.Equal(Places(2, 2, 5), Hold(Key.Down, 0.4));
            Assert.Empty(LetGo());
        }

        [Fact]
        public void AtTheLastRowItStops_AndSaysNothingMoreUntilItIsLetGo()
        {
            RowsNamed(4);
            Open();

            Assert.Equal(Places(1, 4, 4), Hold(Key.Down, 3));
            Assert.Equal(Places(4, 4, 4), LetGo());

            // From the last row there is nowhere to go on to: the press reads it, as it always did.
            Assert.Equal(Places(4, 4, 4), Hold(Key.Down, 3));
            Assert.Empty(LetGo());
        }

        /// <summary>The screen's own text stands above the first row. It is long as a rule, and a step of its own.</summary>
        [Fact]
        public void UpThatIsHeld_StopsAtTheFirstRow_AndAnotherPressReadsTheScreensText()
        {
            RowsNamed(4);
            Open();
            _coordinator.FocusLast();

            Assert.Equal(new[] { "Row 3, 3 of 4", "Row 2, 2 of 4", "Row 1, 1 of 4" }, Hold(Key.Up, 3));
            Assert.Equal(Places(1, 1, 4), LetGo());

            Assert.Equal(new[] { "List" }, Hold(Key.Up, 3));
            Assert.Empty(LetGo());
        }

        [Fact]
        public void RightThatIsHeldOnAnAmount_GoesOnToItsEnd_AndReadsTheRowWhenItIsLetGo()
        {
            var value = new[] { 2 };
            _rows.Add(Amount(value, 6));
            Open();
            _coordinator.MoveNext();

            Assert.Equal(new[] { "3 of 6", "4 of 6", "5 of 6", "6 of 6" }, Hold(Key.Right, 3));
            Assert.Equal(new[] { "Amount: 6 of 6, the row, 1 of 1" }, LetGo());

            Assert.Equal(new[] { "5 of 6", "4 of 6" }, Hold(Key.Left, 0.55));
            Assert.Equal(new[] { "Amount: 4 of 6, the row, 1 of 1" }, LetGo());
        }

        [Fact]
        public void TheBiggerStepsGoOnAsWell_AndEndWhenWhatIsHeldWithTheArrowIsLetGo()
        {
            var value = new[] { 0 };
            _rows.Add(Amount(value, 9000));
            Open(screen => screen.AdjustMagnitudes = true);
            _coordinator.MoveNext();

            _input.Hold(Key.LeftShift);
            Assert.Equal(new[] { "100 of 9000", "200 of 9000", "300 of 9000" }, Hold(Key.Right, 0.65));

            _input.ReleaseAll();
            _input.Hold(Key.Right);
            string[] afterShift = Said(() =>
            {
                for (int frame = 0; frame < 2 * FramesASecond; frame++)
                {
                    Frame();
                }
            });
            Assert.Equal(new[] { "Amount: 300 of 9000, the row, 1 of 1" }, afterShift);
        }

        /// <summary>A switch, a tab, a choice of three: a held key would flicker through them.</summary>
        [Fact]
        public void ARowWithoutTheMark_TakesOneStepAPress()
        {
            var value = new[] { 0 };
            _rows.Add(Amount(value, 6, RowMarks.None));
            Open();
            _coordinator.MoveNext();

            Assert.Equal(new[] { "1 of 6" }, Hold(Key.Right, 3));
            Assert.Empty(LetGo());
            Assert.Equal(1, value[0]);
        }

        [Fact]
        public void RightThatOpensARow_OpensItOnce()
        {
            int opened = 0;
            _rows.Add(new PanelRow(() => "An article", activate: () => opened++, marks: RowMarks.Scale));
            Open(screen => screen.RightActivatesItem = true);
            _coordinator.MoveNext();

            Hold(Key.Right, 3);
            LetGo();

            Assert.Equal(1, opened);
        }

        /// <summary>Right opens a group, and what it opens begins with an amount: the key went down on the group.</summary>
        [Fact]
        public void RightThatOpenedAList_ChangesNothingInIt()
        {
            var value = new[] { 2 };
            PanelRow amount = Amount(value, 6);
            _rows.Add(new PanelRow(
                () => "A group",
                adjust: _ =>
                {
                    _rows.Clear();
                    _rows.Add(amount);
                    return "The group is open.";
                }));
            Open(screen =>
            {
                screen.AdjustRebuildsList = true;
                screen.CustomListSource = (vm, log) => PanelRow.ToSource(() => _rows, focusIndexAfterRebuild: _ => 0);
            });
            _coordinator.MoveNext();

            Assert.Equal(new[] { "The group is open." }, Hold(Key.Right, 3));
            Assert.Empty(LetGo());
            Assert.Equal(2, value[0]);
        }

        /// <summary>The clan screen's wage limit: its list is one of those whose rows Right opens, and the limit itself is an amount.</summary>
        [Fact]
        public void AnAmountInAListWhoseRowsOpen_GoesOnToo()
        {
            _rows.Add(Amount(new[] { 2 }, 5));
            Open(screen =>
            {
                screen.AdjustRebuildsList = true;
                screen.CustomListSource = (vm, log) => PanelRow.ToSource(() => _rows, focusIndexAfterRebuild: previous => previous);
            });
            _coordinator.MoveNext();

            Assert.Equal(new[] { "3 of 5", "4 of 5", "5 of 5" }, Hold(Key.Right, 3));
        }

        [Fact]
        public void AScreenThatComesUpMeanwhile_IsNotWalkedThrough()
        {
            RowsNamed(40);
            Open();
            _registry.Register(typeof(AnotherScreen).FullName!, new ScreenDescriptor("Another")
            {
                CustomListSource = (vm, log) => PanelRow.ToSource(() => new List<PanelRow>
                {
                    new PanelRow(() => "One", marks: RowMarks.Scale), new PanelRow(() => "Two"),
                }),
            });
            Hold(Key.Down, 1);

            _coordinator.OnMovieLoaded("Another", new AnotherScreen());
            string[] said = Said(() =>
            {
                for (int frame = 0; frame < 2 * FramesASecond; frame++)
                {
                    Frame();
                }
            });

            Assert.Empty(said);
            Assert.Empty(LetGo());
        }

        /// <summary>The last of a stack has gone to the other side, and its row with it: what the last step said is said again.</summary>
        [Fact]
        public void WhereTheRowIsGone_TheLastWordsAreSaidAgain()
        {
            int left = 3;
            _rows.Add(new PanelRow(
                () => $"Grain, {left}",
                adjust: _ =>
                {
                    left--;
                    if (left == 0)
                    {
                        _rows.RemoveAt(0);
                    }

                    return $"Grain, {left}";
                },
                marks: RowMarks.Scale,
                identity: "grain"));
            _rows.Add(new PanelRow(() => "Clay", marks: RowMarks.Scale, identity: "clay"));
            Open();
            _coordinator.MoveNext();

            Assert.Equal(new[] { "Grain, 2", "Grain, 1", "Grain, 0" }, Hold(Key.Right, 3));
            Assert.Equal(new[] { "Grain, 0" }, LetGo());
        }

        /// <summary>
        /// Round 155, the owner's answer: the arrow that takes the last of a stack says all that
        /// went since it was pressed, and not only what its last step took. The steps before it
        /// read the row, as ever.
        /// </summary>
        [Fact]
        public void AHoldThatEmptiesARow_SaysAllThatWent()
        {
            _rows.Add(Stack("Grain", new[] { 4 }));
            _rows.Add(Stack("Clay", new[] { 9 }));
            Open();
            _coordinator.MoveNext();

            Assert.Equal(new[] { "Grain, 3", "Grain, 2", "Grain, 1", "4 Grain went." }, Hold(Key.Right, 3));
            Assert.Equal(new[] { "4 Grain went." }, LetGo());
        }

        [Fact]
        public void EachPressBeginsAtNothing()
        {
            _rows.Add(Stack("Grain", new[] { 6 }));
            Open();
            _coordinator.MoveNext();

            Assert.Equal(new[] { "Grain, 5", "Grain, 4" }, Hold(Key.Right, 0.55));
            LetGo();
            Assert.Equal(new[] { "Grain, 3" }, Hold(Key.Right, 0.1));
            LetGo();
            Assert.Equal(new[] { "Grain, 2", "Grain, 1", "3 Grain went." }, Hold(Key.Right, 3));
        }

        /// <summary>One arrow goes down while the other is still held: what that one did is not counted into this one.</summary>
        [Fact]
        public void TheOtherArrowBeginsAtNothingToo()
        {
            _rows.Add(Stack("Grain", new[] { 3 }));
            Open();
            _coordinator.MoveNext();

            Assert.Equal(new[] { "Grain, 2", "Grain, 1" }, Hold(Key.Right, 0.55));
            Assert.Equal(new[] { "Grain, 2", "Grain, 3" }, Hold(Key.Left, 0.55));
            Assert.Equal(new[] { "Grain, 2", "Grain, 1", "3 Grain went." }, Hold(Key.Right, 3));
        }

        /// <summary>With Shift more go at a step. What went is counted, and not the steps.</summary>
        [Fact]
        public void TheSumIsWhatWent_AndNotHowManyStepsItTook()
        {
            _rows.Add(Stack("Grain", new[] { 250 }));
            Open(screen => screen.AdjustMagnitudes = true);
            _coordinator.MoveNext();

            _input.Hold(Key.LeftShift);

            Assert.Equal(new[] { "Grain, 150", "Grain, 50", "250 Grain went." }, Hold(Key.Right, 3));
        }

        /// <summary>Nothing of the game is kept from one step to the next: what it adds to the row while the arrow is down goes with the rest, and is counted as it goes.</summary>
        [Fact]
        public void WhatTheGameAddsMeanwhile_IsCountedAsItGoes()
        {
            var left = new[] { 3 };
            _rows.Add(Stack("Grain", left));
            Open();
            _coordinator.MoveNext();
            Assert.Equal(new[] { "Grain, 2", "Grain, 1" }, Hold(Key.Right, 0.55));

            left[0] += 2;

            string[] said = Said(() =>
            {
                for (int frame = 0; frame < FramesASecond; frame++)
                {
                    Frame();
                }
            });
            Assert.Equal(new[] { "Grain, 2", "Grain, 1", "5 Grain went." }, said);
        }

        /// <summary>A number that could not be read comes back as none. Nothing went that is known of, so the step has its own words.</summary>
        [Fact]
        public void AStepThatIsNotSeenToTakeAnything_ReadsTheRow()
        {
            _rows.Add(new PanelRow(
                () => "Grain, 3",
                adjust: _ => "Grain, 2",
                marks: RowMarks.Scale,
                stock: new RowStock(() => 0, went => $"{went} Grain went.")));
            Open();
            _coordinator.MoveNext();

            Assert.Equal(new[] { "Grain, 2" }, Hold(Key.Right, 0.1));
        }

        /// <summary>A stack that Right empties, a few at a step, as the goods of a trade. Left puts as many back. With the last of them the row goes.</summary>
        private PanelRow Stack(string name, int[] left)
        {
            PanelRow? row = null;
            row = new PanelRow(
                () => $"{name}, {left[0]}",
                adjust: step =>
                {
                    left[0] = Math.Max(0, left[0] - step);
                    if (left[0] == 0)
                    {
                        _rows.Remove(row!);
                    }

                    return $"{name}, {left[0]}";
                },
                marks: RowMarks.Scale,
                identity: name,
                stock: new RowStock(() => left[0], went => $"{went} {name} went."));
            return row;
        }

        /// <summary>What is read when the key is let go is the game's state then, and not what the last step left.</summary>
        [Fact]
        public void TheRowIsReadAsItIsWhenTheKeyIsLetGo()
        {
            var value = new[] { 0 };
            _rows.Add(Amount(value, 3));
            Open();
            _coordinator.MoveNext();
            Hold(Key.Right, 3);

            value[0] = 1; // the game changed it meanwhile

            Assert.Equal(new[] { "Amount: 1 of 3, the row, 1 of 1" }, LetGo());
        }

        /// <summary>As Windows has it: the key that went down last is the one that repeats. Space and Enter act on the row it came to.</summary>
        [Theory]
        [InlineData(Key.Space, "Row 7")]
        [InlineData(Key.Enter, "Row 7")]
        [InlineData(Key.Slash, null)]
        public void AnotherKeyEndsIt(Key other, string? acts)
        {
            var pressed = new List<string>();
            _rows.AddRange(Enumerable.Range(1, 40).Select(number => new PanelRow(() => "Row " + number, activate: () => pressed.Add("Row " + number))));
            Open();
            Hold(Key.Down, 1.05);

            string[] said = Said(() =>
            {
                Frame(other);
                for (int frame = 0; frame < 2 * FramesASecond; frame++)
                {
                    Frame();
                }
            });

            Assert.Equal(acts == null ? new string[0] : new[] { acts }, pressed);
            Assert.DoesNotContain(said, line => line.StartsWith("Row 8", StringComparison.Ordinal));
            Assert.Empty(LetGo());
        }

        /// <summary>Enter acts as it comes up, on the row it went down on. However long it is down, the arrow beneath it goes nowhere.</summary>
        [Fact]
        public void EnterEndsItAsItGoesDown()
        {
            var pressed = new List<string>();
            _rows.AddRange(Enumerable.Range(1, 40).Select(number => new PanelRow(() => "Row " + number, activate: () => pressed.Add("Row " + number))));
            Open();
            Hold(Key.Down, 1.05);

            Assert.Empty(Hold(Key.Enter, 1));
            Assert.Empty(pressed);

            _input.LetGo(Key.Enter);
            Frame();
            Assert.Equal(new[] { "Row 7" }, pressed);
        }

        /// <summary>Ctrl plus O, the objectives, which the table answers before it looks at the screen's keys.</summary>
        [Fact]
        public void TheObjectivesKeyEndsIt()
        {
            RowsNamed(40);
            Open();
            Hold(Key.Down, 1.05);

            _input.Hold(Key.LeftControl);
            Frame(Key.O);

            Assert.DoesNotContain(
                Said(() =>
                {
                    for (int frame = 0; frame < 2 * FramesASecond; frame++)
                    {
                        Frame();
                    }
                }),
                line => line.StartsWith("Row ", StringComparison.Ordinal));
            Assert.Empty(LetGo());
        }

        /// <summary>The game brings another list while the arrow is down, as the next step of a story. That one begins with a press of its own, and nothing of it is read as the arrow's end.</summary>
        [Fact]
        public void AnotherListOfTheSameScreenEndsIt()
        {
            RowsNamed(40);
            Open(screen =>
            {
                screen.ReannounceOnPropertyChange = new[] { "Title" };
                screen.ReannounceRestartsList = true;
            });
            Hold(Key.Down, 1.05);

            _coordinator.OnViewModelPropertyChanged(_screen, "Title");

            Assert.Empty(Said(() =>
            {
                for (int frame = 0; frame < FramesASecond; frame++)
                {
                    Frame();
                }
            }));
            Assert.Empty(LetGo());
        }

        /// <summary>The screen was covered while the key was let go, and is back later: nothing is left over from the hold.</summary>
        [Fact]
        public void AScreenThatWasAwayMeanwhile_SaysNothingOfItWhenItIsBack()
        {
            bool isThere = true;
            _registry.Register(typeof(AScreen).FullName!, new ScreenDescriptor("List")
            {
                CustomListSource = (vm, log) => PanelRow.ToSource(() => _rows),
            });
            RowsNamed(40);
            _coordinator.OnMovieLoaded("List", new AScreen(), isNavigationAvailable: () => isThere);
            Hold(Key.Down, 1.05);

            isThere = false;
            Assert.Empty(LetGo());
            isThere = true;

            Assert.Equal(new[] { "List" }, Said(() => Frame())); // its name, as whenever it is back
            Assert.Empty(Said(() => Frame()));
        }
    }
}
