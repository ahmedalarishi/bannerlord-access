using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The check start's script, <c>tools/smoke-start.ps1</c>, run over logs written by hand
    /// (round 169): one for each way a start can go. Before, only a real start showed what the
    /// script passes and what it refuses. Since the options' check and the console's run in one
    /// start, the script reads each one's result from that check's own lines, and these logs
    /// hold that one's failure is never taken for the other's. One PowerShell process reads all
    /// of them, once for the class.
    /// </summary>
    public sealed class SmokeStartReadsALogTests : IClassFixture<SmokeStartReadsALogTests.Logs>
    {
        private const string OptionsPassed = "Options screen: opened with the keyboard, read the game's own keys, closed, and the keyboard is back where it was.";
        private const string ConsolePassed = "The mod's console: opened, went into a group of commands, completed, read its field, put its cursor at the start, "
            + "had its commands answered, closed, and the keyboard is back where it was.";
        private const string AllOver = "The checks of this start: all over.";

        private readonly Logs _logs;

        public SmokeStartReadsALogTests(Logs logs) => _logs = logs;

        /// <summary>The logs, each read once by the script.</summary>
        public sealed class Logs
        {
            private static readonly string[] Both = { "Options", "Console" };

            private static readonly (LogLevel, string)[] Head =
            {
                (LogLevel.Info, "Build: 0.1.0, commit 0000000, built 2026-01-01 00:00."),
                (LogLevel.Info, KeyFilterKeeper.InPlaceLine + " One question takes 0.010 microseconds without it and 0.014 with it."),
                (LogLevel.Debug, "Spoke [High]: Main menu"),
                (LogLevel.Debug, GameKeyCheck.ReadLine + " CombatHotKeyCategory 22 is on G; the game's texts name it \"Drop Weapon\"."),
            };

            private static readonly (LogLevel, string)[] TheOptions =
            {
                (LogLevel.Info, ChecksAtStart.Line + ": Options begins, asked for by BANNERLORDACCESS_OPTIONS. The keyboard is with 'MainMenu'."),
                (LogLevel.Info, "Options check: open; the keyboard is with 'BannerlordAccessModal'; the mod's screen has the keys; the engine is not paused."),
                (LogLevel.Info, "Options check: the Controls tab has 50 keys; the first reads \"Objectives and hints: Ctrl plus O\"."),
                (LogLevel.Info, "Options check: the Controls tab has 91 keys of the game's; the first reads \"Move Forward: W\" under \"Action, the game's keys\", and Period on it \"Moves forward. The default is W.\""),
                (LogLevel.Info, "Options check: closed; the keyboard is with 'MainMenu', as before; the engine is not paused."),
                (LogLevel.Debug, "Spoke [High]: Main menu"),
            };

            private static readonly (LogLevel, string)[] TheConsole =
            {
                (LogLevel.Info, ChecksAtStart.Line + ": Console begins, asked for by BANNERLORDACCESS_CONSOLE. The keyboard is with 'MainMenu'."),
                (LogLevel.Info, "Console check: open; the keyboard was with 'MainMenu' and is with 'QueryManager'; the engine is not paused."),
                (LogLevel.Info, "Console check: completes ''."),
                (LogLevel.Debug, "Spoke [Interrupt]: agent, group, 1 of 37"),
                (LogLevel.Info, "Console check: Enter on the group."),
                (LogLevel.Debug, "Spoke [Interrupt]: agent.add_health, 1 of 12"),
                (LogLevel.Info, "Console check: completes 'config.cheat'."),
                (LogLevel.Debug, "Spoke [Interrupt]: config.cheat_mode, 1 of 1"),
                (LogLevel.Info, "Console check: the field with the keyboard holds 'config.cheat_mode', its cursor at 17 of 17."),
                (LogLevel.Info, "Console check: Home put the cursor at 0 of 17."),
                (LogLevel.Debug, "Spoke [Again]: .NET Framework 4.8"),
                (LogLevel.Debug, UnknownCommand),
                (LogLevel.Info, "Console check: closed; the keyboard is with 'MainMenu', as before; the engine is not paused."),
                (LogLevel.Debug, "Spoke [High]: Main menu"),
            };

            private const string UnknownCommand = "Spoke [Again]: Unknown command.";

            private static readonly (LogLevel, string)[] Tail = { (LogLevel.Info, CheckStartScript.LastWords) };

            private readonly IReadOnlyDictionary<string, CheckStartScript.Reading> _readings;

            public Logs()
            {
                (LogLevel, string)[] whole = Join(Head, TheOptions, TheConsole, Over("Options, Console"), Tail);
                (LogLevel, string)[] withoutItsEnd = Join(Head, TheOptions, TheConsole, Tail);
                using var aside = new ManyScriptsFolder("check-start-copy");
                _readings = CheckStartScript.Read(
                    Log("both", whole, Both),
                    Log("both, and the log is set aside", whole, "Options", "Console", "CopyLogTo=" + aside.File("passed", "start.log")),
                    Log("no closing line, and the log is set aside", withoutItsEnd, "Options", "Console", "CopyLogTo=" + aside.File("failed", "start.log")),
                    Log("the options alone", Join(Head, TheOptions, Over("Options"), Tail), "Options"),
                    Log("the console alone", Join(Head, TheConsole, Over("Console"), Tail), "Console"),
                    Log("no check", Join(Head, Tail)),
                    Log("both, and the options were asked for", whole, "Options"),
                    Log(
                        "the options do not open",
                        Swap(whole, "Options check: open;", "Options check: NOT open; the keyboard is with 'MainMenu'; the mod's screen does NOT have the keys; the engine is not paused."),
                        Both),
                    Log("the console reads no field", Swap(whole, "the field with the keyboard holds", "Console check: NOT a text field with the keyboard."), Both),
                    Log(
                        "the keyboard is not back after the console",
                        Swap(whole, "Console check: closed;", "Console check: closed; the keyboard is with 'QueryManager', NOT as before: it was with 'MainMenu'; the engine is not paused."),
                        Both),
                    Log(
                        "a line of the options' that the script does not know says NOT",
                        Join(Head, TheOptions, Info("Options check: the Sound tab could NOT be read."), TheConsole, Over("Options, Console"), Tail),
                        Both),
                    Log(
                        "the console is held up",
                        Join(Head, TheOptions, Info(ChecksAtStart.Line + ": Console does NOT begin: the keyboard is with 'BannerlordAccessModal', and it was with 'MainMenu' before the first."), Tail),
                        Both),
                    Log(
                        "the console is held up, and then all are over",
                        Join(
                            Head,
                            TheOptions,
                            Info(ChecksAtStart.Line + ": Console does NOT begin: the keyboard is with 'BannerlordAccessModal', and it was with 'MainMenu' before the first."),
                            TheConsole,
                            Over("Options, Console"),
                            Tail),
                        Both),
                    Log(
                        "the checks do not end",
                        Join(Head, TheOptions, TheConsole, Info(ChecksAtStart.Line + " do NOT end: the keyboard is with 'QueryManager', and it was with 'MainMenu' before the first."), Tail),
                        Both),
                    Log("no closing line", Join(Head, TheOptions, TheConsole, Tail), Both),
                    Log("the console has no line", Join(Head, TheOptions, Over("Options"), Tail), Both),
                    Log("a warning", Join(Head, TheOptions, new[] { (LogLevel.Warning, "Something of the mod's could not be read.") }, TheConsole, Over("Options, Console"), Tail), Both),
                    Log("an answer after the console's last line", Join(Head, TheOptions, Without(TheConsole, UnknownCommand), new[] { (LogLevel.Debug, UnknownCommand) }, Over("Options, Console"), Tail), Both),
                    Log("an answer before the console's first line", Join(Head, new[] { (LogLevel.Debug, UnknownCommand) }, TheOptions, Without(TheConsole, UnknownCommand), Over("Options, Console"), Tail), Both),
                    Log("no main menu", Join(Without(Head, "Spoke [High]: Main menu"), Tail)),
                    Log("no filter", Join(Without(Head, KeyFilterKeeper.InPlaceLine), Tail)),
                    Log("no last words", Without(whole, CheckStartScript.LastWords), Both),
                    Log("the game's keys are not read", Join(Without(Head, GameKeyCheck.ReadLine), Tail)),
                    Log("the quiz beside the options", whole, "Quiz", "Options"),
                    Log("the quiz beside the console", whole, "Quiz", "Console"),
                    Log("a tour", whole, "Tour"),
                    Log("a player's log folder", whole, "PlayersLogFolder=C:\\Folder"),
                    new CheckStartScript.Case("no file", null, Both));
                SetAside = new Dictionary<string, (string[], string[]?)>
                {
                    ["both, and the log is set aside"] = (Lines(whole), ReadIfThere(aside.File("passed", "start.log"))),
                    ["no closing line, and the log is set aside"] = (Lines(withoutItsEnd), ReadIfThere(aside.File("failed", "start.log"))),
                };
            }

            /// <summary>
            /// Of each log that was read with -CopyLogTo: its lines as they were handed in, and the
            /// lines of the file that the script was told to write, null where none lies there.
            /// </summary>
            internal IReadOnlyDictionary<string, (string[] Log, string[]? Copy)> SetAside { get; }

            private static string[] Lines(IEnumerable<(LogLevel Level, string Message)> lines) =>
                lines.Select(line => CheckStartScript.Line(line.Level, line.Message)).ToArray();

            private static string[]? ReadIfThere(string file) => File.Exists(file) ? File.ReadAllLines(file) : null;

            /// <summary>What the script said of the log with this name.</summary>
            internal CheckStartScript.Reading this[string name] => _readings[name];

            private static CheckStartScript.Case Log(string name, IEnumerable<(LogLevel Level, string Message)> lines, params string[] arguments) =>
                new CheckStartScript.Case(name, Lines(lines), arguments);

            private static (LogLevel, string)[] Join(params (LogLevel, string)[][] parts) => parts.SelectMany(part => part).ToArray();

            private static (LogLevel, string)[] Info(string message) => new[] { (LogLevel.Info, message) };

            private static (LogLevel, string)[] Over(string names) => Info(ChecksAtStart.Line + " are over: " + names + ".");

            /// <summary>The lines with the one that holds the text replaced. There must be exactly one.</summary>
            private static (LogLevel, string)[] Swap((LogLevel Level, string Message)[] lines, string holds, string replacement)
            {
                Assert.Single(lines, line => line.Message.Contains(holds));
                return lines.Select(line => line.Message.Contains(holds) ? (line.Level, replacement) : line).ToArray();
            }

            /// <summary>The lines without the one that holds the text. There must be exactly one.</summary>
            private static (LogLevel, string)[] Without((LogLevel Level, string Message)[] lines, string holds)
            {
                Assert.Single(lines, line => line.Message.Contains(holds));
                return lines.Where(line => !line.Message.Contains(holds)).ToArray();
            }
        }

        private void Passes(string log, params string[] says)
        {
            CheckStartScript.Reading reading = _logs[log];
            Assert.True(reading.Exit == "0", "The script did not pass the log '" + log + "': " + reading);
            Says(log, says);
        }

        private void Fails(string log, params string[] says)
        {
            CheckStartScript.Reading reading = _logs[log];
            Assert.True(reading.Exit == "1", "The script did not fail the log '" + log + "': " + reading);
            Says(log, says);
        }

        private void Says(string log, params string[] says)
        {
            CheckStartScript.Reading reading = _logs[log];
            foreach (string line in says)
            {
                Assert.True(reading.Said.Contains(line), "Of the log '" + log + "' the script did not say \"" + line + "\": " + reading);
            }
        }

        // ---- the log is set aside ----

        /// <summary>
        /// Where -CopyLogTo names a file, the log that was read lies there afterwards, letter for
        /// letter: the next start writes over the one in the check start's own folder. A start
        /// that fails needs its log most, so the copy is made before the result is. The folder
        /// of the copy has a space and letters of several scripts in its name.
        /// </summary>
        [Theory]
        [InlineData("both, and the log is set aside", "0")]
        [InlineData("no closing line, and the log is set aside", "1")]
        public void The_log_that_was_read_is_set_aside_where_the_start_was_told_also_where_it_fails(string log, string exit)
        {
            Assert.True(_logs[log].Exit == exit, "The script did not end with " + exit + " on the log '" + log + "': " + _logs[log]);
            (string[] handedIn, string[]? copy) = _logs.SetAside[log];
            Assert.True(copy != null, "No copy lies where -CopyLogTo named a file: " + _logs[log]);
            Assert.Equal(handedIn, copy);
        }

        // ---- what passes ----

        [Fact]
        public void A_start_with_both_checks_passes_and_each_check_is_named_by_itself()
        {
            Passes(
                "both",
                "Result: main menu reached.",
                AllOver,
                OptionsPassed,
                ConsolePassed,
                "The filter in front of the game's keys: in place.",
                "The game's keys: read.",
                "The mod's last words: in the log.");
        }

        [Fact]
        public void Each_check_passes_in_a_start_of_its_own()
        {
            Passes("the options alone", AllOver, OptionsPassed);
            Passes("the console alone", AllOver, ConsolePassed);
        }

        [Fact]
        public void A_start_that_asks_for_no_check_passes_and_says_nothing_of_checks()
        {
            Passes("no check");
            Assert.DoesNotContain(
                _logs["no check"].Said,
                line => line.StartsWith(ChecksAtStart.Line, StringComparison.Ordinal) || line.StartsWith("Options screen:", StringComparison.Ordinal) || line.StartsWith("The mod's console:", StringComparison.Ordinal));
        }

        /// <summary>A log is read with the switches of the start that wrote it. Read with one of them, only that check is judged.</summary>
        [Fact]
        public void Only_a_check_that_is_asked_for_is_judged()
        {
            Passes("both, and the options were asked for", AllOver, OptionsPassed);
            Assert.DoesNotContain(_logs["both, and the options were asked for"].Said, line => line.StartsWith("The mod's console:", StringComparison.Ordinal));
        }

        /// <summary>The proof that reading a log reaches for nothing of the game: beside the script lie stand-ins that refuse.</summary>
        [Fact]
        public void Reading_a_log_starts_no_game_and_looks_for_none()
        {
            Passes("both", "No game was started: the log was read as it lies there.", "Log, in the file named with -ReadLog: 26 lines, 0 warnings or errors.");
            Assert.DoesNotContain(_logs["both"].Said, line => line.Contains(CheckStartScript.StandInRefusal));
        }

        // ---- one check's failure is its own ----

        [Fact]
        public void Where_the_options_do_not_open_the_start_fails_and_the_console_is_still_named_as_passed()
        {
            Fails("the options do not open", AllOver, "Options screen: the check did not pass; see the log lines below.", ConsolePassed);
        }

        [Fact]
        public void Where_the_console_reads_no_field_the_start_fails_and_the_options_are_still_named_as_passed()
        {
            Fails("the console reads no field", AllOver, OptionsPassed, "The mod's console: the check did not pass; see the log lines below.");
        }

        /// <summary>The console closed, and its last line says that the keyboard is with another than before. Nothing else is wrong.</summary>
        [Fact]
        public void Where_the_keyboard_is_not_back_after_the_console_the_start_fails_and_the_options_are_still_named_as_passed()
        {
            Fails("the keyboard is not back after the console", AllOver, OptionsPassed, "The mod's console: the check did not pass; see the log lines below.");
        }

        /// <summary>
        /// A line of a check's own that says NOT fails that check, whatever the line is: the mod can
        /// say of something new that it is not as it should be, and the script need not learn the line.
        /// </summary>
        [Fact]
        public void A_line_of_the_options_that_says_NOT_fails_them_also_one_that_the_script_does_not_know()
        {
            Fails("a line of the options' that the script does not know says NOT", AllOver, "Options screen: the check did not pass; see the log lines below.", ConsolePassed);
        }

        /// <summary>The engine's answer is spoken while the console is up. The same words said at another time are no answer.</summary>
        [Theory]
        [InlineData("an answer after the console's last line")]
        [InlineData("an answer before the console's first line")]
        public void What_the_console_said_counts_only_between_its_first_line_and_its_last(string log)
        {
            Fails(log, AllOver, OptionsPassed, "The mod's console: the check did not pass; see the log lines below.");
        }

        // ---- the checks as a whole ----

        [Fact]
        public void A_check_that_is_held_up_fails_the_start_and_is_named_as_not_begun()
        {
            Fails("the console is held up", "The checks of this start: held up; see the log lines below.", OptionsPassed, "The mod's console: the check did not begin.");
        }

        /// <summary>
        /// The mod writes down a wait of ten seconds behind a check. Where the next check began
        /// all the same and every one passed, the start still fails: something had the keyboard
        /// or was open for so long, and the next start may not get through.
        /// </summary>
        [Fact]
        public void A_check_that_was_held_up_fails_the_start_also_where_all_are_over_in_the_end()
        {
            Fails("the console is held up, and then all are over", "The checks of this start: held up; see the log lines below.", OptionsPassed, ConsolePassed);
        }

        [Fact]
        public void Checks_that_do_not_end_fail_the_start_though_each_passed()
        {
            Fails("the checks do not end", "The checks of this start: held up; see the log lines below.", OptionsPassed, ConsolePassed);
        }

        [Fact]
        public void Without_the_line_that_all_are_over_the_start_fails_though_each_passed()
        {
            Fails("no closing line", "The checks of this start: the line that says they are over did not come.", OptionsPassed, ConsolePassed);
        }

        /// <summary>The mod took one variable up and not the other: its closing line names one check, and the other has no line.</summary>
        [Fact]
        public void A_check_that_was_asked_for_and_has_no_line_fails_the_start()
        {
            Fails("the console has no line", AllOver, OptionsPassed, "The mod's console: the check did not begin.");
        }

        // ---- what every start is held to ----

        [Fact]
        public void A_warning_fails_a_start_whose_checks_passed()
        {
            Fails("a warning", AllOver, OptionsPassed, ConsolePassed, "Log, in the file named with -ReadLog: 27 lines, 1 warnings or errors.");
        }

        [Theory]
        [InlineData("no main menu", "Result: a new session started, the main menu was not reached.")]
        [InlineData("no filter", "The filter in front of the game's keys: NOT in place. No key can be kept from the game.")]
        [InlineData("the game's keys are not read", "The game's keys: NOT read. The mod's answers to them stay on the keys they start with.")]
        public void A_start_fails_without_the_main_menu_the_filter_or_the_games_keys(string log, string says)
        {
            Fails(log, says);
        }

        /// <summary>
        /// The game went down after the checks had passed, on its way out: everything else is as it
        /// should be, and the log ends before the mod was let go of.
        /// </summary>
        [Fact]
        public void A_log_without_the_mods_last_words_fails_a_start_whose_checks_passed()
        {
            Fails("no last words", AllOver, OptionsPassed, ConsolePassed, "The mod's last words: NOT in the log: no line says \"Bannerlord Access unloaded.\"");
        }

        // ---- what is refused before anything is read ----

        [Theory]
        [InlineData("the quiz beside the options", "Ask for -Quiz in a start of its own")]
        [InlineData("the quiz beside the console", "Ask for -Quiz in a start of its own")]
        [InlineData("a tour", "Ask for -Tour in a start of its own")]
        [InlineData("a player's log folder", "-ReadLog reads one log as it lies there")]
        [InlineData("no file", "No file lies where -ReadLog names a log.")]
        public void What_cannot_go_together_is_refused_before_anything_is_read(string log, string refusal)
        {
            CheckStartScript.Reading reading = _logs[log];

            Assert.Equal("thrown", reading.Exit);
            Assert.StartsWith("THROWN: " + refusal, Assert.Single(reading.Said));
        }
    }
}
