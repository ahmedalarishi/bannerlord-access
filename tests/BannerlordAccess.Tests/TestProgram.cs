using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using BannerlordAccess.Tests.Repository;

namespace System.Runtime.CompilerServices
{
    /// <summary>
    /// The mark by which the compiler knows a method that runs before all other code of its
    /// library. The framework that the tests are built for does not bring it.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    internal sealed class ModuleInitializerAttribute : Attribute
    {
    }
}

namespace BannerlordAccess.Tests
{
    /// <summary>
    /// The program that runs the tests, set up before the first of them. The tests have no domain
    /// of their own there, as the settings file asks. So the folder that AppContext.BaseDirectory
    /// names would be the one of that program, which lies with the .NET SDK. Here it becomes the
    /// tests' own folder, where the sound library and the game's reference assemblies lie beside
    /// them. Here too the tests and their scripts are told where git itself lies, and the count of
    /// the programs that they start begins.
    ///
    /// Two tests load this library in a PowerShell of their own, one of them with little beside it.
    /// Such a program stays as it is. That the set up was made in this run is held in TestRunTests.
    /// </summary>
    internal static class TestProgram
    {
        /// <summary>
        /// Each class that runs holds a thread of the pool, and a program that it starts needs two
        /// more, which read what the program writes. As many classes run at once as there are
        /// processors.
        /// </summary>
        internal static readonly int ThreadsAtHand = 3 * Environment.ProcessorCount;

        [ModuleInitializer]
        internal static void Begin()
        {
            // xUnit's library that runs tests is loaded wherever tests are run, and nowhere else.
            if (AppDomain.CurrentDomain.GetAssemblies().Any(library => library.GetName().Name.StartsWith("xunit.execution.", StringComparison.Ordinal)))
            {
                SetUp();
            }
        }

        private static void SetUp()
        {
            ProgramsOfARun.Begin();
            Environment.SetEnvironmentVariable("PATH", GitItself.InFrontOf(Environment.GetEnvironmentVariable("PATH") ?? string.Empty, File.Exists));

            // By itself the pool has one thread for each processor at hand and adds more slowly.
            ThreadPool.GetMinThreads(out _, out int ports);
            ThreadPool.SetMinThreads(ThreadsAtHand, ports);

            if (AppDomain.CurrentDomain.IsDefaultAppDomain())
            {
                AppDomain.CurrentDomain.SetData(
                    "APP_CONTEXT_BASE_DIRECTORY", Path.GetDirectoryName(typeof(TestProgram).Assembly.Location) + Path.DirectorySeparatorChar);
            }
        }
    }
}
