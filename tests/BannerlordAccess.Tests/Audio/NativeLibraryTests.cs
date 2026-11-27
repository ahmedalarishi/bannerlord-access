using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The sound library is someone else's program, vendored as a file. These tests keep
    /// watch over that file: it is the one its readme names, it is for this processor, it
    /// needs nothing a Windows machine lacks, and it offers by name every call the mod
    /// binds by name. A missing file fails here; it is never skipped.
    /// </summary>
    public class NativeLibraryTests
    {
        /// <summary>SHA-256 of bin/Win64/soft_oal.dll in openal-soft-1.25.2-bin.zip, as written in libs/openal/README.md.</summary>
        private const string ExpectedChecksum = "3963b06e319180700be0bcc0d027336664bb3a4975876b4a5442f10746fab5b4";

        internal static string LibraryPath => Path.Combine(AppContext.BaseDirectory, OpenAlNative.Library);

        [Fact]
        public void The_library_is_beside_the_tests()
        {
            Assert.True(File.Exists(LibraryPath), "The sound library is missing from the test folder: " + OpenAlNative.Library);
        }

        [Fact]
        public void It_is_the_file_its_readme_names()
        {
            string checksum;
            using (SHA256 sha = SHA256.Create())
            {
                checksum = string.Concat(sha.ComputeHash(File.ReadAllBytes(LibraryPath)).Select(b => b.ToString("x2")));
            }

            Assert.Equal(ExpectedChecksum, checksum);

            string? root = GitRepository.FindRoot(AppContext.BaseDirectory);
            Assert.True(root != null, "The repository's folder was not found from the test folder.");
            string readme = File.ReadAllText(Path.Combine(root!, "libs", "openal", "README.md"));
            Assert.Contains(ExpectedChecksum, readme);
        }

        [Fact]
        public void It_is_a_64_bit_library()
        {
            var file = new PortableExecutable(LibraryPath);

            Assert.Equal(0x8664, file.Machine);
            Assert.True(file.Is64BitFormat);
        }

        [Fact]
        public void It_needs_only_libraries_that_are_part_of_Windows()
        {
            string[] needed = new PortableExecutable(LibraryPath).ImportedLibraries()
                .Select(name => name.ToLowerInvariant()).OrderBy(name => name, StringComparer.Ordinal).ToArray();

            // msvcrt.dll is the C runtime that ships with Windows itself: nothing to install,
            // and the one whose environment the library reads its settings file name from.
            Assert.Equal(
                new[] { "avrt.dll", "kernel32.dll", "msvcrt.dll", "ole32.dll", "shell32.dll", "user32.dll", "winmm.dll" },
                needed);
        }

        [Fact]
        public void It_offers_by_name_every_call_the_mod_binds_by_name()
        {
            var exported = new PortableExecutable(LibraryPath).ExportedNames();

            string[] bound = typeof(OpenAlNative)
                .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .Select(method => (Method: method, Import: method.GetCustomAttribute<DllImportAttribute>()))
                .Where(pair => pair.Import != null && pair.Import.Value == OpenAlNative.Library)
                .Select(pair => pair.Import!.EntryPoint ?? pair.Method.Name)
                .ToArray();

            Assert.NotEmpty(bound);
            string[] missing = bound.Where(name => !exported.Contains(name)).ToArray();
            Assert.True(missing.Length == 0, "Bound by name but not offered by the library: " + string.Join(", ", missing));
        }

        [Fact]
        public void The_readme_says_truthfully_that_it_is_not_signed()
        {
            // The project does not sign its builds. If a later version is signed, this
            // fails and the readme's sentence about it gets rewritten.
            Assert.False(new PortableExecutable(LibraryPath).HasCertificateTable);
        }
    }
}
