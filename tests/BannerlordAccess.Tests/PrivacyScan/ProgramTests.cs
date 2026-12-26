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

        /// <summary>A scrub scans the copy that it made, and ends as that scan does.</summary>
        [Fact]
        public void A_scrub_ends_with_1_where_its_copy_still_holds_a_thing_worth_a_look()
        {
            string plan = _scratch.File("plan.txt");
            File.WriteAllText(plan, "find: the machine\nwith: a machine\n");

            Assert.Equal(1, Program.Main(new[] { "scrub", "--repo", _repository.Folder, "--into", _scratch.File("copy"), "--plan", plan }));
        }

        /// <summary>No option lets a class of findings pass: a scan has one meaning wherever it runs. This repository's own scan ends with 1.</summary>
        [Fact]
        public void The_program_takes_no_word_on_which_class_counts()
        {
            Assert.Equal(2, Program.Main(new[] { "--repo", _repository.Folder, "--fail-on", "personal" }));
        }
    }
}
