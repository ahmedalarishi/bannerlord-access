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
    /// (round 169). One is the whole log of a good start with both checks, and a few are good
    /// starts of another kind. The rest are made from these with one thing changed, or two where
    /// one must not hide the other: a line that a start is judged by is missing or stands
    /// elsewhere, a number or a word in it is another, or there is a line too many. Since the
    /// options' check and the console's run in one start, the script reads each one's result from
    /// that check's own lines, and these logs hold that one's failure is never taken for the
    /// other's. One PowerShell process reads all of them, once for the class.
    ///
    /// A log does not show how the game left: CloseBannerlordScriptTests holds that. No test runs
    /// the wait for a real game, the answer to its question about safe mode, or a tour.
    /// </summary>
    public sealed class SmokeStartReadsALogTests : IClassFixture<SmokeStartReadsALogTests.Logs>
    {
        private const string OptionsPassed = "Options screen: opened with the keyboard, read the game's own keys, closed, and the keyboard is back where it was.";
        private const string ConsolePassed = "The mod's console: opened, went into a group of commands, completed, read its field, put its cursor at the start, "
            + "had its commands answered, closed, and the keyboard is back where it was.";
        private const string AllOver = "The checks of this start: all over.";
        private const string OptionsFailed = "Options screen: the check did not pass; see the log lines below.";
        private const string ConsoleFailed = "The mod's console: the check did not pass; see the log lines below.";
        private const string LinesMissing = "The checks of this start: the line that says they are over did not come.";
        private const string NoFilter = "The filter in front of the game's keys: NOT in place. No key can be kept from the game.";
        private const string KeysNotRead = "The game's keys: NOT read. The mod's answers to them stay on the keys they start with.";
        private const string NoLastWords = "The mod's last words: NOT in the log: no line says \"Bannerlord Access unloaded.\"";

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
                (LogLevel.Debug, MainMenu),
                (LogLevel.Debug, GameKeyCheck.ReadLine + " CombatHotKeyCategory 22 is on G; the game's texts name it \"Drop Weapon\"."),
            };

            private const string MainMenu = "Spoke [High]: Main menu";

            private static readonly (LogLevel, string)[] TheOptions =
            {
                (LogLevel.Info, ChecksAtStart.Line + ": Options begins, asked for by BANNERLORDACCESS_OPTIONS. The keyboard is with 'MainMenu'."),
                (LogLevel.Info, "Options check: open; the keyboard is with 'BannerlordAccessModal'; the mod's screen has the keys; the engine is not paused."),
                (LogLevel.Info, "Options check: the Controls tab has 50 keys; the first reads \"Objectives and hints: Ctrl plus O\"."),
                (LogLevel.Info, "Options check: the Controls tab has 91 keys of the game's; the first reads \"Move Forward: W\" under \"Action, the game's keys\", and Period on it \"Moves forward. The default is W.\""),
                (LogLevel.Info, "Options check: closed; the keyboard is with 'MainMenu', as before; the engine is not paused."),
                (LogLevel.Debug, MainMenu),
            };

            private static readonly (LogLevel, string)[] TheConsole =
            {
                (LogLevel.Info, ChecksAtStart.Line + ": Console begins, asked for by BANNERLORDACCESS_CONSOLE. The keyboard is with 'MainMenu'."),
                (LogLevel.Info, "Screen narration attached: 'Console' (TextQueryPopUpVM, movie 'TextQueryPopup', depth 2)."),
                (LogLevel.Debug, "Spoke [High]: Console. Type a command. Enter runs it. Tab completes it. Escape closes."),
                (LogLevel.Info, "Console check: open; the keyboard was with 'MainMenu' and is with 'QueryManager'; the engine is not paused."),
                (LogLevel.Info, "Console check: completes ''."),
                (LogLevel.Debug, "Spoke [Interrupt]: agent, group, 1 of 37"),
                (LogLevel.Info, "Console check: Enter on the group."),
                (LogLevel.Debug, "Spoke [Interrupt]: agent.add_health, 1 of 12"),
                (LogLevel.Info, "Console check: completes 'config.cheat'."),
                (LogLevel.Debug, "Spoke [Interrupt]: config.cheat_mode, 1 of 1"),
                (LogLevel.Info, "Console check: the field with the keyboard holds 'config.cheat_mode', its cursor at 17 of 17."),
                (LogLevel.Info, "Console check: Home put the cursor at 0 of 17."),
                (LogLevel.Info, "Console command: dotnet.show_version"),
                (LogLevel.Debug, "Spoke [Again]: .NET Framework 4.8"),
                (LogLevel.Info, "Console command: bannerlord_access.no_such_command"),
                (LogLevel.Debug, UnknownCommand),
                (LogLevel.Info, "Screen narration detached (TextQueryPopUpVM, depth 1)."),
                (LogLevel.Debug, "Spoke [Interrupt]: Console closed."),
                (LogLevel.Info, "Console check: closed; the keyboard is with 'MainMenu', as before; the engine is not paused."),
                (LogLevel.Debug, MainMenu),
            };

            private const string UnknownCommand = "Spoke [Again]: Unknown command.";

            private static readonly (LogLevel, string)[] Tail = { (LogLevel.Info, CheckStartScript.LastWords) };

            /// <summary>
            /// The lines of the whole log that a start with both checks is judged by, each by a piece
            /// of it, with what the script says where that line is missing. For each of them there
            /// is a log without it. Beside the main menu they are all that the script asks for:
            /// a log of these lines alone passes.
            /// </summary>
            internal static readonly IReadOnlyDictionary<string, string> JudgedBy = new Dictionary<string, string>
            {
                [KeyFilterKeeper.InPlaceLine] = NoFilter,
                [GameKeyCheck.ReadLine] = KeysNotRead,
                ["Options check: open; "] = OptionsFailed,
                [TheGamesKeys] = OptionsFailed,
                ["Options check: closed; "] = OptionsFailed,
                ["Console check: open; "] = ConsoleFailed,
                ["agent, group, 1 of 37"] = ConsoleFailed,
                ["agent.add_health, 1 of 12"] = ConsoleFailed,
                ["config.cheat_mode, 1 of 1"] = ConsoleFailed,
                [TheField] = ConsoleFailed,
                [TheHomeKey] = ConsoleFailed,
                [".NET Framework"] = ConsoleFailed,
                [UnknownCommand] = ConsoleFailed,
                [TheConsoleClosed] = ConsoleFailed,
                [" are over: "] = LinesMissing,
                [CheckStartScript.LastWords] = NoLastWords,
            };

            private const string TheModsKeys = " keys; the first reads ";
            private const string TheGamesKeys = " keys of the game's; ";
            private const string TheField = "the field with the keyboard holds ";
            private const string TheHomeKey = "Home put the cursor ";
            private const string TheConsoleClosed = "Console check: closed; ";

            private readonly IReadOnlyDictionary<string, CheckStartScript.Reading> _readings;
            private readonly IReadOnlyDictionary<string, string[]> _handedIn;

            public Logs()
            {
                (LogLevel, string)[] whole = Join(Head, TheOptions, TheConsole, Over("Options, Console"), Tail);
                (LogLevel, string)[] withoutItsEnd = Join(Head, TheOptions, TheConsole, Tail);
                using var aside = new ManyScriptsFolder("check-start-copy");
                var logs = new List<CheckStartScript.Case>
                {
                    Log("both", whole, Both).AsAPersonRunsIt(),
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
                    Log("the tab has no key of the mod's", Swap(whole, TheModsKeys, "Options check: the Controls tab does NOT have a key of the mod's."), Both),
                    Log("the mod's first key has no name", Swap(whole, TheModsKeys, "Options check: the Controls tab has 50 keys; the first does NOT have a name: it reads \": Ctrl plus O\"."), Both),
                    Log("the game's list of its keys is not read", Swap(whole, TheGamesKeys, "Options check: the Controls tab has 0 keys of the game's: its own list could NOT be read."), Both),
                    Log(
                        "the game's first key has no explanation",
                        Swap(
                            whole,
                            TheGamesKeys,
                            "Options check: the Controls tab has 91 keys of the game's; the first does NOT have an explanation: it reads \"Move Forward: W\" under \"Action, the game's keys\", and Period on it \"The default is W.\""),
                        Both),
                    Log(
                        "no check begins",
                        Join(Head, Info(ChecksAtStart.Line + ": Options does NOT begin: no screen of the mod's own opens now, and a player would hear \"Close the console first.\"."), Tail),
                        Both),
                    Log(
                        "the game's own words say NOT",
                        Swap(
                            Swap(whole, TheGamesKeys, "Options check: the Controls tab has 91 keys of the game's; the first reads \"Do NOT Move: W\" under \"NOT an action\", and Period on it \"Does NOT move.\nNOT on foot.\""),
                            "Console check: Enter on the group.",
                            "Console check: Enter on the group \"Do NOT use\"."),
                        Both),
                    Log(
                        "NOT stands between two of the game's own words",
                        Swap(whole, TheGamesKeys, "Options check: the Controls tab has 91 keys of the game's; the first reads \"Move Forward: W\" under NOT a group: \"\", and Period on it \"Moves forward.\""),
                        Both),
                    Log("only the lines that are judged", whole.Where(line => line.Item2 == MainMenu || JudgedBy.Keys.Any(line.Item2.Contains)), Both),
                    Log("the options' first line does not name the keys", Swap(whole, "Options check: open;", "Options check: open; the keyboard is with 'BannerlordAccessModal'; the engine is not paused."), Both),
                    Log("the options' last line does not say as before", Swap(whole, "Options check: closed;", "Options check: closed; the keyboard is with 'MainMenu'; the engine is not paused."), Both),
                    Log("the field's cursor is not behind its last letter", Swap(whole, TheField, "Console check: the field with the keyboard holds 'config.cheat_mode', its cursor at 16 of 17."), Both),
                    Log("the field holds what was typed", Swap(whole, TheField, "Console check: the field with the keyboard holds 'config.cheat', its cursor at 12 of 12."), Both),
                    Log("Home leaves the cursor where it was", Swap(whole, TheHomeKey, "Console check: Home put the cursor at 17 of 17."), Both),
                    Log("a command of another group follows the group's name", Swap(whole, "agent.add_health, 1 of 12", "Spoke [Interrupt]: campaign.add_gold, 1 of 12"), Both),
                    Log("the console's last line is not that it closed", Swap(whole, TheConsoleClosed, "Console check: over; the keyboard is with 'MainMenu', as before; the engine is not paused."), Both),
                    Log("the sound check", Join(Head, Info("Sound check played: left, then right."), Tail), "SoundCheck"),
                    Log("the sound check does not play", Join(Head, Tail), "SoundCheck"),
                    Log("the quiz", Join(Head, Info("Hearing quiz opened."), Info("Hearing quiz check played: right, then left."), Tail), "Quiz"),
                    Log("the quiz does not play", Join(Head, Info("Hearing quiz opened."), Tail), "Quiz"),
                    Log("the combat mode is switched off", Join(Swap(Head, KeyFilterKeeper.InPlaceLine, ModRoot.CombatModeOffLine), Tail)),
                    Log("a line is asked for", Join(Head, Tail), "Show=Build:"),
                    Log(
                        "twelve warnings",
                        Join(Head, TheOptions, Enumerable.Range(1, 12).Select(number => (LogLevel.Warning, "The options could not be written, for the " + number + ". time.")).ToArray(), Over("Options"), Tail),
                        "Options"),
                    Log("something private", Join(Head, Info("A file: " + AFolderOfThisUser() + "\\file.txt"), Tail)).AsAPersonRunsIt(),
                    Log("no main menu", Join(Without(Head, MainMenu), Tail)),
                    Log("no main menu, and the checks were asked for", Join(Without(Head, MainMenu), Tail), Both),
                    Log(
                        "the options do not open, and there is a warning",
                        Join(Swap(whole, "Options check: open;", "Options check: NOT open; the keyboard is with 'MainMenu'; the mod's screen does NOT have the keys; the engine is not paused."), new[] { (LogLevel.Warning, "Something of the mod's could not be read.") }),
                        Both),
                    Log("no filter", Join(Without(Head, KeyFilterKeeper.InPlaceLine), Tail)),
                    Log("the game's keys are not read", Join(Without(Head, GameKeyCheck.ReadLine), Tail)),
                    Log("the quiz beside the options", whole, "Quiz", "Options"),
                    Log("the quiz beside the console", whole, "Quiz", "Console"),
                    Log("a tour", whole, "Tour"),
                    Log("a player's log folder", whole, "PlayersLogFolder=C:\\Folder"),
                    new CheckStartScript.Case("no file", null, Both),
                    new CheckStartScript.Case("what the root wrote", ARoot.LogOfAStartWithBothChecks(), Both).AsAPersonRunsIt(),
                };
                logs.AddRange(JudgedBy.Keys.Select(line => Log("without " + line, Without(whole, line), Both)));
                _readings = CheckStartScript.Read(logs.ToArray());
                _handedIn = logs.ToDictionary(log => log.Name, log => log.Lines ?? Array.Empty<string>());
                SetAside = new Dictionary<string, string[]?>
                {
                    ["both, and the log is set aside"] = ReadIfThere(aside.File("passed", "start.log")),
                    ["no closing line, and the log is set aside"] = ReadIfThere(aside.File("failed", "start.log")),
                };
            }

            /// <summary>The mod's root, for the log that it writes itself. The mod's last words are put behind its lines: SubModule writes them, which needs the running game.</summary>
            private sealed class ARoot : ModRootHarness
            {
                internal static string[] LogOfAStartWithBothChecks()
                {
                    using var root = new ARoot();
                    root.RunAStartWithBothChecks();
                    return root._sink.Entries
                        .Select(entry => CheckStartScript.Line(entry.Level, entry.Message))
                        .Append(CheckStartScript.Line(LogLevel.Info, CheckStartScript.LastWords))
                        .ToArray();
                }
            }

            /// <summary>
            /// Of each log that was read with -CopyLogTo: the lines of the file that the script was
            /// told to write, null where none lies there.
            /// </summary>
            internal IReadOnlyDictionary<string, string[]?> SetAside { get; }

            /// <summary>The lines of the log with this name, as the script got them.</summary>
            internal string[] HandedIn(string name) => _handedIn[name];

            private static string[] Lines(IEnumerable<(LogLevel Level, string Message)> lines) =>
                lines.Select(line => CheckStartScript.Line(line.Level, line.Message)).ToArray();

            private static string[]? ReadIfThere(string file) => File.Exists(file) ? File.ReadAllLines(file) : null;

            /// <summary>A folder of the person who runs the tests. It stands in a log of this class for as long as the script reads that, and no test prints it.</summary>
            private static string AFolderOfThisUser() => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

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

        private void Fails(string log, params string[] says) => EndsWith("1", log, says);

        /// <summary>The start fails for a check that was asked for, and its exit code says so.</summary>
        private void FailsACheck(string log, params string[] says) => EndsWith(CheckStartScript.ACheckFailed, log, says);

        private void EndsWith(string exit, string log, string[] says)
        {
            CheckStartScript.Reading reading = _logs[log];
            Assert.True(reading.Exit == exit, "The script did not end with " + exit + " on the log '" + log + "': " + reading);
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
        [InlineData("no closing line, and the log is set aside", CheckStartScript.ACheckFailed)]
        public void The_log_that_was_read_is_set_aside_where_the_start_was_told_also_where_it_fails(string log, string exit)
        {
            Assert.True(_logs[log].Exit == exit, "The script did not end with " + exit + " on the log '" + log + "': " + _logs[log]);
            string[]? copy = _logs.SetAside[log];
            Assert.True(copy != null, "No copy lies where -CopyLogTo named a file: " + _logs[log]);
            Assert.Equal(_logs.HandedIn(log), copy);
        }

        // ---- what of the log is printed ----

        /// <summary>
        /// Below the results stand the lines of the log that they rest on, so that nobody has to
        /// open the log to see why. Each of them is printed, however many fit, once and in the
        /// log's order. In a start with the console, 14 lines name it, and the one that says that
        /// it closed comes 13th.
        /// </summary>
        [Theory]
        [InlineData("both")]
        [InlineData("the options alone")]
        [InlineData("the console alone")]
        [InlineData("the sound check")]
        [InlineData("the quiz")]
        [InlineData("the combat mode is switched off")]
        [InlineData("no check")]
        public void Each_line_that_the_results_rest_on_is_printed_once_and_in_the_logs_order(string log)
        {
            Assert.Equal(_logs.HandedIn(log).Where(IsJudged), PrintedOf(log));
        }

        /// <summary>The warnings come first: each of them fails the start. One that fits a pattern of the printing as well does not come a second time.</summary>
        [Fact]
        public void Each_warning_is_printed_once_and_before_the_other_lines()
        {
            Fails("twelve warnings", AllOver, OptionsPassed);
            string[] lines = _logs.HandedIn("twelve warnings");
            string[] warnings = lines.Where(IsAWarning).ToArray();
            Assert.Equal(12, warnings.Length);
            Assert.Equal(warnings.Concat(lines.Where(line => !IsAWarning(line) && IsJudged(line))), PrintedOf("twelve warnings"));
        }

        [Fact]
        public void A_line_that_the_caller_asks_for_is_printed_as_well()
        {
            Assert.Equal(_logs.HandedIn("a line is asked for"), PrintedOf("a line is asked for"));
        }

        private static bool IsAWarning(string line) => line.Contains(" [Warning] ");

        /// <summary>Whether a line of the logs that pass says something of the results. Two of them do not.</summary>
        private static bool IsJudged(string line) => !line.Contains("] Build: ") && !line.Contains("] Screen narration detached ");

        /// <summary>The lines of the log that the script printed, without the two spaces before each.</summary>
        private string[] PrintedOf(string log) =>
            _logs[log].Said.Where(line => line.StartsWith(CheckStartScript.Printed, StringComparison.Ordinal)).Select(line => line.Substring(2)).ToArray();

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

        /// <summary>
        /// The other logs here are written by hand. This one the root wrote: a word that changes on one
        /// side alone fails here, and not in the next real start.
        /// </summary>
        [Fact]
        public void What_the_root_writes_in_a_start_with_both_checks_passes()
        {
            Passes("what the root wrote", AllOver, OptionsPassed, ConsolePassed);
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

        /// <summary>The settings can switch the combat mode off. Then no filter stands in front of the game's keys, and that is no fault.</summary>
        [Fact]
        public void A_start_passes_without_the_filter_where_the_settings_switch_the_combat_mode_off()
        {
            Passes("the combat mode is switched off", "The filter in front of the game's keys: left out, because the settings switch the combat mode off.");
        }

        [Fact]
        public void A_sound_check_and_a_quiz_that_played_pass()
        {
            Passes("the sound check", "Sound check: played.");
            Passes("the quiz", "Hearing quiz: opened, played and closed.");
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
            Passes("both", "No game was started: the log was read as it lies there.", "Log, in the file named with -ReadLog: 32 lines, 0 warnings or errors.");
            Assert.DoesNotContain(_logs["both"].Said, line => line.Contains(CheckStartScript.StandInRefusal));
        }

        // ---- the lines that a start is judged by ----

        /// <summary>What <see cref="Without_a_line_that_it_is_judged_by_the_start_fails"/> takes out, one line after the other.</summary>
        public static IEnumerable<object[]> JudgedLines() => Logs.JudgedBy.Keys.Select(line => new object[] { line });

        /// <summary>
        /// The mod writes down what it found, whatever that is, and it says NOT of few things. For
        /// the rest the script is the only judge: a line that did not come is found nowhere else.
        /// Where a line of one check is missing, the other is still named as passed. The exit code
        /// tells the checks' lines from the ones that every start has.
        /// </summary>
        [Theory]
        [MemberData(nameof(JudgedLines))]
        public void Without_a_line_that_it_is_judged_by_the_start_fails(string line)
        {
            string says = Logs.JudgedBy[line];
            string[] passed = new[] { OptionsPassed, ConsolePassed }.Where(check => check != PassedInPlaceOf(says)).ToArray();
            bool ofACheck = says == OptionsFailed || says == ConsoleFailed || says == LinesMissing;
            EndsWith(ofACheck ? CheckStartScript.ACheckFailed : "1", "without " + line, passed.Prepend(says).ToArray());
        }

        /// <summary>What a check says that passes, by what it says where it fails. Null for a line that belongs to neither check.</summary>
        private static string? PassedInPlaceOf(string failed) => failed == OptionsFailed ? OptionsPassed : failed == ConsoleFailed ? ConsolePassed : null;

        /// <summary>So no line that the script asks for is left out of that list: with the main menu, those lines alone pass.</summary>
        [Fact]
        public void The_lines_that_a_start_is_judged_by_are_enough_for_it_to_pass()
        {
            Passes("only the lines that are judged", AllOver, OptionsPassed, ConsolePassed);
        }

        /// <summary>Each line is there, and one of them says nothing of the keyboard. No line says NOT.</summary>
        [Theory]
        [InlineData("the options' first line does not name the keys")]
        [InlineData("the options' last line does not say as before")]
        public void The_options_fail_where_their_lines_say_less(string log)
        {
            FailsACheck(log, AllOver, OptionsFailed, ConsolePassed);
        }

        /// <summary>Each line is there, and one number or one word in it is another. No line says NOT.</summary>
        [Theory]
        [InlineData("the field's cursor is not behind its last letter")]
        [InlineData("the field holds what was typed")]
        [InlineData("Home leaves the cursor where it was")]
        [InlineData("a command of another group follows the group's name")]
        [InlineData("the console's last line is not that it closed")]
        public void The_console_fails_where_its_lines_say_something_else(string log)
        {
            FailsACheck(log, AllOver, OptionsPassed, ConsoleFailed);
        }

        [Theory]
        [InlineData("the sound check does not play", "Sound check: did not play; see the log lines below.")]
        [InlineData("the quiz does not play", "Hearing quiz: did not play; see the log lines below.")]
        public void A_sound_check_or_a_quiz_that_did_not_play_fails_the_start_that_asked_for_it(string log, string says)
        {
            FailsACheck(log, says);
        }

        // ---- one check's failure is its own ----

        [Fact]
        public void Where_the_options_do_not_open_the_start_fails_and_the_console_is_still_named_as_passed()
        {
            FailsACheck("the options do not open", AllOver, OptionsFailed, ConsolePassed);
        }

        [Fact]
        public void Where_the_console_reads_no_field_the_start_fails_and_the_options_are_still_named_as_passed()
        {
            FailsACheck("the console reads no field", AllOver, OptionsPassed, ConsoleFailed);
        }

        /// <summary>The console closed, and its last line says that the keyboard is with another than before. Nothing else is wrong.</summary>
        [Fact]
        public void Where_the_keyboard_is_not_back_after_the_console_the_start_fails_and_the_options_are_still_named_as_passed()
        {
            FailsACheck("the keyboard is not back after the console", AllOver, OptionsPassed, ConsoleFailed);
        }

        /// <summary>
        /// A line of a check's own that says NOT fails that check, whatever the line is: the mod can
        /// say of something new that it is not as it should be, and the script need not learn the line.
        /// </summary>
        [Fact]
        public void A_line_of_the_options_that_says_NOT_fails_them_also_one_that_the_script_does_not_know()
        {
            FailsACheck("a line of the options' that the script does not know says NOT", AllOver, OptionsFailed, ConsolePassed);
        }

        /// <summary>
        /// What the mod writes where the Controls tab has no key of the mod's or of the game's, or
        /// where the first of them has a text missing. The word NOT stands before what the line quotes.
        /// </summary>
        [Theory]
        [InlineData("the tab has no key of the mod's")]
        [InlineData("the mod's first key has no name")]
        [InlineData("the game's list of its keys is not read")]
        [InlineData("the game's first key has no explanation")]
        public void The_options_fail_where_the_Controls_tab_has_no_key_or_a_key_without_its_texts(string log)
        {
            FailsACheck(log, AllOver, OptionsFailed, ConsolePassed);
        }

        /// <summary>
        /// A check's own lines quote words of the game's, as what it calls a key. A NOT among those
        /// says nothing of how the check went, also where such a text goes on in the log's next
        /// line. One outside the quotes does, also where it stands between two of them.
        /// </summary>
        [Fact]
        public void A_NOT_in_the_games_own_words_fails_no_check_and_one_between_two_of_them_does()
        {
            Passes("the game's own words say NOT", AllOver, OptionsPassed, ConsolePassed);
            FailsACheck("NOT stands between two of the game's own words", AllOver, OptionsFailed, ConsolePassed);
        }

        /// <summary>The engine's answer is spoken while the console is up. The same words said at another time are no answer.</summary>
        [Theory]
        [InlineData("an answer after the console's last line")]
        [InlineData("an answer before the console's first line")]
        public void What_the_console_said_counts_only_between_its_first_line_and_its_last(string log)
        {
            FailsACheck(log, AllOver, OptionsPassed, ConsoleFailed);
        }

        // ---- the checks as a whole ----

        [Fact]
        public void A_check_that_is_held_up_fails_the_start_and_is_named_as_not_begun()
        {
            FailsACheck("the console is held up", "The checks of this start: held up; see the log lines below.", OptionsPassed, "The mod's console: the check did not begin.");
        }

        /// <summary>A screen of the mod's that somebody opened at the main menu is in the way of the first check, and stays.</summary>
        [Fact]
        public void Checks_of_which_the_first_is_held_up_fail_the_start_and_none_has_begun()
        {
            FailsACheck("no check begins", "The checks of this start: held up; see the log lines below.", "Options screen: the check did not begin.", "The mod's console: the check did not begin.");
        }

        /// <summary>
        /// The mod writes down a wait of ten seconds behind a check. Where the next check began
        /// all the same and every one passed, the start still fails: something had the keyboard
        /// or was open for so long, and the next start may not get through.
        /// </summary>
        [Fact]
        public void A_check_that_was_held_up_fails_the_start_also_where_all_are_over_in_the_end()
        {
            FailsACheck("the console is held up, and then all are over", "The checks of this start: held up; see the log lines below.", OptionsPassed, ConsolePassed);
        }

        [Fact]
        public void Checks_that_do_not_end_fail_the_start_though_each_passed()
        {
            FailsACheck("the checks do not end", "The checks of this start: held up; see the log lines below.", OptionsPassed, ConsolePassed);
        }

        [Fact]
        public void Without_the_line_that_all_are_over_the_start_fails_though_each_passed()
        {
            FailsACheck("no closing line", LinesMissing, OptionsPassed, ConsolePassed);
        }

        /// <summary>The mod took one variable up and not the other: its closing line names one check, and the other has no line.</summary>
        [Fact]
        public void A_check_that_was_asked_for_and_has_no_line_fails_the_start()
        {
            FailsACheck("the console has no line", AllOver, OptionsPassed, "The mod's console: the check did not begin.");
        }

        /// <summary>
        /// The exit code names the check also where something else is wrong as well. Where the main
        /// menu was not reached no check could begin, and a start for one of them alone would say
        /// nothing of that: the code is then the one for everything else.
        /// </summary>
        [Fact]
        public void The_exit_code_names_a_failed_check_beside_another_fault_and_none_without_the_main_menu()
        {
            FailsACheck("the options do not open, and there is a warning", OptionsFailed, ConsolePassed);
            Fails("no main menu, and the checks were asked for", "Result: a new session started, the main menu was not reached.");
        }

        // ---- what every start is held to ----

        [Fact]
        public void A_warning_fails_a_start_whose_checks_passed()
        {
            Fails("a warning", AllOver, OptionsPassed, ConsolePassed, "Log, in the file named with -ReadLog: 33 lines, 1 warnings or errors.");
        }

        [Theory]
        [InlineData("no main menu", "Result: a new session started, the main menu was not reached.")]
        [InlineData("no filter", NoFilter)]
        [InlineData("the game's keys are not read", KeysNotRead)]
        public void A_start_fails_without_the_main_menu_the_filter_or_the_games_keys(string log, string says)
        {
            Fails(log, says);
        }

        /// <summary>
        /// The log names a folder of the person who runs the tests. The start fails, and no line of
        /// the log is printed. What was said is in no message here: a script that went wrong
        /// would have printed that folder.
        /// </summary>
        [Fact]
        public void A_log_that_names_something_private_fails_the_start_and_no_line_of_it_is_printed()
        {
            CheckStartScript.Reading reading = _logs["something private"];
            Assert.True(reading.Exit == "1", "The script ended with " + reading.Exit + " on a log that names a folder of the user's own.");
            Assert.True(
                reading.Said.Contains("  No line of the log is printed here: one of them holds something private."),
                "The script did not say why it prints no line of the log.");
            Assert.True(!reading.Said.Any(line => line.StartsWith(CheckStartScript.Printed, StringComparison.Ordinal)), "The script printed lines of a log that names a folder of the user's own.");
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
