using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// Everything the tests say, written down as it is said (round 169). At many places a test
    /// reads only the last line, so passing tests do not prove that a player hears the same
    /// after a change of the code. The record does, for all that the tests make the mod say: their
    /// two stand-ins of the screen reader hand on every call at the moment they get it, and
    /// tools/dev/compare-speech.py holds a run before the change against a run after it.
    ///
    /// The same words can also come at another moment, with a screen and no longer on a key. A test
    /// looks at what was said between its steps, and each look stands in the record as well.
    ///
    /// A run has a record only where the variable <see cref="FolderVariable"/> names a folder for
    /// it. In any other run a stand-in has no page, and that is all it looks at.
    ///
    /// Tests run side by side and in no fixed order, the suite can run as several processes, and
    /// one test may make several stand-ins. So each process has a file of its own, and each
    /// stand-in a page in it: a number that every line of the page carries. The page begins with
    /// the class of the test that made the stand-in. So what belongs together is found, whatever
    /// ran beside it.
    ///
    /// A line is a JSON array: the number, what it is, and the text where there is one. Every sign
    /// outside plain ASCII is written by its number, so a text comes back exactly as it was.
    /// </summary>
    internal sealed class SpeechRecord : IDisposable
    {
        /// <summary>The environment variable that names the folder a run of the tests writes its record into.</summary>
        public const string FolderVariable = "BANNERLORDACCESS_SPEECH_RECORD";

        /// <summary>What stands in the record where a test looks at what a stand-in was handed.</summary>
        public const string Look = "the test looks";

        /// <summary>The record of this run, or null where no folder was named for one.</summary>
        public static readonly SpeechRecord? OfThisRun = In(Environment.GetEnvironmentVariable(FolderVariable));

        private readonly StreamWriter _file;
        private int _pages;

        private SpeechRecord(string folder)
        {
            Directory.CreateDirectory(folder);
            var file = new FileStream(
                Path.Combine(folder, "speech-" + Guid.NewGuid().ToString("N") + ".jsonl"), FileMode.CreateNew, FileAccess.Write, FileShare.Read);

            // Every line leaves the process at once: nobody tells the record that its run is over.
            _file = new StreamWriter(file, new UTF8Encoding(false)) { AutoFlush = true };
        }

        /// <summary>A record of its own in a folder, which is made where it is missing. Null where no folder is named.</summary>
        public static SpeechRecord? In(string? folder)
        {
            if (string.IsNullOrEmpty(folder))
            {
                return null;
            }

            if (!Path.IsPathRooted(folder))
            {
                throw new ArgumentException(
                    $"{FolderVariable} has to name its folder from the drive on. The tests run in a folder of their own, and a record named from there would lie where nobody looks for it.");
            }

            return new SpeechRecord(folder!);
        }

        /// <summary>The page of a stand-in that is being made.</summary>
        public Page PageFor(Type standIn) => new Page(this, standIn);

        public void Dispose() => _file.Dispose();

        /// <summary>One line. Whoever writes it holds the file.</summary>
        private void Write(int page, string what, params string?[] texts)
        {
            _file.Write("[" + page + "," + Quoted(what) + string.Concat(texts.Select(text => "," + Quoted(text))) + "]\n");
        }

        private static string Quoted(string? text)
        {
            if (text == null)
            {
                return "null";
            }

            var quoted = new StringBuilder("\"", text.Length + 2);
            foreach (char sign in text)
            {
                if (sign == '"' || sign == '\\')
                {
                    quoted.Append('\\').Append(sign);
                }
                else if (sign < ' ' || sign > '~')
                {
                    quoted.Append("\\u").Append(((int)sign).ToString("x4"));
                }
                else
                {
                    quoted.Append(sign);
                }
            }

            return quoted.Append('"').ToString();
        }

        /// <summary>What one stand-in is handed, from its making on.</summary>
        internal sealed class Page
        {
            private readonly SpeechRecord _record;
            private readonly Type _standIn;
            private readonly int _number;
            private bool _testIsNamed;

            public Page(SpeechRecord record, Type standIn)
            {
                _record = record;
                _standIn = standIn;

                // One that is made outside the tests counts for itself.
                Type maker = OutermostOfTheTests()?.DeclaringType ?? standIn;
                lock (record._file)
                {
                    _number = ++record._pages;
                    record.Write(_number, "made", TopLevel(maker).FullName);
                }
            }

            /// <summary>
            /// One call, with its text where it has one. In front of the first that comes from a test
            /// goes that test's name: it is compared with nothing, and leads to where a difference is.
            /// </summary>
            public void Write(string call, params string?[] text)
            {
                lock (_record._file)
                {
                    if (!_testIsNamed && OutermostOfTheTests() is MethodInfo test)
                    {
                        _testIsNamed = true;
                        _record.Write(_number, "test", test.Name);
                    }

                    _record.Write(_number, call, text);
                }
            }

            /// <summary>
            /// The outermost method on this thread that is the tests' own. The runner calls the
            /// constructor of a test's class and then the test, and nothing else of theirs. The
            /// stand-in's own methods and the record's do not count: on a thread that a part of the
            /// mod runs, there are no others.
            /// </summary>
            private MethodBase? OutermostOfTheTests() => new StackTrace().GetFrames()
                .Select(frame => frame.GetMethod())
                .LastOrDefault(method => method?.DeclaringType != null
                    && method.DeclaringType.Assembly == _standIn.Assembly
                    && TopLevel(method.DeclaringType) != _standIn
                    && TopLevel(method.DeclaringType) != typeof(SpeechRecord));

            /// <summary>A class that stands inside another, or one that the compiler makes for a lambda, counts for the one around it.</summary>
            private static Type TopLevel(Type type)
            {
                while (type.DeclaringType != null)
                {
                    type = type.DeclaringType;
                }

                return type;
            }
        }
    }
}
