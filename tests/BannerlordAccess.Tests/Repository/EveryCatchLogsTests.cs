using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// No failure is silent (round 164): every catch of the mod writes a line into the log that
    /// has the exception in it, or throws on. One that does neither is listed here with where
    /// its failure goes instead, and the log's own have nowhere left to go. Round 132 looked
    /// through the catches once, by a script, and mended two that kept silent. A pattern over
    /// the source, not a proof: a line that a catch writes in one case alone counts as written.
    /// </summary>
    public class EveryCatchLogsTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        /// <summary>The files with catches that write no line themselves: how many, and where the failure goes.</summary>
        private static readonly IReadOnlyDictionary<string, (int Catches, string Where)> HandedOn = new Dictionary<string, (int, string)>
        {
            [RepositoryTree.ModSource + "Abstractions/Adapters/OpenAlDevice.cs"] = (1, "into the notes on the sound's opening, which the log gets"),
            [RepositoryTree.ModSource + "Abstractions/Adapters/PlayerFiles.cs"] = (1, "back to the start, which asks before there is a log, and writes the reason into the log that it opens then"),
            [RepositoryTree.ModSource + "Audio/SurroundSweep.cs"] = (2, "to LogReadFailure, which writes the line"),
            [RepositoryTree.ModSource + "Hooks/SceneAttackTiming.cs"] = (2, "to LogAttackTimingFailure, which writes the line"),
            [RepositoryTree.ModSource + "Services/FileLogSink.cs"] = (4, "the log's own: into the first lines of the new log, back to the start, and twice nowhere, since it is the log that failed"),
            [RepositoryTree.ModSource + "Services/KeyClaims.cs"] = (2, "to Break, which writes the line and takes the filter out of the keys' way"),
            [RepositoryTree.ModSource + "Services/LogService.cs"] = (1, "the log's own: nowhere, since it is the log that failed"),
            [RepositoryTree.ModSource + "Services/PrivateFolders.cs"] = (1, "to the log's first lines, which name each folder that is not known; it is asked while the log is being opened"),
            [RepositoryTree.ModSource + "Services/Translator.cs"] = (2, "into the problems of the line, and each of them is written"),
        };

        /// <summary>A comment, or a text or a letter between quotes: a word or a brace in one of them is no code.</summary>
        internal static readonly Regex CommentOrText = new Regex(
            @"(?<comment>//[^\n]*|/\*[\s\S]*?\*/)|(?:@\$?|\$@)""(?:[^""]|"""")*""|\$?""(?:\\.|[^""\\\n])*""|'(?:\\.|[^'\\\n])+'");

        /// <summary>A catch up to the brace that opens its block, with the exception's name where it has one.</summary>
        private static readonly Regex Catch = new Regex(@"\bcatch\b(?:\s*\(\s*[\w.]+(?:\s+(?<name>\w+))?\s*\))?[^{]*");

        /// <summary>A line written through the log service, or through a memory of the lines that are written once.</summary>
        private static readonly Regex LineWritten = new Regex(@"\b(?:_log|log|Log|_once)\??\.(?:Error|Warn|Info|Debug)(?:Once)?\(");

        private static readonly Regex Thrown = new Regex(@"\bthrow\b");

        /// <summary>The catches in a piece of code that neither write a line with the exception nor throw on, each by the number of its line.</summary>
        internal static List<int> QuietCatchesIn(string code)
        {
            string text = code.Replace("\r\n", "\n");
            string withTexts = CommentOrText.Replace(text, match => match.Groups["comment"].Success ? Blank(match.Value) : match.Value);
            string bare = CommentOrText.Replace(text, match => Blank(match.Value));
            var quiet = new List<int>();
            foreach (Match found in Catch.Matches(bare))
            {
                int begin = found.Index + found.Length;
                string block = bare.Substring(begin, LengthOfWhatOpens(bare, begin, '{', '}'));

                // In the line itself, and not beside it. It may stand in the line's own text: $"...: {exception.Message}".
                string name = found.Groups["name"].Value;
                bool written = name.Length > 0 && LineWritten.Matches(block).Cast<Match>().Any(line =>
                {
                    int open = begin + line.Index + line.Length - 1;
                    return Regex.IsMatch(withTexts.Substring(open, LengthOfWhatOpens(bare, open, '(', ')')), @"\b" + name + @"\b");
                });
                if (!written && !Thrown.IsMatch(block))
                {
                    quiet.Add(bare.Substring(0, found.Index).Count(letter => letter == '\n') + 1);
                }
            }

            return quiet;
        }

        /// <summary>As many blanks, on as many lines: everything behind it keeps its place.</summary>
        private static string Blank(string piece) => Regex.Replace(piece, @"[^\n]", " ");

        /// <summary>From the brace or the parenthesis at a place up to the one that closes it.</summary>
        private static int LengthOfWhatOpens(string bare, int begin, char opens, char closes)
        {
            int depth = 0;
            for (int at = begin; at < bare.Length; at++)
            {
                if (bare[at] == opens)
                {
                    depth++;
                }
                else if (bare[at] == closes && --depth == 0)
                {
                    return at + 1 - begin;
                }
            }

            return bare.Length - begin;
        }

        [Fact]
        public void Every_catch_writes_what_failed_or_is_listed_with_where_the_failure_goes()
        {
            Dictionary<string, List<int>> quiet = RepositoryTree.ModSourceFiles(Root)
                .ToDictionary(name => name, name => QuietCatchesIn(File.ReadAllText(RepositoryTree.FullPath(Root, name))));

            Problems.AssertNone(quiet.Keys.Union(HandedOn.Keys).Select(name =>
            {
                List<int> lines = quiet.TryGetValue(name, out List<int>? found) ? found : new List<int>();
                int listed = HandedOn.TryGetValue(name, out (int Catches, string Where) reason) ? reason.Catches : 0;
                return lines.Count == listed
                    ? null
                    : $"{name}: {lines.Count} of its catches write no line with the exception in it ({string.Join(", ", lines.Select(line => "line " + line))}), and the list has {listed}. "
                        + "Write what failed through the log service. Where the failure is handed on, list the catch with where it goes.";
            }));
        }

        // ---- the pattern finds one ----

        [Theory]
        [InlineData("try { A(); } catch { }")]
        [InlineData("try { A(); } catch (Exception) { return null; }")]
        [InlineData("try { A(); } catch (Exception exception) { failure = exception.Message; }")]
        [InlineData("try { A(); } catch (Exception exception) { _log.Error(\"It failed.\"); }")]
        [InlineData("try { A(); } catch (Exception) { _log.Error(\"It failed.\"); }")]
        [InlineData("try { A(); } catch (Exception exception) { failure = exception.Message; _log.Error(\"It failed.\"); }")]
        [InlineData("try { A(); } catch (Exception exception) { _log.Error(\"It failed.\"); Again(exception); }")]
        [InlineData("try { A(); } catch (Exception exception) { // _log.Error(\"It failed.\", exception);\n }")]
        [InlineData("try { A(); } catch (Exception exception) { // The exception says no more.\n _log.Error(\"It failed.\"); }")]
        [InlineData("try { A(); } catch (Exception exception) when (exception is IOException) { Say(\"_log.Error(exception)\"); }")]
        [InlineData("try { A(); } catch (Exception exception) { Say(\"{\"); } _log.Error(\"Behind it.\", exception);")]
        public void A_catch_that_keeps_silent_is_found(string code)
        {
            Assert.Equal(new[] { 1 }, QuietCatchesIn(code));
        }

        [Theory]
        [InlineData("try { A(); } catch (Exception exception) { _log.Error(\"It failed.\", exception); }")]
        [InlineData("try { A(); } catch (Exception exception) { _log?.WarnOnce($\"It failed: {exception.Message}\"); return null; }")]
        [InlineData("try { A(); } catch (System.IO.IOException busy) when (Again(busy)) { if (B()) { C(); } PatchContext.Log.ErrorOnce(\"})\", busy); }")]
        [InlineData("try { A(); } catch (Exception exception) { // Every frame's.\n _once.Error(@\"a folder\\\", exception); }")]
        [InlineData("try { A(); } catch { End(false); throw; }")]
        [InlineData("try { A(); } catch (Exception exception) { throw new InvalidOperationException(\"It failed.\", exception); }")]
        [InlineData("// a catch { } in a comment\nstring said = \"a catch { }\"; /* catch { } */ char brace = '}';")]
        public void One_that_writes_or_throws_is_not(string code)
        {
            Assert.Empty(QuietCatchesIn(code));
        }

        [Fact]
        public void Each_is_named_by_its_line()
        {
            Assert.Equal(
                new[] { 4, 10 },
                QuietCatchesIn("try\n{\n}\ncatch\n{\n}\n\n/* a comment\n   of two lines */ try { }\ncatch (Exception)\n{\n}\n"));
        }
    }
}
