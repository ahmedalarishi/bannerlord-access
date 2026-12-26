using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The programs that this run of the tests has started, those too that a script started (round
    /// 171). The test program puts itself into a job, one of Windows' own groups of programs, before
    /// the first test. Every program that is started from inside a job belongs to it, and Windows
    /// tells of each one as it begins. So no test can start one past the count.
    /// </summary>
    internal static class ProgramsOfARun
    {
        /// <summary>The test program, where it is the one that started another.</summary>
        internal const string TheTests = "the tests";

        /// <summary>A program that was gone before anybody could look at it.</summary>
        internal const string Unknown = "unknown";

        // Windows' own numbers, as its documents have them.
        private const int PortOfAJob = 7;
        private const int ProgramBegins = 6;
        private const int LimitedQuestions = 0x1000;
        private const int WindowsOwnForm = 1;

        /// <summary>A word of this class to its own listener. Windows has none of this number.</summary>
        private const int Question = 1000;

        private static readonly List<StartedProgram> Told = new List<StartedProgram>();
        private static readonly AutoResetEvent Heard = new AutoResetEvent(false);
        private static IntPtr _port;
        private static string _whyNoCount = "nobody began to count them";

        /// <summary>
        /// Begins the count, before the first test. The job sets no limit on anything, and it ends
        /// nothing. It never throws: where there is no count, only the tests that ask for it fail,
        /// and they say why.
        /// </summary>
        public static void Begin()
        {
            try
            {
                IntPtr port = CreateIoCompletionPort(new IntPtr(-1), IntPtr.Zero, IntPtr.Zero, 1);
                var tellsTo = new JobsPort { Port = port };
                IntPtr job = port == IntPtr.Zero ? port : CreateJobObject(IntPtr.Zero, null);
                if (job == IntPtr.Zero
                    || !SetInformationJobObject(job, PortOfAJob, ref tellsTo, Marshal.SizeOf(tellsTo))
                    || !AssignProcessToJobObject(job, GetCurrentProcess()))
                {
                    throw new Win32Exception();
                }

                _whyNoCount = "nobody listens any more to what Windows tells of them";
                new Thread(() => Listen(port)) { IsBackground = true, Priority = ThreadPriority.AboveNormal }.Start();
                _port = port;
            }
            catch (Exception failure)
            {
                _whyNoCount = failure.ToString();
            }
        }

        /// <summary>Every program that was started until now, ended or not, in the order of their starts.</summary>
        public static IReadOnlyList<StartedProgram> UntilNow()
        {
            // What Windows told before stands before this question in the same line, so once the
            // question is heard, all of that has been heard too.
            if (_port == IntPtr.Zero || !PostQueuedCompletionStatus(_port, Question, IntPtr.Zero, IntPtr.Zero) || !Heard.WaitOne(TimeSpan.FromSeconds(30)))
            {
                throw new InvalidOperationException("The programs of this run were not counted: " + _whyNoCount);
            }

            lock (Told)
            {
                return Told.ToArray();
            }
        }

        private static void Listen(IntPtr port)
        {
            try
            {
                int own = GetCurrentProcessId();
                var names = new Dictionary<int, string> { [own] = TheTests };
                while (GetQueuedCompletionStatus(port, out int word, out _, out IntPtr about, Timeout.Infinite))
                {
                    if (word == Question)
                    {
                        Heard.Set();
                    }
                    else if (word == ProgramBegins && about.ToInt32() != own)
                    {
                        StartedProgram one = LookAt(about.ToInt32(), names);
                        names[about.ToInt32()] = one.Name;
                        lock (Told)
                        {
                            Told.Add(one);
                        }
                    }
                }
            }
            catch (Exception failure)
            {
                // Nothing catches it above this thread, and it would end the program in the middle of the tests.
                _whyNoCount = failure.ToString();
            }
        }

        /// <summary>
        /// Who a program is, and who of those with a name started it. A short one has often ended
        /// before anybody looks at it. The one that started it still holds it then, and of a program
        /// that is held Windows still knows the file, in its own form of the name alone.
        /// </summary>
        internal static StartedProgram LookAt(int id, IReadOnlyDictionary<int, string> names)
        {
            using (SafeProcessHandle program = OpenProcess(LimitedQuestions, false, id))
            {
                var file = new char[1024];
                int length = file.Length;
                string name = !program.IsInvalid && QueryFullProcessImageName(program, WindowsOwnForm, file, ref length)
                    ? Path.GetFileNameWithoutExtension(new string(file, 0, length)).ToLowerInvariant()
                    : Unknown;

                var basics = default(Basics);
                bool known = !program.IsInvalid && NtQueryInformationProcess(program, 0, ref basics, Marshal.SizeOf(basics), IntPtr.Zero) == 0;
                return new StartedProgram(name, known && names.TryGetValue(basics.StartedBy.ToInt32(), out string? by) ? by : Unknown);
            }
        }

        /// <summary>A program that was started, and the one that started it, each by the name of its file.</summary>
        internal readonly struct StartedProgram
        {
            public StartedProgram(string name, string by)
            {
                Name = name;
                By = by;
            }

            public string Name { get; }

            public string By { get; }

            public override string ToString() => Name + " by " + By;
        }

        /// <summary>Where a job tells what happens in it.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct JobsPort
        {
            public IntPtr Key;
            public IntPtr Port;
        }

        /// <summary>What Windows says of a program on the shortest question, in its own order.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct Basics
        {
            public IntPtr ExitStatus;
            public IntPtr Environment;
            public IntPtr Affinity;
            public IntPtr Priority;
            public IntPtr Id;
            public IntPtr StartedBy;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateIoCompletionPort(IntPtr file, IntPtr port, IntPtr key, int threads);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateJobObject(IntPtr attributes, string? name);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetInformationJobObject(IntPtr job, int kind, ref JobsPort port, int size);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetQueuedCompletionStatus(IntPtr port, out int word, out IntPtr key, out IntPtr about, int milliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool PostQueuedCompletionStatus(IntPtr port, int word, IntPtr key, IntPtr about);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern SafeProcessHandle OpenProcess(int rights, [MarshalAs(UnmanagedType.Bool)] bool inherit, int id);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "QueryFullProcessImageNameW", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryFullProcessImageName(SafeProcessHandle process, int form, [Out] char[] file, ref int length);

        [DllImport("ntdll.dll")]
        private static extern int NtQueryInformationProcess(SafeProcessHandle process, int kind, ref Basics basics, int size, IntPtr returned);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        private static extern int GetCurrentProcessId();
    }
}
