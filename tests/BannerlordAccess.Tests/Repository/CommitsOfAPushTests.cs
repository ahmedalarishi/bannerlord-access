using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// Which commits a push sends: the question that the script for the three checks,
    /// tools/dev/checks-before-push.py, asks of git before any check. Git answers each push with up
    /// to ten programs, so one small driver asks for all of them, several at once, in one
    /// repository with several remotes and several working folders. What the script does with an
    /// answer is held by ChecksBeforePushScriptTests.
    /// </summary>
    public sealed class CommitsOfAPushTests : IClassFixture<CommitsOfAPushTests.Pushes>
    {
        private readonly Pushes _pushes;

        public CommitsOfAPushTests(Pushes pushes)
        {
            _pushes = pushes;
        }

        /// <summary>
        /// The repository, and the script's answer for every push. The branch "main" has two commits
        /// that "main" at no remote has, and that a side branch of the first remote has already.
        /// </summary>
        public sealed class Pushes : IDisposable
        {
            private const string Script = "tools/dev/checks-before-push.py";

            /// <summary>One line for each push: its name, and the commits and who lacks them, or the refusal's words.</summary>
            private const string Driver =
                "import concurrent.futures, importlib.util, io, sys\n"
                + "def ask(line):\n"
                + "    name, script, *to = line.split('\\t')\n"
                + "    spec = importlib.util.spec_from_file_location('checks', script)\n"
                + "    checks = importlib.util.module_from_spec(spec)\n"
                + "    spec.loader.exec_module(checks)\n"
                + "    try:\n"
                + "        commits, who = checks.lacking(to)\n"
                + "        return '\\t'.join([name, ' '.join(commits), who])\n"
                + "    except SystemExit as refused:\n"
                + "        return '\\t'.join([name, str(refused)])\n"
                + "with io.open(sys.argv[1], encoding='utf-8') as cases, concurrent.futures.ThreadPoolExecutor(8) as pool:\n"
                + "    print('\\n'.join(pool.map(ask, cases.read().splitlines())))\n";

            private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
                ?? throw new InvalidOperationException("The tests are not running inside the repository.");

            private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("commits-of-a-push");
            private readonly SmallRepository _repository;
            private readonly Dictionary<string, string[]> _answers;

            public Pushes()
            {
                string script = File.ReadAllText(RepositoryTree.FullPath(Root, Script));
                _repository = new SmallRepository(Path.Combine(_scratch.Path, "repository"));
                _repository.Commit("Round 6: what the remotes have", (Script, script), ("notes.txt", "one\n"));
                string first = Remote("first.git");
                _repository.Git.Run("remote", "add", "origin", first);
                _repository.Git.Run("push", "-q", "-u", "origin", "main");

                // A remote can be fetched from one address and pushed to at another.
                string second = Remote("second.git");
                _repository.Git.Run("remote", "add", "second", Path.Combine(_scratch.Path, "nowhere.git"));
                _repository.Git.Run("remote", "set-url", "--push", "second", second);
                _repository.Git.Run("push", "-q", "second", "main");
                var elsewhere = new SmallRepository(Path.Combine(_scratch.Path, "elsewhere"));
                elsewhere.Commit("Round 7: somebody else's", ("notes.txt", "another one\n"));
                elsewhere.Git.Run("push", "-q", second, "main:ahead");

                Older = _repository.Commit("Round 7: a change", ("notes.txt", "one\ntwo\n"));
                Younger = _repository.Commit("Round 7: one more", ("notes.txt", "one\ntwo\nthree\n"));
                _repository.Git.Run("push", "-q", "origin", "main:side");
                _repository.Git.Run("push", "-q", second, "main:refs/pull/1/head"); // as GitHub keeps what a pull request brings

                // A remote with two addresses to push to. The first lacks the younger of the two commits, the second both.
                string part = Remote("part.git");
                string old = Remote("old.git");
                _repository.Git.Run("push", "-q", part, "main~1:refs/heads/main");
                _repository.Git.Run("push", "-q", old, "main~2:refs/heads/main");
                _repository.Git.Run("remote", "add", "twice", part);
                _repository.Git.Run("remote", "set-url", "--add", "--push", "twice", part);
                _repository.Git.Run("remote", "set-url", "--add", "--push", "twice", old);

                // The branch follows "main" at the first remote, and git is told to push it to that one.
                _repository.Git.Run("config", "branch.main.pushRemote", "twice");

                // What git would start for a remote behind a secure shell: it says whether git may ask back.
                _repository.Git.Run("config", "ssh.variant", "simple");
                _repository.Git.Run("config", "core.sshCommand", "echo git may ask: $GIT_TERMINAL_PROMPT >&2; false");

                // The hook before a push. The script's own push only pretends, and starts no scan.
                _repository.Write(".git/hooks/pre-push", "#!/bin/sh\necho the hook ran >&2\nexit 1\n");

                string aside = WorkingFolder("aside", "-b", "aside", "main~2");
                string alone = WorkingFolder("alone", "-b", "alone", "main");
                string own = WorkingFolder("own", "-b", "own", "main");
                _repository.Git.Run("branch", "-q", "--set-upstream-to=main", "own");
                string none = WorkingFolder("none", "--detach", "main");

                _answers = Asked(new Dictionary<string, string[]>
                {
                    ["another remote than it follows"] = new[] { _repository.Folder },
                    ["another remote"] = new[] { _repository.Folder, "second", "main" },
                    ["another branch is checked out"] = new[] { aside, "second", "main" },
                    ["what is checked out, under another name"] = new[] { aside, "second", "HEAD:main" },
                    ["a new branch"] = new[] { _repository.Folder, "second", "HEAD:topic" },
                    ["a new branch, and a side branch has it all"] = new[] { _repository.Folder, "origin", "HEAD:topic" },
                    ["a remote by its address"] = new[] { _repository.Folder, first, "HEAD:side" },
                    ["two addresses"] = new[] { _repository.Folder, "twice", "main" },
                    ["a new branch at two addresses"] = new[] { _repository.Folder, "twice", "HEAD:topic" },
                    ["one commit alone"] = new[] { _repository.Folder, part, "main" },
                    ["a branch is deleted"] = new[] { _repository.Folder, "origin", ":side" },
                    ["a branch that is not here"] = new[] { _repository.Folder, "second", "topic" },
                    ["the remote is ahead"] = new[] { _repository.Folder, "second", "HEAD:ahead" },
                    ["by force over a commit that is not here"] = new[] { _repository.Folder, "second", "+HEAD:ahead" },
                    ["an empty remote"] = new[] { _repository.Folder, Remote("empty.git"), "main" },
                    ["the remote does not answer"] = new[] { _repository.Folder, "ssh://server/project.git", "main" },
                    ["follows nothing"] = new[] { alone },
                    ["follows a branch of its own repository"] = new[] { own },
                    ["has no branch checked out"] = new[] { none },
                });
            }

            /// <summary>The short names of the two commits.</summary>
            public string Older { get; }

            public string Younger { get; }

            /// <summary>The commits and who lacks them, or one text: why the script refuses to go on.</summary>
            public string[] this[string name] => _answers[name];

            public void Dispose() => _scratch.Dispose();

            private string Remote(string name)
            {
                string folder = Path.Combine(_scratch.Path, name);
                _repository.Git.Run("init", "-q", "--bare", "-b", "main", folder);
                return folder;
            }

            /// <summary>One more working folder of the repository, with the script in it: it asks for the folder that it lies in.</summary>
            private string WorkingFolder(string name, params string[] at)
            {
                string folder = Path.Combine(_scratch.Path, name);
                _repository.Git.Run(new[] { "worktree", "add", "-q" }.Concat(at.Take(at.Length - 1)).Concat(new[] { folder, at.Last() }).ToArray());
                return folder;
            }

            private Dictionary<string, string[]> Asked(Dictionary<string, string[]> pushes)
            {
                string cases = _scratch.File("cases.txt");
                File.WriteAllLines(cases, pushes.Select(push =>
                    string.Join("\t", new[] { push.Key, RepositoryTree.FullPath(push.Value[0], Script) }.Concat(push.Value.Skip(1)))));
                string driver = _scratch.File("driver.py");
                File.WriteAllText(driver, Driver);
                (int exitCode, string output) = DevToolsTests.Python(_scratch.Path, driver, cases);
                Assert.True(exitCode == 0, output);
                return output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(line => line.Split('\t')).ToDictionary(words => words[0], words => words.Skip(1).ToArray());
            }
        }

        /// <summary>
        /// The branch counts to which the push goes: where git would send it, or the one that is
        /// named. A side branch of the first remote has the commits already, and that is no
        /// matter. A branch that is new at the remote lacks what no branch and no tag there has. A
        /// pull request's own name has the commits at the second remote, and does not count. Nor
        /// does it matter what is checked out where another branch is pushed.
        /// </summary>
        [Theory]
        [InlineData("another remote", "main at second")]
        [InlineData("another branch is checked out", "main at second")]
        [InlineData("a new branch", "second")]
        public void What_the_branch_at_the_remote_lacks_is_named_the_oldest_first(string push, string who)
        {
            Assert.Equal(new[] { _pushes.Older + " " + _pushes.Younger, who }, _pushes[push]);
        }

        /// <summary>
        /// A remote can have more than one address to push to, and a push goes to each. The first one
        /// here lacks one commit, and the second lacks another one besides.
        /// </summary>
        [Theory]
        [InlineData("two addresses", "main at twice")]
        [InlineData("a new branch at two addresses", "twice")]
        [InlineData("another remote than it follows", "main at twice")]
        public void What_only_one_address_of_the_remote_lacks_is_named_too_and_once(string push, string who)
        {
            Assert.Equal(new[] { _pushes.Older + " " + _pushes.Younger, who }, _pushes[push]);
        }

        [Fact]
        public void What_the_remote_has_already_is_not_named()
        {
            Assert.Equal(new[] { _pushes.Younger, "main at that address" }, _pushes["one commit alone"]);
        }

        /// <summary>A branch that is new at the remote sends nothing where another branch there has it all, and neither does one that is deleted.</summary>
        [Theory]
        [InlineData("a new branch, and a side branch has it all", "origin")]
        [InlineData("a remote by its address", "side at that address")]
        [InlineData("what is checked out, under another name", "main at second")]
        [InlineData("a branch is deleted", "side at origin")]
        public void Where_the_remote_has_every_commit_none_is_named(string push, string who)
        {
            Assert.Equal(new[] { string.Empty, who }, _pushes[push]);
        }

        /// <summary>
        /// Where nobody knows what the remote lacks, the script goes no further. Every commit of the
        /// history is no answer either: a first check over it would run for days. And git never waits
        /// for an answer to a question of its own, which nobody may see. Where git would not push,
        /// its own words say why. A push by force can go over a commit that is not here: what it
        /// takes away and what it brings is then not known.
        /// </summary>
        [Theory]
        [InlineData("the remote is ahead", "Refused: git would not make this push. ahead at second: [rejected] (fetch first)")]
        [InlineData("by force over a commit that is not here", "Refused: git did not name the commits that ahead at second does not have. fatal: ")]
        [InlineData("an empty remote", "Refused: nothing is known here of what that address has, so every commit of the history would count as one to check.")]
        [InlineData("the remote does not answer", "Refused: git would not make this push. git may ask: 0 fatal: ")]
        [InlineData("a branch that is not here", "Refused: git would not make this push. error: src refspec topic does not match any")]
        public void A_push_that_does_not_tell_what_the_remote_lacks_is_refused(string push, string said)
        {
            string answer = Assert.Single(_pushes[push]);

            Assert.StartsWith(said, answer);
            Assert.DoesNotContain(".git", answer); // no address: it can name an account or a folder
        }

        [Theory]
        [InlineData("follows nothing")]
        [InlineData("follows a branch of its own repository")]
        [InlineData("has no branch checked out")]
        public void Where_the_push_goes_has_to_be_known(string push)
        {
            string answer = Assert.Single(_pushes[push]);

            Assert.StartsWith("Refused: git would not make this push. fatal: ", answer);
            Assert.EndsWith("Where it goes can be named, as in --to origin main.", answer);
        }
    }
}
