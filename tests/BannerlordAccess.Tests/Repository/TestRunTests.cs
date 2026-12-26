using System;
using System.IO;
using System.Linq;
using System.Runtime;
using System.Threading;
using System.Xml.Linq;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// How the tests are run is a file of the repository, <c>tests.runsettings</c> beside the
    /// test project (rounds 169 and 171). It makes a whole run about a third shorter, and no other
    /// test would notice if it stopped being taken up: only the time would come back. So the file
    /// is held, that the project names it, and that this very run has what it asks for.
    /// </summary>
    public sealed class TestRunTests
    {
        /// <summary>The variable that chooses the collector of memory, by the name that works for this test program.</summary>
        private const string Switch = "COMPlus_BuildFlavor";

        /// <summary>Its value for the collector that is made for many threads.</summary>
        private const string ForManyThreads = "svr";

        private const string SettingsFile = "tests.runsettings";

        private static readonly string Root = RepositoryTree.Root;

        private static readonly string Project = Path.Combine(Root, "tests", "BannerlordAccess.Tests");

        [Fact]
        public void The_test_project_names_the_settings_file()
        {
            XDocument project = XDocument.Load(Path.Combine(Project, "BannerlordAccess.Tests.csproj"));

            string named = Assert.Single(project.Descendants("RunSettingsFilePath")).Value;

            Assert.Equal(@"$(MSBuildProjectDirectory)\" + SettingsFile, named);
            Assert.True(File.Exists(Path.Combine(Project, SettingsFile)), SettingsFile + " is not beside the test project.");
        }

        [Fact]
        public void The_settings_file_asks_for_all_that_keeps_a_run_short()
        {
            XElement settings = XDocument.Load(Path.Combine(Project, SettingsFile)).Root!;

            XElement variables = Assert.Single(settings.Elements("RunConfiguration").Elements("EnvironmentVariables"));
            Assert.Equal(new[] { Switch + "=" + ForManyThreads }, variables.Elements().Select(variable => variable.Name.LocalName + "=" + variable.Value));
            Assert.Equal(
                new[] { "AppDomain=denied", "PreEnumerateTheories=false" },
                Assert.Single(settings.Elements("xUnit")).Elements().Select(setting => setting.Name.LocalName + "=" + setting.Value));
        }

        /// <summary>
        /// The run itself is asked here too. In the domain of the program that runs the tests, the
        /// folder beside them is named by TestProgram.
        /// </summary>
        [Fact]
        public void This_run_has_no_domain_of_its_own_and_finds_the_files_beside_the_tests()
        {
            Assert.True(AppDomain.CurrentDomain.IsDefaultAppDomain(), "The tests of this run have a domain of their own: " + AppDomain.CurrentDomain.FriendlyName);
            Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, typeof(TestRunTests).Assembly.GetName().Name + ".dll")), AppContext.BaseDirectory);
        }

        /// <summary>Without them a program that a test starts has ended long before anybody reads what it wrote.</summary>
        [Fact]
        public void This_run_has_threads_at_hand_for_what_the_started_programs_write()
        {
            ThreadPool.GetMinThreads(out int atHand, out _);

            Assert.Equal(TestProgram.ThreadsAtHand, atHand);
        }

        /// <summary>The domain names the folder of the program that runs the tests, and so does the library that this program began with. Nothing of the tests lies there.</summary>
        [Fact]
        public void No_test_asks_the_domain_for_the_folder_beside_it()
        {
            string[] asked = { "CurrentDomain." + "BaseDirectory", "SetupInformation." + "ApplicationBase", "GetEntry" + "Assembly" };

            Assert.DoesNotContain(
                RepositoryTree.Files(Root, ".cs").Where(name => name.StartsWith("tests/", StringComparison.Ordinal)),
                name => asked.Any(File.ReadAllText(RepositoryTree.FullPath(Root, name)).Contains));
        }

        /// <summary>
        /// The run itself is asked. A run that did not take the file up passes every other test
        /// and is only slower, and so does a run in which the switch has stopped working.
        /// </summary>
        [Fact]
        public void This_run_took_the_settings_file_up_and_has_the_collector_it_asks_for()
        {
            Problems.AssertNone(new[] { WhatIsWrong(Environment.GetEnvironmentVariable(Switch), Environment.ProcessorCount, GCSettings.IsServerGC) });
        }

        [Fact]
        public void A_run_with_the_switch_and_the_collector_for_many_threads_is_as_it_should_be()
        {
            Assert.Null(WhatIsWrong(ForManyThreads, processors: 16, collectsForManyThreads: true));
        }

        /// <summary>
        /// A machine with one processor has the collector for one thread whatever is asked, by the
        /// documents of the runtime's makers, and that is no fault. It could not be tried: a test
        /// program that was held to one processor of several kept the collector for many threads.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void A_run_on_one_processor_is_as_it_should_be_with_either_collector(bool collectsForManyThreads)
        {
            Assert.Null(WhatIsWrong(ForManyThreads, processors: 1, collectsForManyThreads));
        }

        [Theory]
        [InlineData(null, "is not set")]
        [InlineData("wks", "is set to \"wks\"")]
        public void A_run_that_the_switch_did_not_reach_did_not_take_the_settings_file_up(string? arrived, string saysSo)
        {
            foreach (bool collectsForManyThreads in new[] { true, false })
            {
                Assert.Equal(
                    "This run did not take up tests/BannerlordAccess.Tests/tests.runsettings: the variable COMPlus_BuildFlavor " + saysSo
                    + ", where the file sets it to \"svr\". A plain \"dotnet test\" takes the file up, because the test project names it."
                    + " A run that is started another way has to be given the file.",
                    WhatIsWrong(arrived, processors: 16, collectsForManyThreads));
            }
        }

        [Theory]
        [InlineData(2)]
        [InlineData(16)]
        public void A_run_that_the_switch_reached_and_that_has_the_other_collector_all_the_same_is_found(int processors)
        {
            Assert.Equal(
                "The variable COMPlus_BuildFlavor reached this run as \"svr\", and on " + processors + " processors the run still collects"
                + " memory with the collector for one thread. The switch has stopped working for the test program:"
                + " tests/BannerlordAccess.Tests/tests.runsettings says what it is, and what else was tried.",
                WhatIsWrong(ForManyThreads, processors, collectsForManyThreads: false));
        }

        /// <summary>What is wrong with a run, in words, or null where it is as the settings file asks.</summary>
        /// <param name="arrived">The switch's value in the test program, or null where it is not set.</param>
        /// <param name="processors">How many processors the machine has.</param>
        /// <param name="collectsForManyThreads">Whether the runtime collects memory with the collector for many threads.</param>
        internal static string? WhatIsWrong(string? arrived, int processors, bool collectsForManyThreads)
        {
            const string file = "tests/BannerlordAccess.Tests/" + SettingsFile;
            if (arrived != ForManyThreads)
            {
                return "This run did not take up " + file + ": the variable " + Switch + " "
                    + (arrived == null ? "is not set" : "is set to \"" + arrived + "\"")
                    + ", where the file sets it to \"" + ForManyThreads + "\". A plain \"dotnet test\" takes the file up, because the test project names it."
                    + " A run that is started another way has to be given the file.";
            }

            if (processors > 1 && !collectsForManyThreads)
            {
                return "The variable " + Switch + " reached this run as \"" + ForManyThreads + "\", and on " + processors + " processors the run still collects"
                    + " memory with the collector for one thread. The switch has stopped working for the test program: "
                    + file + " says what it is, and what else was tried.";
            }

            return null;
        }
    }
}
