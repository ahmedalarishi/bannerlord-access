using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What a release carries that was made by others, held against what the notices say
    /// (round 104). A library must not ride along without its license being named, and
    /// the notices must not go on naming a file that is gone.
    ///
    /// Round 104 took the System Access client out: the bundled file was an old build
    /// without any license text. The speech libraries carried since then are Tolk and the
    /// NVDA controller client.
    /// </summary>
    public class BundledLibrariesTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static readonly string Notices = File.ReadAllText(Path.Combine(Root, "THIRD-PARTY-NOTICES.md"));

        /// <summary>Every library file under libs: what the deploy and package scripts copy beside the mod.</summary>
        private static IEnumerable<string> Carried()
        {
            return Directory.GetDirectories(Path.Combine(Root, "libs"))
                .Select(folder => Path.Combine(folder, "x64"))
                .Where(Directory.Exists)
                .SelectMany(folder => Directory.GetFiles(folder, "*.dll"))
                .Select(Path.GetFileName);
        }

        [Fact]
        public void The_speech_libraries_carried_are_Tolk_and_the_NVDA_client()
        {
            string[] files = Directory.GetFiles(Path.Combine(Root, "libs", "tolk", "x64")).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal).ToArray();

            Assert.Equal(new[] { "Tolk.dll", "nvdaControllerClient64.dll" }, files);
        }

        [Fact]
        public void Every_library_a_release_carries_is_named_in_the_notices()
        {
            List<string> carried = Carried().ToList();

            Assert.NotEmpty(carried);
            foreach (string file in carried)
            {
                Assert.True(Notices.Contains(@"bin\Win64_Shipping_Client\" + file), $"{file} is carried and THIRD-PARTY-NOTICES.md does not name it");
            }
        }

        [Fact]
        public void The_notices_name_no_carried_file_that_is_gone()
        {
            var carried = new HashSet<string>(Carried(), StringComparer.OrdinalIgnoreCase);
            MatchCollection named = Regex.Matches(Notices, @"File: `bin\\Win64_Shipping_Client\\(?<file>[A-Za-z0-9_.]+\.dll)`");

            Assert.NotEmpty(named);
            foreach (Match match in named)
            {
                Assert.True(carried.Contains(match.Groups["file"].Value), $"THIRD-PARTY-NOTICES.md names {match.Groups["file"].Value}, which no release carries");
            }
        }
    }
}
