using System;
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

        private readonly Pushes _made;

        public PushScanTests(Pushes made)
        {
            _made = made;
        }

        /// <summary>
        /// One repository for the whole class, and no test changes it. Its first commit is at the
        /// remote "origin", on the branch "main". A second commit is there under a name that is no
        /// branch's and no tag's, as GitHub keeps them for a pull request, and a tag is not there.
        /// One more commit stands on no branch: it gives a file of the first one another name.
        /// </summary>
        public sealed class Pushes : IDisposable
        {
            private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("scan-push");
            private readonly SmallRepository _repository;

            public Pushes()
            {
                _repository = new SmallRepository(Path.Combine(_scratch.Path, "repository"));
                First = Commit("first", ("a.txt", "write to " + PushedAddress + "\n"));
                Origin = Remote("origin.git");
                Git.Run("remote", "add", "origin", Origin);
                Git.Run("push", "-q", "origin", "main");
                Git.Run("tag", "-a", "v1", "-m", "released by " + TagAddress);
                Tag = Id("v1");
                Second = Commit("second, ask " + MessageAddress, ("b.txt", "write to " + SentAddress + "\n"));
                Git.Run("push", "-q", "origin", "main:refs/pull/1/head");

                Git.Run("checkout", "-q", "--detach");
                Git.Run("mv", "a.txt", ".env");
                Renamed = Commit("a file gets another name");
                Git.Run("checkout", "-q", "main");

                Empty = Remote("empty.git");

                // In the folder and never committed: a push does not send it.
                _repository.Write("c.txt", "write to " + FolderAddress + "\n");
            }

            public string PushedAddress { get; } = Sample.Mail("pushed", "mailbox.io");

            public string SentAddress { get; } = Sample.Mail("sent", "mailbox.io");

            public string MessageAddress { get; } = Sample.Mail("message", "mailbox.io");

            public string TagAddress { get; } = Sample.Mail("tag", "mailbox.io");

            public string FolderAddress { get; } = Sample.Mail("folder", "mailbox.io");

            public string First { get; }

            public string Second { get; }

            public string Renamed { get; }

            public string Tag { get; }

            /// <summary>The remote whose only branch has the first commit.</summary>
            public string Origin { get; }

            /// <summary>A remote that has nothing yet.</summary>
            public string Empty { get; }

            /// <summary>An address at which there is no repository.</summary>
            public string Nowhere => Path.Combine(_scratch.Path, "nowhere.git");

            public string Folder => _repository.Folder;

            private GitRepository Git => _repository.Git;

            public string File(string name) => _scratch.File(name);

            public void Dispose() => _scratch.Dispose();

            private string Commit(string subject, params (string File, string? Text)[] files)
            {
                _repository.Commit(subject, files);
                return Id("HEAD");
            }

            private string Id(string name) => Git.Run("rev-parse", name).Trim();

            private string Remote(string name)
            {
                string folder = Path.Combine(_scratch.Path, name);
                Git.Run("init", "-q", "--bare", "-b", "main", folder);
                return folder;
            }
        }

        /// <summary>A push as git tells it to the hook: a line says what is sent, where to, and what the remote has there.</summary>
        private static string Told(string remote, string address, params (string Sent, string To, string There)[] lines)
        {
            return remote + "\n" + address + "\n" + string.Concat(lines.Select(line => "HEAD " + line.Sent + " " + line.To + " " + line.There + "\n"));
        }

        private ScanReport Scan(string? told)
        {
            return new RepositoryScan(new ScanOptions { RepositoryRoot = _made.Folder, Push = told == null ? null : Push.Parse(told) }).Run();
        }

        private static string[] Addresses(ScanReport report)
        {
            return report.Findings.Where(finding => finding.Rule.Id == "email").Select(finding => finding.Value).OrderBy(value => value, StringComparer.Ordinal).ToArray();
        }

        private static string Said(ScanReport report) => report.Render(showValues: true, details: true);

        [Fact]
        public void A_branch_that_the_remote_has_is_read_for_what_it_lacks()
        {
            ScanReport report = Scan(Told("origin", _made.Origin, (_made.Second, Main, _made.First)));

            Assert.Equal(new[] { _made.MessageAddress, _made.SentAddress }, Addresses(report));
            Assert.Contains("- 1 file version and 1 commit that the push to origin sends, with their messages and signatures.", Said(report));
            Assert.DoesNotContain("in the working folder", Said(report));
            Assert.DoesNotContain("local git settings", Said(report));
        }

        [Fact]
        public void The_whole_scan_still_finds_everything()
        {
            Assert.Equal(
                new[] { _made.FolderAddress, _made.MessageAddress, _made.PushedAddress, _made.SentAddress, _made.TagAddress }, Addresses(Scan(null)));
        }

        /// <summary>
        /// A first push into another remote sends the whole history, though the remote of before has
        /// it all. That also holds where the other one took over the first one's name, and the
        /// remembered branches beside it still tell of the first.
        /// </summary>
        [Theory]
        [InlineData("public")]
        [InlineData("origin")]
        public void What_this_folder_remembers_of_a_remote_counts_for_nothing(string name)
        {
            ScanReport report = Scan(Told(name, _made.Empty, (_made.Second, Main, None)));

            Assert.Equal(new[] { _made.MessageAddress, _made.PushedAddress, _made.SentAddress }, Addresses(report));
            Assert.Contains("- 2 file versions and 2 commits that the push to " + name + " sends", Said(report));
            Assert.DoesNotContain("Note: A branch or tag is new", Said(report));
        }

        /// <summary>Git has no answer of the remote's for a branch that is new there, so the remote itself is asked.</summary>
        [Fact]
        public void A_branch_that_is_new_there_is_read_for_what_no_branch_and_no_tag_there_has()
        {
            ScanReport report = Scan(Told("origin", _made.Origin, (_made.Second, "refs/heads/topic", None)));

            Assert.Equal(new[] { _made.MessageAddress, _made.SentAddress }, Addresses(report));
        }

        [Fact]
        public void Where_the_remote_does_not_answer_all_that_is_pushed_is_read_and_the_report_says_so()
        {
            ScanReport report = Scan(Told("origin", _made.Nowhere, (_made.Second, "refs/heads/topic", None)));

            Assert.Equal(new[] { _made.MessageAddress, _made.PushedAddress, _made.SentAddress }, Addresses(report));
            Assert.Contains("Note: A branch or tag is new at the remote, and the remote did not say what it has.", Said(report));
            Assert.Empty(report.Problems);
        }

        /// <summary>Somebody else pushed there: what this folder does not have, it cannot leave out.</summary>
        [Fact]
        public void A_commit_of_the_remotes_that_is_not_here_makes_the_scan_read_more_and_never_less()
        {
            ScanReport report = Scan(Told("origin", _made.Origin, (_made.Second, Main, new string('1', 40))));

            Assert.Equal(new[] { _made.MessageAddress, _made.PushedAddress, _made.SentAddress }, Addresses(report));
        }

        [Fact]
        public void What_is_sent_has_to_be_here()
        {
            string told = Told("origin", _made.Origin, (new string('1', 40), Main, _made.First));

            Assert.Contains("bad object", Assert.Throws<GitException>(() => Scan(told)).Message);
        }

        [Fact]
        public void A_push_that_deletes_a_branch_or_has_nothing_new_sends_nothing_to_read()
        {
            foreach (string told in new[] { Told("origin", _made.Origin), Told("origin", _made.Origin, (None, Main, _made.First)) })
            {
                ScanReport report = Scan(told);

                Assert.Empty(report.Findings);
                Assert.Contains("- 0 file versions and 0 commits that the push to origin sends", Said(report));
                Assert.Equal(0, report.ExitCode);
            }
        }

        [Fact]
        public void A_tag_is_read_with_its_own_message_also_where_its_commit_is_there()
        {
            ScanReport report = Scan(Told("origin", _made.Origin, (_made.Tag, "refs/tags/v1", None)));

            Assert.Equal(new[] { _made.TagAddress }, Addresses(report));
        }

        /// <summary>
        /// A file that gets another name sends that name and nothing of its content, which the
        /// remote has. The commit is on no branch, and its files' names are known all the same.
        /// </summary>
        [Fact]
        public void A_files_new_name_is_looked_at_also_where_its_content_is_not_new()
        {
            ScanReport report = Scan(Told("origin", _made.Origin, (_made.Renamed, Main, _made.Second)));

            Finding only = Assert.Single(report.Findings);
            Assert.Equal(("key-file", ".env"), (only.Rule.Id, only.Value));
            Assert.Equal(GitRepository.Short(_made.Renamed), Assert.Single(only.Occurrences).Commit);
            Assert.Contains("- 0 file versions and 1 commit that the push to origin sends", Said(report));
        }

        /// <summary>
        /// Git can be told to show one object in the place of another, in this folder alone. A push
        /// sends the object that was replaced, so that is the one to read, here and in the whole scan.
        /// </summary>
        [Theory]
        [InlineData("a file's content")]
        [InlineData("a commit")]
        [InlineData("a commit's parents")]
        public void What_another_object_stands_in_for_here_is_read_as_it_is_sent(string replaced)
        {
            string address = Sample.Mail("replaced", "mailbox.io");
            using (var scratch = new ManyScriptsFolder("scan-replaced"))
            {
                var repository = new SmallRepository(scratch.Path);
                GitRepository git = repository.Git;
                string Id(string name) => git.Run("rev-parse", name).Trim();

                repository.Commit("a file with nothing in it", ("a.txt", "nothing\n"));
                repository.Commit("a file with an address", ("a.txt", "write to " + address + "\n"));
                repository.Commit("the address is gone", ("a.txt", "nothing\n"));
                switch (replaced)
                {
                    case "a file's content":
                        git.Run("replace", Id("HEAD~1:a.txt"), Id("HEAD:a.txt"));
                        break;
                    case "a commit":
                        git.Run("replace", Id("HEAD~1"), Id("HEAD~2"));
                        break;
                    default:
                        git.Run("replace", "--graft", "HEAD");
                        break;
                }

                string told = Told("public", _made.Empty, (Id("HEAD"), Main, None));
                foreach (Push? push in new[] { Push.Parse(told), null })
                {
                    ScanReport report = new RepositoryScan(new ScanOptions { RepositoryRoot = repository.Folder, Push = push }).Run();

                    Assert.Equal(new[] { address }, Addresses(report));
                }
            }
        }

        /// <summary>
        /// A commit can carry more than its message and its signatures: where a signed tag is
        /// merged, git writes the tag's own words and who made it into the head of the merge.
        /// </summary>
        [Fact]
        public void What_a_merged_tag_leaves_in_the_head_of_a_commit_is_read()
        {
            string words = Sample.Mail("words", "mailbox.io");
            string maker = Sample.Mail("maker", "mailbox.io");
            using (var scratch = new ManyScriptsFolder("scan-merged-tag"))
            {
                SmallRepository repository = WithASide(scratch.Path);
                GitRepository git = repository.Git;

                // Git takes a tag for a signed one by the first line of the signature, and checks none at a merge.
                git.Run(
                    "-c", "user.email=" + maker, "tag", "-a", "signed", "side",
                    "-m", "For the merge, ask " + words + "\n-----BEGIN PGP SIGNATURE-----\n\niQEz\n-----END PGP SIGNATURE-----\n");
                git.Run("merge", "-q", "--no-ff", "-m", "the side comes in", "signed");

                Assert.Equal(new[] { maker, words }, Addresses(FirstPushOf(repository)));
            }
        }

        /// <summary>
        /// A merge can bring in a file that no side of it has. How git shows a merge is a setting
        /// of git's, and no value of it may hide that file's name.
        /// </summary>
        [Fact]
        public void A_name_that_only_a_merge_brings_in_is_looked_at_however_git_shows_a_merge()
        {
            using (var scratch = new ManyScriptsFolder("scan-merge"))
            {
                SmallRepository repository = WithASide(scratch.Path);
                repository.Git.Run("merge", "-q", "--no-ff", "--no-commit", "side");
                repository.Commit("the side comes in, with one file more", (".env", "nothing\n"));

                foreach (string shown in new[] { "separate", "off", "combined" })
                {
                    repository.Git.Run("config", "log.diffMerges", shown);
                    Finding only = Assert.Single(FirstPushOf(repository).Findings);
                    Assert.Equal((shown, "key-file", ".env"), (shown, only.Rule.Id, only.Value));
                }
            }
        }

        /// <summary>A repository on "main", with a branch "side" beside it: each has a commit that the other lacks.</summary>
        private static SmallRepository WithASide(string folder)
        {
            var repository = new SmallRepository(folder);
            repository.Commit("a start", ("a.txt", "one\n"));
            repository.Git.Run("checkout", "-q", "-b", "side");
            repository.Commit("on the side", ("b.txt", "two\n"));
            repository.Git.Run("checkout", "-q", "main");
            repository.Commit("on the main way", ("c.txt", "three\n"));
            return repository;
        }

        /// <summary>What the scan says of a repository's first push, into a remote that has nothing.</summary>
        private ScanReport FirstPushOf(SmallRepository repository)
        {
            string told = Told("public", _made.Empty, (repository.Git.Run("rev-parse", "HEAD").Trim(), Main, None));
            return new RepositoryScan(new ScanOptions { RepositoryRoot = repository.Folder, Push = Push.Parse(told) }).Run();
        }

        /// <summary>The program's own option for it, with the file that the hook writes.</summary>
        [Fact]
        public void The_program_reads_the_push_from_the_file_that_it_is_given()
        {
            string told = _made.File("told.txt");
            string report = _made.File("report.txt");
            File.WriteAllText(told, Told("origin", _made.Origin, (_made.Second, Main, _made.First)));

            Assert.Equal(1, Program.Main(new[] { "--repo", _made.Folder, "--push", told, "--report", report }));
            Assert.Contains("that the push to origin sends", File.ReadAllText(report));
            Assert.EndsWith("Result: 0 secrets, 0 of this machine's names, 2 personal findings, 0 things worth a look.", File.ReadAllText(report).TrimEnd());
        }

        /// <summary>A push that cannot be told examined nothing, and that is never to be read as clean.</summary>
        [Fact]
        public void The_program_does_not_end_well_where_nobody_tells_it_of_the_push()
        {
            string empty = _made.File("empty.txt");
            File.WriteAllText(empty, string.Empty);

            Assert.Equal(2, Program.Main(new[] { "--repo", _made.Folder, "--push", empty }));
            Assert.Equal(2, Program.Main(new[] { "--repo", _made.Folder, "--push", _made.File("none.txt") }));
        }
    }
}
