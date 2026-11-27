using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using BannerlordAccess.PrivacyScan;
using BannerlordAccess.PrivacyScan.Core;
using BannerlordAccess.PrivacyScan.Git;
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
    /// private thing can hide. Built once for every test class that uses it: its couple
    /// of dozen git commands are the slow part on Windows.
    /// </summary>
    public sealed class ScratchRepository : IDisposable
    {
        private readonly string _root;
        private ScanReport? _scanned;

        public ScratchRepository()
        {
            _root = Path.Combine(Path.GetTempPath(), "privacy-scan-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            Git = new GitRepository(_root);
            Git.Run("init", "-q", "-b", "main");
            Git.Run("config", "user.name", "Scratch Dev");
            Git.Run("config", "user.email", SignatureAddress);
            Git.Run("config", "commit.gpgsign", "false");
            Git.Run("config", "tag.gpgsign", "false");
            Git.Run("config", "core.autocrlf", "false");
            BuildHistory();
        }

        public GitRepository Git { get; }

        public string Root => _root;

        public string SignatureAddress { get; } = Sample.Mail("dev.box", "corp-mail.io");

        public string ContactAddress { get; } = Sample.Mail("contact", "mailbox.io");

        public string TaggerAddress { get; } = Sample.Mail("release", "mailbox.io");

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
            Write(".gitignore", "out/\n");
            Write("notes.txt", "token " + Sample.GitHubToken + "\nfolder " + Sample.Profile("Leopold", "project") + "\n");
            Commit("first notes");

            Write(".env", "MODE=test\n");
            Commit("add env");

            File.Delete(Path.Combine(_root, ".env"));
            Write("notes.txt", "clean now\n");
            Write("contact.md", "Write to " + ContactAddress + "\n");
            Commit("cleanup", "steam " + Sample.SteamId);

            Git.Run("checkout", "-q", "-b", "side");
            Write("side.txt", "key " + Sample.AwsKey + "\n");
            Commit("side work");
            Git.Run("checkout", "-q", "main");

            byte[] noise = new byte[400];
            new Random(11).NextBytes(noise);
            File.WriteAllBytes(
                Path.Combine(_root, "tool.bin"),
                noise.Concat(new byte[] { 0, 0, 0 }).Concat(Encoding.Unicode.GetBytes(Sample.Profile("Ottilie", "build"))).Concat(new byte[] { 0, 0 }).ToArray());
            Commit("binary");

            Git.Run("tag", "-a", "v1", "-m", "release by " + TaggerAddress);

            Write("draft.txt", "session " + Sample.WebToken + "\n");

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

        private void Write(string path, string content)
        {
            File.WriteAllText(Path.Combine(_root, path), content, new UTF8Encoding(false));
        }

        private void Commit(params string[] paragraphs)
        {
            Git.Run("add", "-A");
            var arguments = new List<string> { "commit", "-q" };
            foreach (string paragraph in paragraphs)
            {
                arguments.Add("-m");
                arguments.Add(paragraph);
            }

            Git.Run(arguments.ToArray());
        }
    }
}
