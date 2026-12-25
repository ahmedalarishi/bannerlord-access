using System;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan;
using BannerlordAccess.PrivacyScan.Core;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// The scan's program ends as its report does. Whoever starts it, a script or the hook before
    /// a push, sees nothing of a scan but its lines and how it ended.
    /// </summary>
    public sealed class ProgramTests : IDisposable
    {
        private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("scan-program");
        private readonly SmallRepository _repository;
        private readonly string _address = Sample.Address(10, 1, 2, 3);

        public ProgramTests()
        {
            _repository = new SmallRepository(Path.Combine(_scratch.Path, "repository"));
            _repository.Commit("first", ("notes.txt", "the machine at " + _address + "\n"));
        }

        public void Dispose() => _scratch.Dispose();

        /// <summary>Runs the program over the small repository: how it ended, and the last line of its report.</summary>
        private (int ExitCode, string LastLine) Scan(params string[] more)
        {
            string report = _scratch.File("report.txt");
            int exitCode = Program.Main(new[] { "--repo", _repository.Folder, "--report", report }.Concat(more).ToArray());
            return (exitCode, File.Exists(report) ? File.ReadAllLines(report).Last(line => line.Length > 0) : string.Empty);
        }

        /// <summary>An address on a network is worth a look and nothing worse, and it alone ends the scan with 1.</summary>
        [Fact]
        public void A_thing_worth_a_look_ends_the_program_with_1_until_it_is_accepted()
        {
            Assert.Equal((1, "Result: 0 secrets, 0 of this machine's names, 0 personal findings, 1 thing worth a look."), Scan());

            _repository.Write(Program.AllowFilePath, "ip-address value:" + Fingerprint.Of("ip-address", _address) + " an invented address in a test\n");

            Assert.Equal((0, "Result: nothing open."), Scan());
        }

        /// <summary>A scrub scans the copy that it made, and ends as that scan does.</summary>
        [Fact]
        public void A_scrub_ends_with_1_where_its_copy_still_holds_a_thing_worth_a_look()
        {
            string plan = _scratch.File("plan.txt");
            File.WriteAllText(plan, "find: the machine\nwith: a machine\n");

            Assert.Equal(1, Program.Main(new[] { "scrub", "--repo", _repository.Folder, "--into", _scratch.File("copy"), "--plan", plan }));
        }

        /// <summary>No option lets a class of findings pass: a scan has one meaning wherever it runs.</summary>
        [Fact]
        public void The_program_takes_no_word_on_which_class_counts()
        {
            Assert.Equal((2, string.Empty), Scan("--fail-on", "personal"));
        }
    }
}
