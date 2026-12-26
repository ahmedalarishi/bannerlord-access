using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// Which commits a push sends: the question that the script for the three checks,
    /// tools/dev/checks-before-push.py, asks of git before any check. Git knows where a push goes,
    /// so no case here tries out a setting of git's by itself: each stands for something that the
    /// script does with an answer. Git answers a push with up to ten programs. So one small driver
    /// asks for all of them, several at once, in repositories written by hand. What the script does
    /// with the commits is held by ChecksBeforePushScriptTests.
    /// </summary>
    public sealed class CommitsOfAPushTests : IClassFixture<CommitsOfAPushTests.Pushes>
    {
        private readonly Pushes _pushes;

        public CommitsOfAPushTests(Pushes pushes)
        {
            _pushes = pushes;
        }

        /// <summary>
        /// The repository, and the script's answer for every push. The branch "main" is checked out
        /// and has two commits that "main" at no remote has. The branch "half" has the older one.
        /// The folder remembers what it pushed, as a real one does. By that memory each of the two
        /// commits is at a remote already, and it counts for no push here.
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

            private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("commits-of-a-push");
            private readonly SmallRepository _repository;
            private readonly Dictionary<string, string[]> _answers;

            public Pushes()
            {
                string script = File.ReadAllText(RepositoryTree.FullPath(RepositoryTree.Root, Script));
                _repository = new SmallRepository(Path.Combine(_scratch.Path, "repository"));
                string first = Remote("first.git");
                string second = Remote("second.git");
                string part = Remote("part.git");
                string old = Remote("old.git");

                _repository.Commit("Round 6: what the remotes have", (Script, script), ("notes.txt", "one\n"));
                string start = _repository.Id("HEAD")!;
                _repository.Bring(first, "origin", ("refs/heads/main", start), ("refs/heads/old", start));
                _repository.Bring(second, "second", ("refs/heads/main", start));
                _repository.Bring(old, "twice", ("refs/heads/main", start));

                Older = _repository.Commit("Round 7: a change", ("notes.txt", "one\ntwo\n"));
                string older = _repository.Id("HEAD")!;
                _repository.Stand("refs/heads/half", older);
                _repository.Bring(second, "second", ("refs/heads/half", older));
                _repository.Bring(part, "twice", ("refs/heads/main", older));

                Younger = _repository.Commit("Round 7: one more", ("notes.txt", "one\ntwo\nthree\n"));
                string younger = _repository.Id("HEAD")!;
                _repository.Bring(first, "origin", ("refs/heads/side", younger));
                _repository.Bring(second, "second", ("refs/pull/1/head", younger)); // as GitHub keeps what a pull request brings

                var elsewhere = new SmallRepository(Path.Combine(_scratch.Path, "elsewhere"));
                elsewhere.Commit("Round 7: somebody else's", ("notes.txt", "another one\n"));
                elsewhere.Bring(second, null, ("refs/heads/ahead", elsewhere.Id("HEAD")!));

                // A remote can be fetched from one address and pushed to at another, and to more than one.
                // The branch follows "main" at the first remote, and git is told to push it to "twice". The
                // command in the place of a secure shell says whether git may ask back.
                _repository.Set(
                    Section("remote \"origin\"", "url = " + first, Remembered("origin"))
                    + Section("remote \"second\"", "url = " + Address("nowhere.git"), "pushurl = " + second, Remembered("second"))
                    + Section("remote \"twice\"", "url = " + Address("nowhere.git"), "pushurl = " + part, "pushurl = " + old, Remembered("twice"))
                    + Section("branch \"main\"", "remote = origin", "merge = refs/heads/main", "pushRemote = twice")
                    + Section("ssh", "variant = simple")
                    + Section("core", "sshCommand = \"echo git may ask: $GIT_TERMINAL_PROMPT >&2; false\""));

                // The hook before a push. The script's own push only pretends, and starts no scan.
                _repository.Write(".git/hooks/pre-push", "#!/bin/sh\necho the hook ran >&2\nexit 1\n");

                // Nobody has said yet where this one is pushed to.
                var alone = new SmallRepository(Path.Combine(_scratch.Path, "alone"));
                alone.Commit("a start", (Script, script));

                _answers = Asked(new Dictionary<string, string[]>
                {
                    ["where git sends it, to two addresses"] = new[] { _repository.Folder },
                    ["another branch than the one checked out"] = new[] { _repository.Folder, "second", "half:main" },
                    ["a new branch"] = new[] { _repository.Folder, "second", "HEAD:topic" },
                    ["a new branch at two addresses"] = new[] { _repository.Folder, "twice", "HEAD:topic" },
                    ["a branch that is there, and one that is deleted, by the address"] = new[] { _repository.Folder, first, "HEAD:side", ":old" },
                    ["a branch that is not here"] = new[] { _repository.Folder, "second", "topic" },
                    ["the remote is ahead"] = new[] { _repository.Folder, "second", "HEAD:ahead" },
                    ["by force over a commit that is not here"] = new[] { _repository.Folder, "second", "+HEAD:ahead" },
                    ["an empty remote"] = new[] { _repository.Folder, Remote("empty.git"), "main" },
                    ["the remote does not answer"] = new[] { _repository.Folder, "ssh://server/project.git", "main" },
                    ["to nowhere"] = new[] { alone.Folder },
                });
            }

            /// <summary>The short names of the two commits.</summary>
            public string Older { get; }

            public string Younger { get; }

            /// <summary>The commits and who lacks them, or one text: why the script refuses to go on.</summary>
            public string[] this[string name] => _answers[name];

            public void Dispose() => _scratch.Dispose();

            /// <summary>A folder's name with the slashes that git's settings want.</summary>
            private string Address(string name) => Path.Combine(_scratch.Path, name).Replace('\\', '/');

            private string Remote(string name) => SmallRepository.Remote(Address(name));

            /// <summary>The setting that git writes for every remote: where its branches are remembered.</summary>
            private static string Remembered(string remote) => "fetch = +refs/heads/*:refs/remotes/" + remote + "/*";

            private static string Section(string name, params string[] settings) => "[" + name + "]\n" + string.Concat(settings.Select(setting => "\t" + setting + "\n"));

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
        /// Git sends the branch to another remote than the one that it follows. That remote has two
        /// addresses, and the push goes to each. The first one lacks one commit, and the second lacks
        /// another one besides. Each is named once, the oldest first. The branch counts to which the
        /// push goes: a side branch of the first remote has the commits already, and that is no matter.
        /// </summary>
        [Fact]
        public void What_the_branch_lacks_at_any_address_is_named_once_and_the_oldest_first()
        {
            Assert.Equal(new[] { _pushes.Older + " " + _pushes.Younger, "main at twice" }, _pushes["where git sends it, to two addresses"]);
        }

        [Fact]
        public void The_branch_that_is_pushed_counts_and_not_the_one_that_is_checked_out()
        {
            Assert.Equal(new[] { _pushes.Older, "main at second" }, _pushes["another branch than the one checked out"]);
        }

        /// <summary>
        /// A branch that is new at the remote lacks what no branch and no tag there has. The second
        /// remote has the older commit on another branch. A pull request's own name has the younger
        /// one there, and does not count. Where the remote has two addresses, each is asked for itself.
        /// </summary>
        [Fact]
        public void A_branch_that_is_new_there_lacks_what_no_branch_and_no_tag_there_has()
        {
            Assert.Equal(new[] { _pushes.Younger, "second" }, _pushes["a new branch"]);
            Assert.Equal(new[] { _pushes.Older + " " + _pushes.Younger, "twice" }, _pushes["a new branch at two addresses"]);
        }

        /// <summary>One push can be of several branches. A remote that has no name here is not called by its address.</summary>
        [Fact]
        public void A_branch_that_is_there_already_and_one_that_is_deleted_name_no_commit()
        {
            Assert.Equal(
                new[] { string.Empty, "old at that address and side at that address" },
                _pushes["a branch that is there, and one that is deleted, by the address"]);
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

        [Fact]
        public void Where_the_push_goes_has_to_be_known()
        {
            string answer = Assert.Single(_pushes["to nowhere"]);

            Assert.StartsWith("Refused: git would not make this push. fatal: ", answer);
            Assert.EndsWith("Where it goes can be named, as in --to origin main.", answer);
        }
    }
}
