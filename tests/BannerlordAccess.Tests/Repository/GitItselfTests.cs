using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>Where the tests look for git (<see cref="GitItself"/>), and that this very run looks there.</summary>
    public sealed class GitItselfTests
    {
        private static readonly HashSet<string> Files = new HashSet<string>
        {
            @"C:\Example\Git\cmd\git.exe",
            @"C:\Example\Git\mingw64\bin\git.exe",
            @"C:\Example\Other\git.exe",
        };

        [Theory]
        [InlineData(@"C:\Example\Tools;C:\Example\Git\cmd", @"C:\Example\Git\mingw64\bin;C:\Example\Tools;C:\Example\Git\cmd")]
        [InlineData(@"""C:\Example\Git\cmd"";C:\Example\Tools", @"C:\Example\Git\mingw64\bin;""C:\Example\Git\cmd"";C:\Example\Tools")]
        public void Git_itself_stands_in_front_where_the_small_program_would_be_found(string folders, string becomes)
        {
            Assert.Equal(becomes, GitItself.InFrontOf(folders, Files.Contains));
        }

        /// <summary>Here the list has been changed already, so nothing is left to change.</summary>
        [Fact]
        public void This_run_looks_for_git_itself_first()
        {
            string folders = Environment.GetEnvironmentVariable("PATH")!;

            Assert.Equal(folders, GitItself.InFrontOf(folders, File.Exists));
        }

        [Theory]
        [InlineData(@"C:\Example\Git\mingw64\bin;C:\Example\Git\cmd")]
        [InlineData(@"C:\Example\Other;C:\Example\Git\cmd")]
        [InlineData(@"C:\Example\Tools")]
        [InlineData("")]
        public void Where_another_git_is_found_first_or_none_the_list_stays(string folders)
        {
            Assert.Equal(folders, GitItself.InFrontOf(folders, Files.Contains));
        }
    }
}
