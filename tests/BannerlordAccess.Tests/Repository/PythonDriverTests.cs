using System;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// A run in the shared Python process is to a script what a start of its own is: one script says
    /// everything that it can see of how it was started, both ways, and the two are held against each
    /// other. The ways to end are held by what Python does with each. No run finds what another one
    /// left behind, and none is lost by what another one did.
    /// </summary>
    public sealed class PythonDriverTests : IClassFixture<PythonDriver>, IDisposable
    {
        private readonly PythonDriver _python;

        private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("python-driver-tests");

        public PythonDriverTests(PythonDriver python)
        {
            _python = python;
        }

        public void Dispose() => _scratch.Dispose();

        private string Script(string name, params string[] lines)
        {
            string path = _scratch.File(name.Split('/'));
            File.WriteAllText(path, string.Join("\n", lines) + "\n", new UTF8Encoding(false));
            return path;
        }

        /// <summary>The lines in one order: a start of its own has two streams, and which of them is read first is chance.</summary>
        private static string[] Lines(string said) =>
            said.Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries).OrderBy(line => line, StringComparer.Ordinal).ToArray();

        [Fact]
        public void A_run_finds_everything_as_a_start_of_its_own_does()
        {
            string script = Script(
                "tells.py",
                "import os, sys",
                "print(__name__, os.path.basename(__file__), __file__ == sys.argv[0], ascii(sys.argv[1:]), ascii(os.path.basename(os.getcwd())))",
                "for stream in sys.stdout, sys.stderr:",
                "    print(stream.fileno(), stream.encoding, stream.errors, stream.line_buffering, stream.isatty())",
                "print(sys.flags.isolated, len(sys.path), sys.dont_write_bytecode)",
                "print('a warning', file=sys.stderr)",
                "sys.exit('It cannot go on')");
            string[] arguments = { "two words", ManyScriptsFolder.Letters, string.Empty };

            (int ownCode, string own) = DevToolsTests.Python(_scratch.Path, script, arguments);
            (int exitCode, string said) = _python.Run(_scratch.Path, script, arguments);

            Assert.Contains("__main__ tells.py True ['two words', ", own);
            Assert.Contains("a warning", own);
            Assert.Equal(Lines(own), Lines(said));
            Assert.Equal((1, 1), (ownCode, exitCode));
        }

        [Theory]
        [InlineData("print('to the end')", 0, "to the end")]
        [InlineData("import sys; print('no code'); sys.exit()", 0, "no code")]
        [InlineData("import sys; print('a code'); sys.exit(3)", 3, "a code")]
        [InlineData("import sys; sys.exit('words')", 1, "words")]
        public void A_run_ends_with_the_code_that_the_script_ends_with(string line, int code, string said)
        {
            Assert.Equal((code, said + Environment.NewLine), _python.Run(_scratch.Path, Script("ends.py", line)));
        }

        /// <summary>A script does that whose words are to leave it as UTF-8 whatever the machine's own signs are.</summary>
        [Fact]
        public void What_a_script_says_on_a_stream_that_it_laid_over_the_output_is_not_lost()
        {
            string script = Script(
                "lays.py",
                "import io, sys",
                "sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', newline='\\n')",
                "print('its own', end='')");

            Assert.Equal((0, "its own" + Environment.NewLine), _python.Run(_scratch.Path, script));
            Assert.Equal((0, "its own" + Environment.NewLine), _python.Run(_scratch.Path, script));
        }

        [Fact]
        public void An_error_that_nobody_caught_ends_that_run_alone()
        {
            (int exitCode, string said) = _python.Run(_scratch.Path, Script("fails.py", "print('it begins')", "{}['nothing']"));

            Assert.Equal(1, exitCode);
            Assert.Contains("it begins", Lines(said));
            Assert.Contains("KeyError: 'nothing'", Lines(said));
            Assert.Equal((0, "the next one" + Environment.NewLine), _python.Run(_scratch.Path, Script("next.py", "print('the next one')")));
        }

        /// <summary>To load a compiled module of Python's own into one process a second time can end it, and does not every time: so the test asks whether it stayed.</summary>
        [Fact]
        public void What_one_run_loaded_of_Pythons_own_serves_the_next_one_too()
        {
            string script = Script(
                "reads.py",
                "import sys",
                "print('_elementtree' in sys.modules)",
                "import xml.etree.ElementTree as tree",
                "print(tree.fromstring('<a>a text</a>').text)");

            Assert.Equal(0, _python.Run(_scratch.Path, script).ExitCode);
            Assert.Equal((0, string.Concat(new[] { "True", "a text" }.Select(line => line + Environment.NewLine))), _python.Run(_scratch.Path, script));
        }

        /// <summary>The test whose script did it fails, and says how Python ended and what was said before. The next run has a Python again.</summary>
        [Fact]
        public void A_script_that_ends_Python_itself_fails_its_own_test_alone()
        {
            string script = Script("ends all.py", "import os", "print('before', flush=True)", "os._exit(5)");

            string said = Assert.ThrowsAny<Exception>(() => { _python.Run(_scratch.Path, script); }).Message;

            Assert.Contains("ends all.py gave no answer.", said);
            Assert.Contains("Its exit code: 5. Its output: before", said);
            Assert.Equal((0, "the next one" + Environment.NewLine), _python.Run(_scratch.Path, Script("next.py", "print('the next one')")));
        }

        /// <summary>A program that a script starts writes where the script does. Neither waits for a word: the next run is not theirs to read.</summary>
        [Fact]
        public void What_a_program_says_that_a_script_started_is_the_scripts_and_neither_finds_anything_to_read()
        {
            string script = Script(
                "starts.py",
                "import subprocess, sys",
                "print('before', repr(sys.stdin.read()), flush=True)",
                "subprocess.run('cmd.exe /d /c \"(set /p word=) & (echo on one stream) & (echo on the other)1>&2\"')",
                "print('after')");

            Assert.Equal(
                (0, string.Concat(new[] { "before ''", "on one stream", "on the other", "after" }.Select(line => line + Environment.NewLine))),
                _python.Run(_scratch.Path, script));
        }

        [Fact]
        public void No_run_finds_what_another_one_left_behind()
        {
            Script("beside.py", "WHERE = 'the first folder'");
            Script("other/beside.py", "WHERE = 'the other folder'");
            string leaves = Script(
                "leaves.py",
                "import os, sys",
                "sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))",
                "import beside",
                "sys.stdout.reconfigure(errors='backslashreplace')",
                "sys.dont_write_bytecode = True",
                "os.environ['LEFT_BEHIND'] = 'yes'",
                "os.chdir(os.path.dirname(os.getcwd()))",
                "print(beside.WHERE)");
            string looks = Script(
                "other/looks.py",
                "import os, sys",
                "print('beside' in sys.modules, 'beside' in globals(), os.environ.get('LEFT_BEHIND'), len(sys.path), sys.stdout.errors, sys.dont_write_bytecode)",
                "sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))",
                "import beside",
                "print(beside.WHERE)");
            string folder = Path.Combine(_scratch.Path, "other");
            (int ExitCode, string Output) first = _python.Run(folder, looks);
            Assert.Equal(0, first.ExitCode);
            Assert.StartsWith("False False None ", first.Output);
            Assert.Contains("the other folder", first.Output);

            Assert.Equal((0, "the first folder" + Environment.NewLine), _python.Run(_scratch.Path, leaves));

            Assert.Equal(first, _python.Run(folder, looks));
        }
    }
}
