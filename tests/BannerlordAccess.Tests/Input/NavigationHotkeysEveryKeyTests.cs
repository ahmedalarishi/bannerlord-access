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
    /// Every key the mod can read, at the list keys' table, on each kind of screen that
    /// changes what a key means (round 146): a list that has everything a list can have, a
    /// conversation, a popup that the game closes, the encyclopedia's search typed by the mod
    /// and typed by the game, a text field of the game's, a story notice over any of them, and
    /// no screen at all. KeySweep says how a line is read. Why each rule is there stands in
    /// NavigationHotkeysTests.
    /// </summary>
    public class NavigationHotkeysEveryKeyTests
    {
        private static readonly string[] Rows = { "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine" };

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeLogSink _log = new FakeLogSink();
        private readonly List<string> _done = new List<string>();
        private readonly NarrationCoordinator _coordinator;
        private readonly NavigationHotkeys _keys;
        private bool _gameGivesTheSearchBoxFocus;
        private int _timesFocusWasAsked;

        /// <summary>The game's text field that has the keyboard, as the game leaves it; null while none has.</summary>
        private CaretState? _field;

        public NavigationHotkeysEveryKeyTests()
        {
            _coordinator = new NarrationCoordinator(
                _reader,
                _registry,
                new LogService(new FakeLogSink()),
                tryFocusSearchField: () =>
                {
                    _timesFocusWasAsked++;
                    return _gameGivesTheSearchBoxFocus;
                });
            _keys = KeyTables.Navigation(
                _coordinator, _input, new LogService(_log), new CaretWatch(new FakeTextCaret(TheFieldWithTheKeyboard, TheJumpLeaves), _reader));
        }

        /// <summary>The game's own search box as the mod's jump left it; null while its cursor stands after what it holds.</summary>
        private CaretState? _boxAfterAJump;

        /// <summary>While the game types the search, its own box has the keyboard, with the cursor after what it holds unless a jump moved it.</summary>
        private CaretState? TheFieldWithTheKeyboard() =>
            _bar != null && _coordinator.IsSearchNativeTyping
                ? (_boxAfterAJump?.Text == _bar.SearchText ? _boxAfterAJump : new CaretState(_bar.SearchText, _bar.SearchText.Length))
                : _field;

        /// <summary>Where the mod's jump to an end leaves the field that has the keyboard.</summary>
        private void TheJumpLeaves(CaretState moved)
        {
            if (_bar != null && _coordinator.IsSearchNativeTyping)
            {
                _boxAfterAJump = moved;
            }
            else
            {
                _field = moved;
            }
        }

        /// <summary>One frame: these keys go down, and those of the frame before come up.</summary>
        private void Tick(params Key[] keys)
        {
            _input.Press(keys);
            _keys.Tick(1f / 60f);
        }

        /// <summary>The keys are tapped with the given ones held. What was done, then what was said.</summary>
        private string Tapped(Key[] held, params Key[] keys)
        {
            _done.Clear();
            int spoken = _reader.Announced.Count;
            _input.Hold(held);
            Tick(keys);
            Tick();
            return string.Join(" | ", _done.Concat(_reader.Announced.Skip(spoken).Select(line => line.Text)));
        }

        // ---- a list ----

        private sealed class AScreen
        {
        }

        private sealed class APanel
        {
        }

        /// <summary>Nine rows, and the rows' own answers to every key. Five is under the cursor.</summary>
        private static NavigationHotkeysEveryKeyTests AList(Action<ScreenDescriptor>? configure = null, AScreen? host = null)
        {
            var test = new NavigationHotkeysEveryKeyTests();
            var screen = new ScreenDescriptor("List")
            {
                CustomListSource = (vm, log) => new ListSource(
                    count: () => Rows.Length,
                    textAt: index => Rows[index],
                    isDisabledAt: _ => false,
                    isHiddenAt: _ => false,
                    activateAt: index => test._done.Add("presses " + Rows[index]),
                    itemAt: index => Rows[index],
                    adjustAt: (index, step) =>
                    {
                        test._done.Add($"changes {Rows[index]} by {step}");
                        return null;
                    },
                    alternateAt: index => Rows[index] + "'s second action",
                    putBackAt: index => Rows[index] + " is put back",
                    marksAt: index => index == 1 || index == 7 ? RowMarks.Heading : index == 8 ? RowMarks.MainAction : RowMarks.None),
                AdjustMagnitudes = true,
                ItemInspect = (item, log) => $"Details of {item}",
                ScreenSummary = (vm, log) => "The numbers",
                TabSwitch = (vm, log, direction) =>
                {
                    test._done.Add("turns the tab by " + direction);
                    return true;
                },
                TabAnnounce = (vm, log) => "The new tab",
            };
            configure?.Invoke(screen);
            test._registry.Register(typeof(AScreen).FullName!, screen);
            test._registry.Register(typeof(APanel).FullName!, new ScreenDescriptor("Panel")
            {
                SidePanelOf = "List",
                CustomListSource = (vm, log) => new ListSource(() => 1, _ => "A row of the panel", _ => false, _ => false, _ => { }),
            });
            test._coordinator.OnMovieLoaded("List", host ?? new AScreen());
            test._coordinator.OnMovieLoaded("Panel", new APanel());
            for (int row = 0; row < 5; row++)
            {
                test._coordinator.MoveNext();
            }

            return test;
        }

        /// <summary>What every key does on the list.</summary>
        private static readonly string[] OnAListLines =
        {
            "BackSpace: Five is put back",
            "Tab: turns the tab by 1 | The new tab; Shift: turns the tab by -1 | The new tab; Ctrl+Shift: turns the tab by -1 | The new tab",
            "U: Five's second action",
            "O: nothing; Ctrl: No objectives.; Ctrl+Shift: No objectives.",
            "Enter: presses Five; Shift: presses Nine; Ctrl+Shift: presses Nine",
            "H: Eight, heading, 8 of 9; Shift: Two, heading, 2 of 9; Ctrl+Shift: Two, heading, 2 of 9",
            "Period: Details of Five; Ctrl: No encyclopedia entry here.; Ctrl+Shift: No encyclopedia entry here.",
            "Slash: Panel.",
            "Space: presses Five; Ctrl: Five's second action; Ctrl+Shift: Five's second action",
            "F1: The numbers",
            "NumpadEnter: presses Five; Shift: presses Nine; Ctrl+Shift: presses Nine",
            "Home: List",
            "Up: Four, 4 of 9",
            "Left: changes Five by -1; Shift: changes Five by -100; Ctrl: changes Five by -1000; Ctrl+Shift: changes Five by -1000",
            "Right: changes Five by 1; Shift: changes Five by 100; Ctrl: changes Five by 1000; Ctrl+Shift: changes Five by 1000",
            "End: Nine, 9 of 9",
            "Down: Six, 6 of 9",
        };

        [Fact]
        public void OnAList_AloneWithShiftWithCtrlAndWithBoth()
        {
            KeySweep.AssertEveryKey(OnAListLines, (key, held) => AList().Tapped(held, key));
        }

        [Fact]
        public void OfTwoKeysInOneFrame_TheFirstActs()
        {
            KeySweep.AssertTheFirstOfTwoActs(
                new[]
                {
                    Key.O, Key.Slash, Key.Period, Key.U, Key.Down, Key.Up, Key.Left, Key.Right, Key.Home, Key.End,
                    Key.H, Key.F1, Key.Tab, Key.Space, Key.BackSpace,
                },
                (keys, held) => AList().Tapped(held, keys));
        }

        /// <summary>A key of the frame in which Enter comes up and acts is left alone: one press, one answer.</summary>
        [Fact]
        public void InTheFrameEnterComesUp_NoOtherKeyActs()
        {
            NavigationHotkeysEveryKeyTests list = AList();
            list.Tick(Key.Enter);
            int spoken = list._reader.Announced.Count;

            list.Tick(Key.Down);

            Assert.Equal(new[] { "presses Five" }, list._done);
            Assert.Equal(spoken, list._reader.Announced.Count);
        }

        // ---- a text field of the game's ----

        /// <summary>The list, with a text field of the game's in front that has the keyboard: "ab cd", the cursor at the start. The field stands still, as the game's does at the start.</summary>
        private static NavigationHotkeysEveryKeyTests AListUnderAField()
        {
            NavigationHotkeysEveryKeyTests test = AList();
            test._field = new CaretState("ab cd", 0);
            test.Tick();
            return test;
        }

        /// <summary>
        /// Round 150, by the owner's word: in a text field the arrows, Home and End move its
        /// cursor, and Ctrl plus A selects its text, as in every text field. The list gives way
        /// to them. Each says where the cursor stands, here the first letter, or with Ctrl the
        /// first word. Home and End are the mod's (round 151, the owner's answer to Q79): End
        /// puts the cursor past the last letter, and with Shift selects up to there. Backspace is
        /// the field's too, which deletes a letter with it: the row's default stays as it is
        /// (round 153). Every other key does what it does on the list.
        /// </summary>
        [Fact]
        public void UnderAField_TheArrowsHomeAndEndAreTheFields_AndEveryOtherKeyIsTheLists()
        {
            var fields = new Dictionary<string, string>
            {
                ["Home"] = "Home: a",
                ["Left"] = "Left: a; Ctrl: ab",
                ["Right"] = "Right: a; Ctrl: ab",
                ["End"] = "End: blank; Shift: ab cd selected; Ctrl+Shift: ab cd selected",
            };
            List<string> expected = OnAListLines.Select(line => fields.TryGetValue(line.Substring(0, line.IndexOf(':')), out string? field) ? field : line).ToList();
            expected.Insert(expected.FindIndex(line => line.StartsWith("H:", StringComparison.Ordinal)), "A: nothing; Ctrl: a; Ctrl+Shift: a");
            expected.Remove("BackSpace: Five is put back");

            KeySweep.AssertEveryKey(expected, (key, held) => AListUnderAField().Tapped(held, key));
        }

        /// <summary>
        /// A key of the field that changes nothing says where the field stands. A key that selects
        /// says the selection then, as at the end of the text: Ctrl plus A with all of it selected
        /// already, and Shift plus End at the end.
        /// </summary>
        [Fact]
        public void UnderAFieldWithAllOfItSelected_TheKeysThatSelectSayTheSelection()
        {
            NavigationHotkeysEveryKeyTests AllSelected()
            {
                NavigationHotkeysEveryKeyTests test = AList();
                test._field = new CaretState("ab cd", 5, 0, 5);
                test.Tick();
                return test;
            }

            Assert.Equal("ab cd selected", AllSelected().Tapped(new[] { Key.LeftControl }, Key.A));
            Assert.Equal("ab cd selected", AllSelected().Tapped(new[] { Key.LeftShift }, Key.End));
            Assert.Equal("blank", AllSelected().Tapped(Array.Empty<Key>(), Key.End));
        }

        /// <summary>
        /// Round 151, the owner's answer to Q79: Home and End put the cursor at the start and past
        /// the last letter at once, whatever the frame rate, and Shift with them, the left or the
        /// right one, selects from the cursor to there. The game's own move one letter first
        /// does not come into it: the mod has these keys for itself.
        /// </summary>
        [Fact]
        public void UnderAField_HomeAndEndJumpToAnEnd_AndShiftWithThemSelectsUpToThere()
        {
            NavigationHotkeysEveryKeyTests InTheMiddle()
            {
                NavigationHotkeysEveryKeyTests test = AList();
                test._field = new CaretState("ab cd", 3);
                test.Tick();
                return test;
            }

            NavigationHotkeysEveryKeyTests home = InTheMiddle();
            Assert.Equal("a", home.Tapped(Array.Empty<Key>(), Key.Home));
            Assert.Equal(0, home._field!.Cursor);
            Assert.Equal("blank", InTheMiddle().Tapped(Array.Empty<Key>(), Key.End));
            Assert.Equal("ab selected", InTheMiddle().Tapped(new[] { Key.LeftShift }, Key.Home));
            Assert.Equal("cd selected", InTheMiddle().Tapped(new[] { Key.RightShift }, Key.End));
            Assert.Equal("a", InTheMiddle().Tapped(new[] { Key.LeftControl }, Key.Home));
        }

        [Fact]
        public void UnderAField_AKeyOfTheFieldAndOneOfTheListInOneFrame_OnlyTheFieldsActs()
        {
            Assert.Equal("a", AListUnderAField().Tapped(Array.Empty<Key>(), Key.Down, Key.Left));
            Assert.Equal("a", AListUnderAField().Tapped(Array.Empty<Key>(), Key.Home, Key.Up));
        }

        // ---- a conversation ----

        private static NavigationHotkeysEveryKeyTests AConversation() => AList(screen =>
        {
            screen.DigitItemActivation = true;
            screen.SuppressBareSpaceActivation = true;
            screen.SuppressBareAlternateAction = true;
            screen.SuppressEnterActivation = true;
            screen.CustomListSource = WithoutMarks(screen.CustomListSource!);
            screen.AdjustMagnitudes = false;
            screen.ItemInspect = null;
            screen.ScreenSummary = null;
            screen.TabSwitch = null;
            screen.TabAnnounce = null;
        });

        private static Func<object, LogService, ListSource?> WithoutMarks(Func<object, LogService, ListSource?> rows) => (vm, log) =>
        {
            ListSource source = rows(vm, log)!;
            return new ListSource(
                source.Count, source.TextAt, source.IsDisabledAt, source.IsHiddenAt, source.ActivateAt, source.ItemAt, alternateAt: source.AlternateAt);
        };

        /// <summary>Where the digits choose, and bare Space, U and Enter are left to the game.</summary>
        [Fact]
        public void InAConversation_TheDigitsChoose_AndSpaceUAndEnterAreTheGames()
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    "D1: presses One",
                    "D2: presses Two",
                    "D3: presses Three",
                    "D4: presses Four",
                    "D5: presses Five",
                    "D6: presses Six",
                    "D7: presses Seven",
                    "D8: presses Eight",
                    "D9: presses Nine",
                    "Tab: Panel.",
                    "O: nothing; Ctrl: No objectives.; Ctrl+Shift: No objectives.",
                    "Period: nothing; Ctrl: No encyclopedia entry here.; Ctrl+Shift: No encyclopedia entry here.",
                    "Slash: Panel.",
                    "Space: nothing; Ctrl: Five's second action; Ctrl+Shift: Five's second action",
                    "Home: List",
                    "Up: Four, 4 of 9",
                    "End: Nine, 9 of 9",
                    "Down: Six, 6 of 9",
                },
                (key, held) => AConversation().Tapped(held, key));
            KeySweep.AssertTheFirstOfTwoActs(
                new[] { Key.Down, Key.Tab, Key.D1, Key.D2, Key.D3, Key.D4, Key.D5, Key.D6, Key.D7, Key.D8, Key.D9 },
                (keys, held) => AConversation().Tapped(held, keys));
        }

        // ---- a screen with a key table of its own ----

        private NavigationHotkeysEveryKeyTests WithAConsole(AHost console)
        {
            _registry.Register(typeof(AHost).FullName!, new ScreenDescriptor("Console") { HasItsOwnKeys = true });
            _coordinator.OnMovieLoaded("Console", console);
            return this;
        }

        /// <summary>The mod's console (round 149): its own table answers there, and every letter is one that is typed.</summary>
        [Fact]
        public void OnAScreenWithItsOwnKeys_OnlyWhatWorksAnywhereDoes()
        {
            KeySweep.AssertEveryKey(
                new[] { "O: nothing; Ctrl: No objectives.; Ctrl+Shift: No objectives." },
                (key, held) => AList().WithAConsole(new AHost()).Tapped(held, key));
        }

        /// <summary>A question of the game's can come up over the console. The keys are then that one's, as on any other screen.</summary>
        [Fact]
        public void AListOverAScreenWithItsOwnKeys_HasItsKeys()
        {
            WithAConsole(new AHost());
            _registry.Register(typeof(AScreen).FullName!, new ScreenDescriptor("Question")
            {
                CustomListSource = (vm, log) => new ListSource(() => 2, index => Rows[index], _ => false, _ => false, _ => { }),
            });
            _coordinator.OnMovieLoaded("Question", new AScreen());

            Assert.Equal("One, 1 of 2", Tapped(Array.Empty<Key>(), Key.Down));
        }

        private sealed class AField
        {
            public string Text { get; set; } = string.Empty;
        }

        /// <summary>It has its upkeep like any other: the letters in its field are the player's only from the first one on.</summary>
        [Fact]
        public void OnAScreenWithItsOwnKeys_WhatIsTypedIsSpoken()
        {
            var field = new AField();
            _registry.Register(typeof(AField).FullName!, new ScreenDescriptor("Console") { HasItsOwnKeys = true, TextEchoProperty = "Text" });
            _coordinator.OnMovieLoaded("Console", field);
            Tick();

            field.Text = "c";
            _coordinator.OnViewModelPropertyChanged(field, "Text");

            Assert.Equal("c", _reader.Announced.Last().Text);
        }

        /// <summary>
        /// Enter went down on the list as the console came up over it, and came up in the
        /// console. The next Enter goes down in the console and comes up on the list, once
        /// Escape has closed the console in between: it was never pressed on a row.
        /// </summary>
        [Fact]
        public void AnEnterThatWentDownBeforeSuchAScreenCameUp_IsNobodysAnyMore()
        {
            NavigationHotkeysEveryKeyTests list = AList();
            var console = new AHost();
            list.Tick(Key.Enter);
            list.WithAConsole(console);
            list.Tick();

            list.Tick(Key.Enter);
            list._coordinator.OnMovieReleased(console);
            list.Tick();

            Assert.Empty(list._done);
        }

        // ---- a popup that the game closes ----

        private sealed class APopup
        {
            public bool IsVisible { get; set; }
        }

        private sealed class AHost
        {
            public APopup Popup { get; } = new APopup();
        }

        /// <summary>The game closes the popup between a key's going down and its coming up. What the close is said to have meant.</summary>
        private static string ClosedByTheGameAfter(Key[] held, Key key)
        {
            var host = new AHost();
            var test = new NavigationHotkeysEveryKeyTests();
            test._registry.Register(typeof(AHost).FullName!, new ScreenDescriptor("Clan")
            {
                CustomListSource = (vm, log) => new ListSource(() => 1, _ => "Scout", _ => false, _ => false, _ => host.Popup.IsVisible = true),
                ActivationPopupProperty = "Popup",
                ActivationPopupDescriptor = new ScreenDescriptor("Selection")
                {
                    CustomListSource = (vm, log) => new ListSource(() => 2, index => Rows[index], _ => false, _ => false, _ => { }),
                    SuppressEnterActivation = true,
                    PopupConfirmedAnnouncement = "Done.",
                    PopupCanceledAnnouncement = "Canceled.",
                },
            });
            test._coordinator.OnMovieLoaded("Clan", host);
            test._coordinator.MoveNext();
            test._coordinator.ActivateCurrentItem();
            Assert.True(host.Popup.IsVisible);

            test._input.Hold(held);
            test.Tick(key);
            host.Popup.IsVisible = false;
            test.Tick();
            return string.Join(" | ", test._reader.Announced.Select(line => line.Text).Where(text => text == "Done." || text == "Canceled."));
        }

        [Fact]
        public void OnAPopup_EscapeMeansCanceled_AndEnterDone()
        {
            KeySweep.AssertEveryKey(
                new[] { "Escape: Canceled.", "Enter: Done.", "NumpadEnter: Done." },
                (key, held) => ClosedByTheGameAfter(held, key));
        }

        // ---- the encyclopedia's search ----

        private sealed class AResult
        {
            public AResult(string name, Action opened)
            {
                OrgNameText = name;
                Opened = opened;
            }

            public string OrgNameText { get; }

            public string PageType = "Hero";

            private Action Opened { get; }

            public void Execute() => Opened();
        }

        private sealed class ASearchBar
        {
            public string SearchText { get; set; } = string.Empty;

            public List<AResult> SearchResults { get; } = new List<AResult>();

            public bool IsSearchResultsShown { get; set; }

            /// <summary>How often the game was told that its search was used, as its own click on the box tells it.</summary>
            public int SearchActivations { get; private set; }

            public void ExecuteOnSearchActivated() => SearchActivations++;
        }

        private sealed class APage
        {
        }

        private ASearchBar? _bar;

        /// <summary>What the keys of the results do where the mod takes the typing. Right opens no result, by the owner's word (round 150).</summary>
        private static readonly string[] KeysOfTheResults =
        {
            "NumpadEnter: opens Abalytos",
            "Home: Search. ab",
            "Up: Abagai, hero, 1 of 3",
            "End: Abrond, hero, 3 of 3",
            "Down: Abrond, hero, 3 of 3",
        };

        /// <summary>A page of the encyclopedia, with its search still closed.</summary>
        private static NavigationHotkeysEveryKeyTests OnAPage(bool typedByTheGame)
        {
            var test = new NavigationHotkeysEveryKeyTests { _gameGivesTheSearchBoxFocus = typedByTheGame, _bar = new ASearchBar() };
            test._registry.Register(typeof(ASearchBar).FullName!, new ScreenDescriptor("Bar") { CompanionName = "EncyclopediaBar" });
            test._registry.Register(typeof(APage).FullName!, new ScreenDescriptor("Page") { BackCompanionName = "EncyclopediaBar", BackMethod = "Back", Search = KnownScreens.EncyclopediaSearch });
            test._coordinator.OnMovieLoaded("EncyclopediaBar", test._bar);
            test._coordinator.OnMovieLoaded("EncyclopediaHeroPage", new APage());
            return test;
        }

        /// <summary>The search opened with Slash, "ab" in it, and three results. The second is under the cursor.</summary>
        private static NavigationHotkeysEveryKeyTests InASearch(bool typedByTheGame)
        {
            NavigationHotkeysEveryKeyTests test = OnAPage(typedByTheGame);
            foreach (string name in new[] { "Abagai", "Abalytos", "Abrond" })
            {
                test._bar!.SearchResults.Add(new AResult(name, () => test._done.Add("opens " + name)));
            }

            test.Tick(Key.Slash);
            test.Tick();
            Assert.True(test._coordinator.IsSearchOpen);
            Assert.Equal(typedByTheGame, test._coordinator.IsSearchNativeTyping);
            test._bar!.SearchText = "ab";
            test.Tick(); // what the game's own box holds is echoed once
            test._coordinator.MoveNext();
            test._coordinator.MoveNext();
            return test;
        }

        private static string TappedInASearch(bool typedByTheGame, Key[] held, params Key[] keys)
        {
            NavigationHotkeysEveryKeyTests test = InASearch(typedByTheGame);
            string did = test.Tapped(held, keys);
            return !test._coordinator.IsSearchOpen ? "closes the search"
                : test._bar!.SearchText != "ab" ? "the search is now '" + test._bar.SearchText + "'"
                : did;
        }

        [Fact]
        public void InASearchTheModTypes_EveryLetterDigitSpaceApostropheAndMinusIsTyped()
        {
            string[] typed =
            {
                "D1 1", "D2 2", "D3 3", "D4 4", "D5 5", "D6 6", "D7 7", "D8 8", "D9 9", "D0 0", "Minus -",
                "Q q", "W w", "E e", "R r", "T t", "Y y", "U u", "I i", "O o", "P p",
                "A a", "S s", "D d", "F f", "G g", "H h", "J j", "K k", "L l", "Apostrophe '",
                "Z z", "X x", "C c", "V v", "B b", "N n", "M m", "Space  ",
            };
            var expected = new List<string>();
            foreach (string pair in typed)
            {
                string key = pair.Substring(0, pair.IndexOf(' '));
                string character = pair.Substring(pair.IndexOf(' ') + 1);
                expected.Add($"{key}: the search is now 'ab{character}'" + (key == "O" ? "; Ctrl: No objectives.; Ctrl+Shift: No objectives." : string.Empty));
            }

            expected.Insert(expected.FindIndex(line => line.StartsWith("Q:", StringComparison.Ordinal)), "BackSpace: the search is now 'a'");
            expected.Insert(expected.FindIndex(line => line.StartsWith("A:", StringComparison.Ordinal)), "Enter: opens Abalytos");
            expected.Insert(
                expected.FindIndex(line => line.StartsWith("Space:", StringComparison.Ordinal)),
                "Period: nothing; Ctrl: No encyclopedia entry here.; Ctrl+Shift: No encyclopedia entry here.");
            expected.Insert(expected.FindIndex(line => line.StartsWith("Space:", StringComparison.Ordinal)), "Slash: closes the search");
            expected.AddRange(KeysOfTheResults);

            KeySweep.AssertEveryKey(expected, (key, held) => TappedInASearch(typedByTheGame: false, held, key));
        }

        /// <summary>
        /// The game's own box has the keyboard (round 150, by the owner's word): the arrows are
        /// its own, and say where its cursor stands, here past the last letter. Home puts the
        /// cursor at the start, and End where it is (round 151). Up, Down and Enter are the
        /// results'.
        /// </summary>
        [Fact]
        public void InASearchTheGameTypes_NoLetterIsTheMods_TheBoxHasItsKeys_AndEscapeClosesIt()
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    "Escape: closes the search",
                    "O: nothing; Ctrl: No objectives.; Ctrl+Shift: No objectives.",
                    "Enter: opens Abalytos",
                    "A: nothing; Ctrl: blank; Ctrl+Shift: blank",
                    "Period: nothing; Ctrl: No encyclopedia entry here.; Ctrl+Shift: No encyclopedia entry here.",
                    "NumpadEnter: opens Abalytos",
                    "Home: a; Shift: ab selected; Ctrl+Shift: ab selected",
                    "Up: Abagai, hero, 1 of 3",
                    "Left: blank",
                    "Right: blank",
                    "End: blank",
                    "Down: Abrond, hero, 3 of 3",
                },
                (key, held) => TappedInASearch(typedByTheGame: true, held, key));
        }

        /// <summary>
        /// Round 150, from the owner's log: Escape in the game's box goes on to the game, which clears
        /// its shown results, or with none shown closes the encyclopedia. The page is said only where
        /// the game keeps it.
        /// </summary>
        [Fact]
        public void EscapeInTheGamesBox_SaysThePage_OnlyWhereTheGameKeepsIt()
        {
            NavigationHotkeysEveryKeyTests shown = InASearch(typedByTheGame: true);
            shown._bar!.IsSearchResultsShown = true;
            Assert.Equal("Page", shown.Tapped(new Key[0], Key.Escape));

            NavigationHotkeysEveryKeyTests none = InASearch(typedByTheGame: true);
            Assert.Equal(string.Empty, none.Tapped(new Key[0], Key.Escape));
            Assert.False(none._coordinator.IsSearchOpen);
        }

        /// <summary>
        /// The game's box is asked for the keyboard one frame after Slash went down, so that the
        /// Slash itself is not typed into it.
        /// </summary>
        [Fact]
        public void TheGamesSearchBoxIsAskedForTheKeyboard_OneFrameAfterSlash()
        {
            NavigationHotkeysEveryKeyTests test = OnAPage(typedByTheGame: true);

            test.Tick(Key.Slash);
            Assert.True(test._coordinator.IsSearchOpen);
            Assert.Equal(0, test._timesFocusWasAsked);

            test.Tick();
            Assert.Equal(1, test._timesFocusWasAsked);

            test.Tick();
            Assert.Equal(1, test._timesFocusWasAsked);
        }

        /// <summary>
        /// Round 150, the owner's ask: the search is also a row at the top of the page. Space on it
        /// opens what Slash opens, the game is told that its search was used, and its box is asked
        /// for the keyboard a frame later, so that the Space is not typed into it.
        /// </summary>
        [Fact]
        public void TheSearchRow_OpensTheSearch_AndTheBoxIsAskedForTheKeyboardAFrameLater()
        {
            NavigationHotkeysEveryKeyTests test = OnAPage(typedByTheGame: true);

            Assert.Equal("Search, 1 of 1", test.Tapped(new Key[0], Key.Down));
            test.Tick(Key.Space);
            Assert.True(test._coordinator.IsSearchOpen);
            Assert.Equal(1, test._bar!.SearchActivations);
            Assert.Equal(0, test._timesFocusWasAsked);

            test.Tick();
            Assert.Equal(1, test._timesFocusWasAsked);
        }

        // ---- the log ----

        /// <summary>What the log keeps of Ctrl and of Space, for a report that a modifier did not reach the game (round 86).</summary>
        [Fact]
        public void InTheLog_CtrlAndSpaceWithWhatIsHeld()
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    "LeftControl: Control key pressed.",
                    "Space: Space pressed: ctrl=False, shift=False.; Shift: Space pressed: ctrl=False, shift=True.; "
                        + "Ctrl: Space pressed: ctrl=True, shift=False.; Ctrl+Shift: Space pressed: ctrl=True, shift=True.",
                    "RightControl: Control key pressed.",
                },
                (key, held) =>
                {
                    var test = new NavigationHotkeysEveryKeyTests();
                    test.Tapped(held, key);
                    return string.Join(" | ", test._log.Entries.Select(entry => entry.Message));
                });
        }

        // ---- a story notice ----

        private sealed class ANotice
        {
            public bool IsShown { get; set; } = true;

            public int Closed { get; private set; }

            public void Close() => Closed++;
        }

        private ANotice AStoryNoticeComes()
        {
            var notice = new ANotice();
            _registry.Register(typeof(ANotice).FullName!, new ScreenDescriptor("Notice")
            {
                IsOverlay = true,
                OverlayModalProperty = "IsShown",
                OverlayActivateMethod = "Close",
                OverlayComposer = (vm, log) => "The notice.",
            });
            _coordinator.OnMovieLoaded("Notice", notice);
            return notice;
        }

        /// <summary>The keys are tapped after a story notice has come up over what this table has.</summary>
        private string TappedUnderANotice(Key[] held, params Key[] keys)
        {
            ANotice notice = AStoryNoticeComes();
            string did = Tapped(held, keys);
            return notice.Closed == 1 ? "closes the notice" : did;
        }

        /// <summary>The keys that rest, each with the line that says why.</summary>
        private static IEnumerable<string> AtRest(params Key[] keys) => keys.Select(key => key + ": A story notice is up. Enter closes it.");

        /// <summary>
        /// Round 158: a story notice has the keyboard, as it has the game's. The keys of the
        /// screens and of the map rest behind it, whatever is behind and whatever is held with
        /// them, and each says so once. Both Enters close it. What only reads goes on: Ctrl plus
        /// O, and the numbers of the screen behind. A letter is not typed into a search behind it.
        /// </summary>
        [Theory]
        [InlineData("no screen")]
        [InlineData("a list")]
        [InlineData("a list with a text field of the game's")]
        [InlineData("a search that the mod types")]
        [InlineData("a search that the game types")]
        public void UnderAStoryNotice_BothEntersCloseIt_AndTheKeysOfWhatIsBehindRest(string behind)
        {
            NavigationHotkeysEveryKeyTests Behind() => behind switch
            {
                "no screen" => new NavigationHotkeysEveryKeyTests(),
                "a list" => AList(),
                "a list with a text field of the game's" => AListUnderAField(),
                "a search that the mod types" => InASearch(typedByTheGame: false),
                "a search that the game types" => InASearch(typedByTheGame: true),
                _ => throw new ArgumentOutOfRangeException(nameof(behind), behind, "Nothing is known of it."),
            };

            var expected = new List<string>();
            expected.AddRange(AtRest(Key.D1, Key.D2, Key.D3, Key.D4, Key.D5, Key.D6, Key.D7, Key.D8, Key.D9, Key.BackSpace, Key.Tab, Key.U));
            expected.Add("O: nothing; Ctrl: The notice.; Ctrl+Shift: The notice.");
            expected.AddRange(AtRest(Key.OpenBraces, Key.CloseBraces));
            expected.Add("Enter: closes the notice");
            expected.AddRange(AtRest(Key.G, Key.H, Key.M, Key.Period, Key.Slash, Key.Space));
            if (behind.StartsWith("a list", StringComparison.Ordinal))
            {
                expected.Add("F1: The numbers");
            }

            expected.Add("NumpadEnter: closes the notice");
            expected.AddRange(AtRest(Key.Home, Key.Up, Key.PageUp, Key.Left, Key.Right, Key.End, Key.Down, Key.PageDown));

            KeySweep.AssertEveryKey(expected, (key, held) => Behind().TappedUnderANotice(held, key));
        }

        private static readonly ScreenDescriptor TheGamesStoryNotice = FindTheGamesStoryNotice();

        private static ScreenDescriptor FindTheGamesStoryNotice()
        {
            var catalog = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(catalog);
            return catalog.Find("TaleWorlds.Core.ViewModelCollection.Information.SceneNotificationVM")!;
        }

        /// <summary>The keys are tapped after a story notice that asks something has come up over what this table has, and Down was pressed this often.</summary>
        private string TappedUnderAQuestion(int timesDown, Key[] held, params Key[] keys)
        {
            var question = new FakeSceneNotification();
            var picture = new FakeSceneWidget(question);
            _registry.Register(typeof(FakeSceneNotification).FullName!, TheGamesStoryNotice);
            _coordinator.OnMovieLoaded("SceneNotification", question, buttons: picture);
            question.Tell = property => _coordinator.OnViewModelPropertyChanged(question, property);
            question.ComesUp(new FakeSceneNotification.Words
            {
                Title = "Do you want to execute dey Tervagne?", Negative = "Forget It", Affirmative = "Execute Him",
            });
            for (int time = 0; time < timesDown; time++)
            {
                Tapped(Array.Empty<Key>(), Key.Down);
            }

            string did = Tapped(held, keys);
            return picture.Pressed.Count == 0 ? did : "presses " + string.Join(" and ", picture.Pressed);
        }

        /// <summary>
        /// Round 159: on a notice that asks, the arrows, Home and End go to its buttons, Enter and
        /// Space press the one under the cursor, and Escape the one that calls it off. Every other
        /// key rests as behind any notice, and names the way to the buttons.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        public void UnderAQuestion_TheArrowsGoToItsButtons_AndEveryOtherKeyRests(int timesDown)
        {
            const string Asked = "Notice. Do you want to execute dey Tervagne? Down goes to Forget It, then to Execute Him. "
                + "Enter or Space presses the one you are on. Escape is Forget It.";
            const string Rests = "A story notice is up. Down goes to Forget It, then to Execute Him.";
            const string ForgetIt = "Forget It, 1 of 2";
            const string ExecuteHim = "Execute Him, 2 of 2";
            IEnumerable<string> AllRest(params Key[] keys) => keys.Select(key => $"{key}: {Rests}");
            bool isOnExecuteHim = timesDown == 2;
            string enter = isOnExecuteHim ? "presses AffirmativeButton" : "No button chosen yet. Down goes to Forget It, then to Execute Him.";

            var expected = new List<string> { "Escape: presses CancelButton" };
            expected.AddRange(AllRest(Key.D1, Key.D2, Key.D3, Key.D4, Key.D5, Key.D6, Key.D7, Key.D8, Key.D9, Key.BackSpace, Key.Tab, Key.U));
            expected.Add($"O: nothing; Ctrl: {Asked}; Ctrl+Shift: {Asked}");
            expected.AddRange(AllRest(Key.OpenBraces, Key.CloseBraces));
            expected.Add($"Enter: {enter}");
            expected.AddRange(AllRest(Key.G, Key.H, Key.M));
            expected.Add(isOnExecuteHim ? $"Period: No details.; Ctrl: {Rests}; Ctrl+Shift: {Rests}" : $"Period: {Rests}");
            expected.AddRange(AllRest(Key.Slash));
            expected.Add($"Space: {enter}; Ctrl: {Rests}; Ctrl+Shift: {Rests}");
            expected.Add("F1: The numbers");
            expected.Add($"NumpadEnter: {enter}");
            expected.Add($"Home: {Asked}");
            expected.Add($"Up: {(isOnExecuteHim ? ForgetIt : Asked)}");
            expected.AddRange(AllRest(Key.PageUp, Key.Left, Key.Right));
            expected.Add($"End: {ExecuteHim}");
            expected.Add($"Down: {(isOnExecuteHim ? ExecuteHim : ForgetIt)}");
            expected.AddRange(AllRest(Key.PageDown));

            KeySweep.AssertEveryKey(expected, (key, held) => AList().TappedUnderAQuestion(timesDown, held, key));
        }

        /// <summary>The list, with an Escape of the mod's that asks first, and it has asked.</summary>
        private static NavigationHotkeysEveryKeyTests AListThatAsks()
        {
            var host = new AScreen();
            NavigationHotkeysEveryKeyTests test = AList(
                screen => screen.Escape = new ScreenEscape("NoSuchMethod") { Question = "Leave it?", HeardIn = new[] { ("A.View", "HandleInput") } }, host);
            test.EscapeOn(host);
            return test;
        }

        /// <summary>Escape on a screen that has one of the mod's: it acts as the key comes up, when the game asks for it.</summary>
        private void EscapeOn(object screen)
        {
            Tick(Key.Escape);
            _coordinator.NoteEscapeReleasedOn(screen);
            Tick();
        }

        /// <summary>
        /// Round 160: while the mod asks something on a screen of the game's, only Enter and
        /// Escape are answers. Every other key of the screens and of the map says the question
        /// again, whatever is held with it; Ctrl plus O, which only reads, answers here as it does
        /// everywhere. Escape's answer comes with the game's own question for it
        /// (OwnKeysPatchTests), so the table alone does nothing with it.
        /// </summary>
        [Fact]
        public void WhileTheModAsks_EnterAnswers_AndEveryOtherKeySaysTheQuestionAgain()
        {
            IEnumerable<string> Again(params Key[] keys) => keys.Select(key => key + ": Leave it?");
            var expected = new List<string>();
            expected.AddRange(Again(Key.D1, Key.D2, Key.D3, Key.D4, Key.D5, Key.D6, Key.D7, Key.D8, Key.D9, Key.BackSpace, Key.Tab, Key.U));
            expected.Add("O: nothing; Ctrl: No objectives.; Ctrl+Shift: No objectives.");
            expected.AddRange(Again(Key.OpenBraces, Key.CloseBraces));
            expected.Add("Enter: That did not work.");
            expected.AddRange(Again(Key.G, Key.H, Key.M, Key.Period, Key.Slash, Key.Space, Key.F1));
            expected.Add("NumpadEnter: That did not work.");
            expected.AddRange(Again(Key.Home, Key.Up, Key.PageUp, Key.Left, Key.Right, Key.End, Key.Down, Key.PageDown));

            KeySweep.AssertEveryKey(expected, (key, held) => AListThatAsks().Tapped(held, key));
        }

        /// <summary>A story notice came over the screen that asks. Once it is closed nobody says the question again, so Enter must not answer it.</summary>
        [Fact]
        public void AStoryNoticeOverTheModsQuestionDropsIt()
        {
            NavigationHotkeysEveryKeyTests test = AListThatAsks();
            ANotice notice = test.AStoryNoticeComes();
            test.Tick();
            Assert.False(test._coordinator.IsEscapeAsked);

            notice.IsShown = false;

            Assert.Equal("presses Five", test.Tapped(Array.Empty<Key>(), Key.Enter));
        }

        /// <summary>Only the keys rest. The upkeep of the screen behind goes on in every frame: what came of an earlier press is said as it comes, not once the notice is gone.</summary>
        [Fact]
        public void UnderAStoryNotice_WhatCameOfAnEarlierPressIsStillSaid()
        {
            string? outcome = null;
            _registry.Register(typeof(AHost).FullName!, new ScreenDescriptor("Clan")
            {
                CustomListSource = (vm, log) => new ListSource(() => 1, _ => "Scout", _ => false, _ => false, _ => { }, whatHappened: () => outcome),
            });
            _coordinator.OnMovieLoaded("Clan", new AHost());
            AStoryNoticeComes();
            int before = _reader.Announced.Count;

            outcome = "Clan Name: Thyreans";
            Tick();

            Assert.Equal(new[] { "Clan Name: Thyreans" }, _reader.Announced.Skip(before).Select(line => line.Text));
        }

        /// <summary>Two keys that rest, in one frame: the line comes once.</summary>
        [Fact]
        public void UnderAStoryNotice_TwoKeysInOneFrameSayItOnce()
        {
            Assert.Equal("A story notice is up. Enter closes it.", AList().TappedUnderANotice(Array.Empty<Key>(), Key.Space, Key.Down));
        }

        // ---- where no list is up ----

        [Fact]
        public void WithNoScreen_OnlyTheOverlaysKeyActs()
        {
            KeySweep.AssertEveryKey(
                new[] { "O: nothing; Ctrl: No objectives.; Ctrl+Shift: No objectives." },
                (key, held) => new NavigationHotkeysEveryKeyTests().Tapped(held, key));
        }
    }
}
