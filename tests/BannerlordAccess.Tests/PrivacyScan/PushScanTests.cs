using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan;
using BannerlordAccess.PrivacyScan.Core;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// The scan before a push reads what the push sends, and only that (rounds 115 and 171): all
    /// that stands behind the branches and tags that are pushed and that the remote does not have,
    /// by the remote's own answer. What this folder remembers of a remote counts for nothing: a
    /// push can go to another one, or to another one of the same name. The working folder and the
    /// local git settings are never sent. So the scan takes seconds, and a push can wait for it.
    /// </summary>
    public sealed class PushScanTests : IClassFixture<PushScanTests.Pushes>
    {
        private const string Main = "refs/heads/main";

        private static readonly string None = new string('0', 40);
        private static readonly string NotHere = new string('1', 40);

        private readonly Pushes _made;

        public PushScanTests(Pushes made)
        {
            _made = made;
        }

        /// <summary>
        /// One repository for the whole class, and no test changes it. Its first commit is at the
        /// remote "origin", on the branch "main", and this folder remembers that. A second commit
        /// is there under a name that is no branch's and no tag's, as GitHub keeps them for a pull
        /// request, and a tag is not there. A merge of the two stands on no branch: it gives a file
        /// of the first one another name, and its head holds the words of a signed tag that came in
        /// with it. Two things hold in this folder alone: git shows the first commit in the place
        /// of the second one, and says nothing of what a merge changes.
        /// </summary>
        public sealed class Pushes : IDisposable
        {
            private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("scan-push");
            private readonly SmallRepository _repository;
            private readonly Dictionary<string, ScanReport> _scanned = new Dictionary<string, ScanReport>();

            public Pushes()
            {
                string pushed = "write to " + PushedAddress + "\n";
                string sent = "write to " + SentAddress + "\n";
                _repository = new SmallRepository(Path.Combine(_scratch.Path, "repository"));
                _repository.Commit("first", ("a.txt", pushed));
                First = _repository.Id("HEAD")!;
                _repository.Git.Run("tag", "-a", "v1", "-m", "released by " + TagAddress);
                _repository.Commit("second, ask " + MessageAddress, ("b.txt", sent));
                Second = _repository.Id("HEAD")!;

                // The words of the tag stand in the merge's head as git itself puts them there. It was asked, in round 171.
                Merge = _repository.Aside(
                    "both come together",
                    new[] { First, Second },
                    new[]
                    {
                        "mergetag object " + Second + "\n type commit\n tag signed\n tagger Scratch Dev <" + MakerAddress + "> 1767268800 +0000\n \n"
                            + " For the merge, ask " + WordsAddress + "\n -----BEGIN PGP SIGNATURE-----\n \n iQEz\n -----END PGP SIGNATURE-----",
                    },
                    (".env", pushed),
                    ("b.txt", sent));

                Origin = Remote("origin.git");
                _repository.Bring(Origin, "origin", ("refs/heads/main", First), ("refs/pull/1/head", Second));
                Empty = Remote("empty.git");

                _repository.Stand("refs/replace/" + Second, First);
                _repository.Set("[log]\n\tdiffMerges = off\n");

                // In the folder and never committed: a push does not send it.
                _repository.Write("c.txt", "write to " + FolderAddress + "\n");
                _repository.Write(Program.AllowFilePath, "email value:" + Fingerprint.Of("email", MessageAddress) + " an invented address in a test\n");
            }

            public string PushedAddress { get; } = Sample.Mail("pushed", "mailbox.io");

            public string SentAddress { get; } = Sample.Mail("sent", "mailbox.io");

            public string MessageAddress { get; } = Sample.Mail("message", "mailbox.io");

            public string TagAddress { get; } = Sample.Mail("tag", "mailbox.io");

            public string WordsAddress { get; } = Sample.Mail("words", "mailbox.io");

            public string MakerAddress { get; } = Sample.Mail("maker", "mailbox.io");

            public string FolderAddress { get; } = Sample.Mail("folder", "mailbox.io");

            public string First { get; }

            public string Second { get; }

            public string Merge { get; }

            public string Tag => _repository.Id("refs/tags/v1")!;

            /// <summary>The remote whose only branch has the first commit.</summary>
            public string Origin { get; }

            /// <summary>A remote that has nothing yet.</summary>
            public string Empty { get; }

            /// <summary>An address at which there is no repository.</summary>
            public string Nowhere => Path.Combine(_scratch.Path, "nowhere.git");

            public string Folder => _repository.Folder;

            public string File(string name) => _scratch.File(name);

            public void Dispose() => _scratch.Dispose();

            /// <summary>What the scan says of a push, or of the whole repository where none is told. Each is scanned once, whoever asks.</summary>
            internal ScanReport Scan(string? told)
            {
                string key = told ?? string.Empty;
                if (!_scanned.TryGetValue(key, out ScanReport? report))
                {
                    report = new RepositoryScan(new ScanOptions { RepositoryRoot = Folder, Push = told == null ? null : Push.Parse(told) }).Run();
                    _scanned.Add(key, report);
                }

                return report;
            }

            private string Remote(string name) => SmallRepository.Remote(Path.Combine(_scratch.Path, name));
        }

        /// <summary>A push as git tells it to the hook: a line says what is sent, where to, and what the remote has there.</summary>
        private static string Told(string remote, string address, params (string Sent, string To, string There)[] lines)
        {
            return remote + "\n" + address + "\n" + string.Concat(lines.Select(line => "HEAD " + line.Sent + " " + line.To + " " + line.There + "\n"));
        }

        /// <summary>A branch is deleted at the remote, and nothing is sent.</summary>
        private string PushOfNothing() => Told("origin", _made.Origin, (None, Main, _made.First));

        /// <summary>The first push into a remote that has nothing.</summary>
        private ScanReport FirstPush() => _made.Scan(Told("origin", _made.Empty, (_made.Second, Main, None)));

        /// <summary>A push to an address that does not answer, of a branch that is new there and of one that somebody else has pushed to.</summary>
        private ScanReport PushIntoSilence() => _made.Scan(Told("origin", _made.Nowhere, (_made.Second, "refs/heads/topic", None), (_made.Second, Main, NotHere)));

        /// <summary>The merge, pushed to a branch that has all the rest.</summary>
        private ScanReport PushOfTheMerge() => _made.Scan(Told("origin", _made.Origin, (_made.Merge, Main, _made.Second)));

        /// <summary>How the program ends that the hook starts: it takes the push from a file.</summary>
        private int Ends(string told, params string[] more)
        {
            string file = _made.File("told.txt");
            File.WriteAllText(file, told);
            return Program.Main(new[] { "--repo", _made.Folder, "--push", file }.Concat(more).ToArray());
        }

        private static string[] Addresses(ScanReport report)
        {
            return report.Findings.Where(finding => finding.Rule.Id == "email").Select(finding => finding.Value).OrderBy(value => value, StringComparer.Ordinal).ToArray();
        }

        private static string Said(ScanReport report) => report.Render(showValues: true, details: true);

        /// <summary>
        /// The program takes the push from the file that the hook writes, and what is accepted from
        /// the repository's own list. The address in the message is on that list. It ends as its
        /// report does, and in the same place as a scrub, whose copy is scanned.
        /// </summary>
        [Fact]
        public void A_branch_that_the_remote_has_is_read_for_what_it_lacks()
        {
            string report = _made.File("report.txt");

            Assert.Equal(1, Ends(Told("origin", _made.Origin, (_made.Second, Main, _made.First)), "--report", report));

            string said = File.ReadAllText(report);
            Assert.Contains("- 1 file version and 1 commit that the push to origin sends, with their messages and signatures.", said);
            Assert.DoesNotContain("in the working folder", said);
            Assert.DoesNotContain("local git settings", said);
            Assert.Contains(_made.SentAddress, said);
            Assert.Contains("Accepted earlier (" + Program.AllowFilePath + "): 1 finding.", said);
            Assert.EndsWith("Result: 0 secrets, 0 of this machine's names, 1 personal finding, 0 things worth a look.", said.TrimEnd());
        }

        [Fact]
        public void The_whole_scan_still_finds_everything()
        {
            Assert.Equal(
                new[] { _made.FolderAddress, _made.MessageAddress, _made.PushedAddress, _made.SentAddress, _made.TagAddress }, Addresses(_made.Scan(null)));
        }

        /// <summary>
        /// A first push into another remote sends the whole history, though the remote of before has
        /// it all. The other one has taken over the first one's name here, and the remembered branch
        /// beside it still tells of the first.
        /// </summary>
        [Fact]
        public void What_this_folder_remembers_of_a_remote_counts_for_nothing()
        {
            ScanReport report = FirstPush();

            Assert.Equal(new[] { _made.MessageAddress, _made.PushedAddress, _made.SentAddress }, Addresses(report));
            Assert.Contains("- 2 file versions and 2 commits that the push to origin sends", Said(report));
            Assert.DoesNotContain("Note: A branch or tag is new", Said(report));
        }

        /// <summary>
        /// Git has no answer of the remote's for what is new there, so the remote itself is asked. A
        /// tag is read with its own message, also where the remote has its commit.
        /// </summary>
        [Fact]
        public void A_branch_or_a_tag_that_is_new_there_is_read_for_what_no_branch_and_no_tag_there_has()
        {
            ScanReport report = _made.Scan(Told("origin", _made.Origin, (_made.Second, "refs/heads/topic", None), (_made.Tag, "refs/tags/v1", None)));

            Assert.Equal(new[] { _made.MessageAddress, _made.SentAddress, _made.TagAddress }, Addresses(report));
        }

        [Fact]
        public void Where_the_remote_does_not_answer_all_that_is_pushed_is_read_and_the_report_says_so()
        {
            Assert.Equal(new[] { _made.MessageAddress, _made.PushedAddress, _made.SentAddress }, Addresses(PushIntoSilence()));
            Assert.Contains("Note: A branch or tag is new at the remote, and the remote did not say what it has.", Said(PushIntoSilence()));
        }

        /// <summary>
        /// Somebody else pushed there: what this folder does not have, it cannot leave out. The push
        /// has a second branch, for which everything is read in any case. So this holds that nothing
        /// is missed and nothing fails, and not the exact list for such a branch alone.
        /// </summary>
        [Fact]
        public void A_commit_of_the_remotes_that_is_not_here_makes_the_scan_read_more_and_never_less()
        {
            Assert.Contains(_made.PushedAddress, Addresses(PushIntoSilence()));
            Assert.Empty(PushIntoSilence().Problems);
        }

        [Fact]
        public void What_is_sent_has_to_be_here()
        {
            string told = Told("origin", _made.Origin, (NotHere, Main, _made.First));

            Assert.Contains("bad object", Assert.Throws<GitException>(() => _made.Scan(told)).Message);
        }

        [Fact]
        public void A_push_that_deletes_a_branch_or_has_nothing_new_sends_nothing_to_read()
        {
            foreach (string told in new[] { Told("origin", _made.Origin), PushOfNothing() })
            {
                ScanReport report = _made.Scan(told);

                Assert.Empty(report.Findings);
                Assert.Contains("- 0 file versions and 0 commits that the push to origin sends", Said(report));
                Assert.Equal(0, report.ExitCode);
            }
        }

        /// <summary>
        /// A file that gets another name sends that name and nothing of its content, which the
        /// remote has. Here a merge gives it, whose commit is on no branch. How git shows a merge is
        /// a setting of git's, and no value of it may hide the name.
        /// </summary>
        [Fact]
        public void A_files_new_name_is_looked_at_also_where_its_content_is_not_new()
        {
            ScanReport report = PushOfTheMerge();

            Finding only = Assert.Single(report.Findings, finding => finding.Rule.Id == "key-file");
            Assert.Equal(".env", only.Value);
            Assert.Equal(GitRepository.Short(_made.Merge), Assert.Single(only.Occurrences).Commit);
            Assert.Contains("- 0 file versions and 1 commit that the push to origin sends", Said(report));
        }

        /// <summary>
        /// A commit can carry more than its message and its signatures: where a signed tag is
        /// merged, git writes the tag's own words and who made it into the head of the merge.
        /// </summary>
        [Fact]
        public void What_a_merged_tag_leaves_in_the_head_of_a_commit_is_read()
        {
            Assert.Equal(new[] { _made.MakerAddress, _made.WordsAddress }, Addresses(PushOfTheMerge()));
        }

        /// <summary>
        /// Git can be told to show one object in the place of another, in this folder alone. A push
        /// sends the object that was replaced, so that is the one to read, here and in the whole scan.
        /// </summary>
        [Fact]
        public void What_another_object_stands_in_for_here_is_read_as_it_is_sent()
        {
            Assert.Contains(_made.SentAddress, Addresses(FirstPush()));
            Assert.Contains(_made.SentAddress, Addresses(_made.Scan(null)));
        }

        /// <summary>
        /// A push that sends nothing is clean. One that cannot be told examined nothing, and that is
        /// never to be read as clean.
        /// </summary>
        [Fact]
        public void The_program_does_not_end_well_where_nobody_tells_it_of_the_push()
        {
            Assert.Equal(0, Ends(PushOfNothing()));
            Assert.Equal(2, Ends(string.Empty));
            Assert.Equal(2, Program.Main(new[] { "--repo", _made.Folder, "--push", _made.File("none.txt") }));
        }

        /// <summary>
        /// No option lets a class of findings pass: a scan has one meaning wherever it runs. Without
        /// that option the scan of this push ends with 0.
        /// </summary>
        [Fact]
        public void The_program_takes_no_word_on_which_class_counts()
        {
            Assert.Equal(2, Ends(PushOfNothing(), "--fail-on", "personal"));
        }
    }
}
