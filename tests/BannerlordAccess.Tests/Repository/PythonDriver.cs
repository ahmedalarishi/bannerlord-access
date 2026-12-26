using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// Runs the developers' Python scripts for a class of tests, one run after another, in one
    /// Python process: to start Python takes longer than most of these runs do. For the script a run
    /// is a start of its own. It is the main program, with its own arguments, in the folder that it is
    /// started in; its words leave it in the same signs, and those of a program that it starts go the
    /// same way; and what it changed in Python is put back after it. PythonDriverTests holds a run
    /// against a real start.
    /// </summary>
    public sealed class PythonDriver : IDisposable
    {
        private const int LimitMilliseconds = 120000;

        /// <summary>
        /// Each line that comes in is one run: the folder, the script and its arguments. Each line
        /// that goes out is how it ended: the exit code, and everything that was said on either stream.
        /// Both go by handles that nobody else has. To a script and the programs that it starts there
        /// is nothing to read, and what they write lies in a file beside this one until they are done.
        /// </summary>
        private const string Driver = @"import base64, os, runpy, sys, traceback

PYTHONS_OWN = sys.base_prefix
SIGNS = [(stream.encoding, stream.errors) for stream in (sys.stdout, sys.stderr)]
runs, answers = os.fdopen(os.dup(0), 'rb'), os.fdopen(os.dup(1), 'wb')
said = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'said.txt'), 'wb+', 0)
os.dup2(os.open(os.devnull, os.O_RDONLY), 0)
os.dup2(said.fileno(), 1)
os.dup2(said.fileno(), 2)


def run(folder, script, *given):
    before = os.getcwd(), dict(os.environ), list(sys.path), sys.dont_write_bytecode, set(sys.modules)
    os.chdir(folder)
    sys.argv = [script, *given]
    own = [open(number, 'w', -1 if number == 1 else 1, *signs, closefd=False) for number, signs in enumerate(SIGNS, 1)]
    sys.stdout, sys.stderr = own
    code = 0
    try:
        runpy.run_path(script, run_name='__main__')
    except SystemExit as end:
        code = end.code
        if code is not None and not isinstance(code, int):
            print(code, file=sys.stderr)
            code = 1
    except BaseException:
        traceback.print_exc()
        code = 1

    # A script may have laid a stream of its own over the output: that one is emptied first.
    for stream in (sys.stdout, sys.stderr, *own):
        if not stream.closed:
            stream.flush()
    folder, environment, sys.path[:], sys.dont_write_bytecode, modules = before
    os.chdir(folder)
    os.environ.clear()
    os.environ.update(environment)

    # A module of Python's own stays: a compiled one that is loaded into a process again can end it.
    for name in set(sys.modules) - modules:
        if not (getattr(sys.modules[name], '__file__', None) or PYTHONS_OWN).startswith(PYTHONS_OWN):
            del sys.modules[name]
    return int(code or 0)


for line in runs:
    code = run(*base64.b64decode(line.lstrip(b'\xef\xbb\xbf')).decode('utf-8').split('\0'))
    said.seek(0)
    answers.write(b'%d %s\n' % (code, base64.b64encode(said.read())))
    answers.flush()
    said.seek(0)
    said.truncate()
";

        private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("python-driver");
        private Process? _python;

        private Process Begin()
        {
            string driver = _scratch.File("driver.py");
            File.WriteAllText(driver, Driver, new UTF8Encoding(false));
            return Process.Start(new ProcessStartInfo("python", "-I \"" + driver + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            })!;
        }

        /// <summary>
        /// Runs a script, named from the repository's root or with its whole path: how it ended, and
        /// everything it said, as <see cref="DevToolsTests.Python"/> gives them for a start of its own.
        /// </summary>
        internal (int ExitCode, string Output) Run(string workingDirectory, string script, params string[] arguments)
        {
            string path = Path.IsPathRooted(script) ? script : RepositoryTree.FullPath(RepositoryTree.Root, script);
            string run = string.Join("\0", new[] { workingDirectory, path }.Concat(arguments));

            // The bytes themselves: .NET may put a byte order mark before the first of them, and the driver passes over it.
            byte[] line = Encoding.ASCII.GetBytes(Convert.ToBase64String(Encoding.UTF8.GetBytes(run)) + "\n");
            Process python = _python ??= Begin();
            string? answer;
            using (new Timer(_ => End(python), null, LimitMilliseconds, Timeout.Infinite))
            {
                python.StandardInput.BaseStream.Write(line, 0, line.Length);
                python.StandardInput.BaseStream.Flush();
                answer = python.StandardOutput.ReadLine();
            }

            if (answer == null)
            {
                _python = null;
                Assert.Fail($"{script} gave no answer. It ended Python itself, or it was ended after {LimitMilliseconds / 1000} seconds. {WhatWasLeft(python)}");
            }

            string[] parts = answer!.Split(' ');
            return (int.Parse(parts[0], CultureInfo.InvariantCulture), Lines(Convert.FromBase64String(parts[1])));
        }

        /// <summary>How a Python ended that is gone, and what it had to say: that of its last run, or its own where it came to none.</summary>
        private string WhatWasLeft(Process python)
        {
            using (python)
            {
                python.WaitForExit();
                string said = _scratch.File("said.txt");
                return $"Its exit code: {python.ExitCode}. Its output: {python.StandardError.ReadToEnd()}{(File.Exists(said) ? Lines(File.ReadAllBytes(said)) : string.Empty)}";
            }
        }

        /// <summary>What was said, read as the words of a program are, and each line ended as <see cref="OtherProcess"/> ends it.</summary>
        private static string Lines(byte[] said)
        {
            var lines = new StringBuilder();
            using (var reader = new StringReader(Console.OutputEncoding.GetString(said)))
            {
                while (reader.ReadLine() is string line)
                {
                    lines.AppendLine(line);
                }
            }

            return lines.ToString();
        }

        private static void End(Process python)
        {
            try
            {
                python.Kill();
            }
            catch (InvalidOperationException)
            {
                // It has ended by itself.
            }
        }

        /// <summary>Python ends by itself once nothing more can come in.</summary>
        public void Dispose()
        {
            if (_python != null)
            {
                using (_python)
                {
                    _python.StandardInput.Close();
                    if (!_python.WaitForExit(10000))
                    {
                        End(_python);
                        _python.WaitForExit();
                    }
                }
            }

            _scratch.Dispose();
        }
    }
}
