using System;
using System.IO;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The project's own license (round 104, the owner's choice: MIT). Its one condition is
    /// that the copyright line and the license text stay with copies, so the text has to
    /// be where copies are made from: at the repository's root, named on the front page,
    /// and copied into every release by the two scripts that build one.
    /// </summary>
    public class ProjectLicenseTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static string Read(params string[] parts) => File.ReadAllText(Path.Combine(Root, Path.Combine(parts)));

        [Fact]
        public void The_repository_carries_the_MIT_license_with_its_copyright_line()
        {
            string license = Read("LICENSE");

            Assert.StartsWith("MIT License", license);
            Assert.Contains("Copyright (c) 2026 Bannerlord Access contributors", license);
            Assert.Contains("Permission is hereby granted, free of charge, to any person obtaining a copy", license);
            Assert.Contains("The above copyright notice and this permission notice shall be included in all", license);
            Assert.Contains("THE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND", license);
        }

        [Fact]
        public void The_front_page_and_the_notices_say_which_license_it_is()
        {
            Assert.Contains("MIT license", Read("README.md"));
            Assert.Contains("(LICENSE)", Read("README.md"));
            Assert.Contains("MIT license", Read("THIRD-PARTY-NOTICES.md"));
        }

        [Theory]
        [InlineData("deploy.ps1")]
        [InlineData("package.ps1")]
        public void A_release_takes_the_license_text_along(string script)
        {
            string text = Read("tools", script);

            Assert.Contains("\"LICENSE\"", text);
            Assert.Contains("LICENSE.txt", text);
        }
    }
}
