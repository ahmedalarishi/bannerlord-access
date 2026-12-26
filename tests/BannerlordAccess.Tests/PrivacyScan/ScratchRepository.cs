using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using BannerlordAccess.PrivacyScan;
using BannerlordAccess.PrivacyScan.Core;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>The test classes that share one <see cref="ScratchRepository"/>.</summary>
    [CollectionDefinition(Name)]
    public sealed class ScratchRepositoryCollection : ICollectionFixture<ScratchRepository>
    {
        public const string Name = "scratch repository";
    }

    /// <summary>
    /// A small repository made for the tests, with one planted finding in every place a
    /// private thing can hide. Built once for every test class that uses it, and no test
    /// changes it.
    /// </summary>
    public sealed class ScratchRepository : IDisposable
    {
        private readonly string _root;
        private readonly SmallRepository _repository;
        private ScanReport? _scanned;

        public ScratchRepository()
        {
            _root = Path.Combine(Path.GetTempPath(), "privacy-scan-test-" + Guid.NewGuid().ToString("N"));
            _repository = new SmallRepository(_root, SignatureAddress);
            BuildHistory();
        }

        public GitRepository Git => _repository.Git;

        public string Root => _root;

        public string SignatureAddress { get; } = Sample.Mail("dev.box", "corp-mail.io");

        public string ContactAddress { get; } = Sample.Mail("contact", "mailbox.io");

        public string TaggerAddress { get; } = Sample.Mail("release", "mailbox.io");

        /// <summary>The one word on the list of private terms, which lies where the program looks for it. It stands in a built file that was committed.</summary>
        public string PrivateTerm { get; } = "Ottilie";

        public ScanReport Scanned => _scanned ?? (_scanned = Scan());

        public ScanReport Scan(AllowList? allow = null, bool history = true, bool built = true)
        {
            var options = new ScanOptions
            {
                RepositoryRoot = _root,
                History = history,
                Terms = new IdentityTerms("Leopold", Sample.Profile("Leopold"), "SCRATCH-PC"),
                Allow = allow ?? AllowList.Empty,
            };
            if (built)
            {
                options.BuiltPaths.Add("out");
            }

            return new RepositoryScan(options).Run();
        }

        public void Dispose()
        {
            // Git marks its object files read-only; Windows will not delete those as they are.
            foreach (string file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(_root, recursive: true);
        }

        private void BuildHistory()
        {
            _repository.Commit(
                "first notes",
                (".gitignore", "out/\n"), ("notes.txt", "token " + Sample.GitHubToken + "\nfolder " + Sample.Profile("Leopold", "project") + "\n"));
            _repository.Commit("add env", (".env", "MODE=test\n"));
            _repository.Commit(
                "cleanup\n\nsteam " + Sample.SteamId,
                (".env", null), ("notes.txt", "clean now\n"), ("contact.md", "Write to " + ContactAddress + "\n"));
            _repository.Stand("refs/heads/side", _repository.Aside(
                "side work", new[] { _repository.Id("HEAD")! }, new string[0],
                (".gitignore", "out/\n"), ("contact.md", "Write to " + ContactAddress + "\n"), ("notes.txt", "clean now\n"), ("side.txt", "key " + Sample.AwsKey + "\n")));

            byte[] noise = new byte[400];
            new Random(11).NextBytes(noise);
            File.WriteAllBytes(
                Path.Combine(_root, "tool.bin"),
                noise.Concat(new byte[] { 0, 0, 0 }).Concat(Encoding.Unicode.GetBytes(Sample.Profile(PrivateTerm, "build"))).Concat(new byte[] { 0, 0 }).ToArray());
            _repository.Commit("binary");

            Git.Run("tag", "-a", "v1", "-m", "release by " + TaggerAddress);

            _repository.Write("draft.txt", "session " + Sample.WebToken + "\n");
            _repository.Write(".git/info/" + Program.TermsFileName, PrivateTerm + "\n");

            Directory.CreateDirectory(Path.Combine(_root, "out"));
            File.WriteAllBytes(
                Path.Combine(_root, "out", "raw.dll"),
                noise.Concat(new byte[] { 0 }).Concat(Encoding.UTF8.GetBytes(Sample.Profile("Rosalind", "obj", "raw.pdb"))).Concat(new byte[] { 0 }).ToArray());
            using (ZipArchive archive = ZipFile.Open(Path.Combine(_root, "out", "pkg.zip"), ZipArchiveMode.Create))
            {
                ZipArchiveEntry entry = archive.CreateEntry("bin/app.txt");
                using (var writer = new StreamWriter(entry.Open()))
                {
                    writer.Write("built in " + Sample.Profile("Quentin", "src"));
                }
            }
        }
    }
}
