using System;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Microsoft.Win32;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The log writes a folder that Windows keeps for the person at the computer by a short
    /// name (round 127, the owner's word). Such a folder's path holds the account's name,
    /// and a player who sends a log would send that name with it.
    ///
    /// The folders of the first tests are made up. The last tests ask this computer, and
    /// hold what the class finds there against the environment's own variables and against
    /// the registry, which the class does not read. None of them prints a path: where one
    /// fails, it says only what kind of thing went wrong.
    /// </summary>
    public class PrivateFoldersTests
    {
        private const string User = @"C:\Users\Someone";
        private const string Roaming = @"C:\Users\Someone\AppData\Roaming";
        private const string Papers = @"C:\Users\Someone\Cloud of a School\Papers";

        private static readonly PrivateFolders Folders = PrivateFolders.Of(
            (PrivateFolders.UsersFolder, User),
            (PrivateFolders.RoamingAppData, Roaming),
            (PrivateFolders.Documents, Papers));

        [Fact]
        public void A_path_into_the_users_folder_is_written_with_the_folders_short_name()
        {
            Assert.Equal(
                @"Sound library prepared: settings in %USERPROFILE%\Games\settings.ini, its own log in %USERPROFILE%\Games\library.log.",
                Folders.Shorten(@"Sound library prepared: settings in C:\Users\Someone\Games\settings.ini, its own log in C:\Users\Someone\Games\library.log."));
        }

        [Theory]
        [InlineData(@"Loading config C:\Users\Someone\AppData\Roaming\alsoft.ini...", @"Loading config %APPDATA%\alsoft.ini...")]
        [InlineData(@"C:\Users\Someone\Cloud of a School\Papers\Game\Logs\a.log", @"<Documents>\Game\Logs\a.log")]
        [InlineData(@"C:\Users\Someone\AppData\Local\x", @"%USERPROFILE%\AppData\Local\x")]
        [InlineData(@"C:\Users\Someone\Cloud of a School\Other", @"%USERPROFILE%\Cloud of a School\Other")]
        public void Where_one_folder_lies_inside_another_the_inner_one_gives_its_name(string text, string written)
        {
            Assert.Equal(written, Folders.Shorten(text));

            // The order they are declared in changes nothing.
            PrivateFolders otherOrder = PrivateFolders.Of(
                (PrivateFolders.Documents, Papers),
                (PrivateFolders.RoamingAppData, Roaming),
                (PrivateFolders.UsersFolder, User));
            Assert.Equal(written, otherOrder.Shorten(text));
        }

        [Theory]
        [InlineData(@"c:\users\someone\x.ini", @"%USERPROFILE%\x.ini")]
        [InlineData(@"C:\USERS\SOMEONE\x.ini", @"%USERPROFILE%\x.ini")]
        [InlineData("C:/Users/Someone/x.ini", "%USERPROFILE%/x.ini")]
        [InlineData(@"C:\Users/Someone\x.ini", @"%USERPROFILE%\x.ini")]
        [InlineData(@"C:\\Users\\Someone\\x.ini", @"%USERPROFILE%\\x.ini")]
        [InlineData("file:///C:/Users/Someone/x.ini", "file:///%USERPROFILE%/x.ini")]
        [InlineData(@"\\?\C:\Users\Someone\x.ini", @"\\?\%USERPROFILE%\x.ini")]
        public void A_folder_is_the_same_in_either_case_and_with_slashes_of_either_kind(string text, string written)
        {
            Assert.Equal(written, Folders.Shorten(text));
        }

        [Theory]
        [InlineData(@"Access to the path 'C:\Users\Someone' is denied.", "Access to the path '%USERPROFILE%' is denied.")]
        [InlineData(@"looked in C:\Users\Someone", "looked in %USERPROFILE%")]
        [InlineData(@"looked in C:\Users\Someone\", @"looked in %USERPROFILE%\")]
        [InlineData("\"C:\\Users\\Someone\", and more", "\"%USERPROFILE%\", and more")]
        [InlineData(@"looked in C:\Users\Someone.", "looked in %USERPROFILE%.")]
        [InlineData(@"C:\Users\Someone", "%USERPROFILE%")]
        public void The_folder_itself_is_written_short_wherever_its_name_ends(string text, string written)
        {
            Assert.Equal(written, Folders.Shorten(text));
        }

        [Theory]
        [InlineData(@"C:\Users\Someoneelse\x.ini")]
        [InlineData(@"C:\Users\Someone2\x.ini")]
        [InlineData(@"C:\Users\Some\x.ini")]
        [InlineData(@"D:\Users\Someone\x.ini")]
        [InlineData(@"C:\Program Files\Game\Modules\BannerlordAccess\bin")]
        [InlineData("Spoke [High]: Main menu")]
        [InlineData("")]
        public void A_text_that_names_none_of_the_folders_is_handed_back_as_it_came(string text)
        {
            Assert.Same(text, Folders.Shorten(text));
        }

        [Fact]
        public void No_text_at_all_is_an_empty_one()
        {
            Assert.Equal("", Folders.Shorten(null));
        }

        [Fact]
        public void Every_path_in_a_text_of_several_lines_is_written_short()
        {
            string text = "The settings could not be read" + Environment.NewLine
                + @"System.IO.IOException: The process cannot access the file 'C:\Users\Someone\AppData\Roaming\a.ini' because it is being used by another process." + Environment.NewLine
                + @"   at Somewhere.Read(String path) in C:\Users\Someone\Cloud of a School\Papers\b.cs:line 12";

            Assert.Equal(
                "The settings could not be read" + Environment.NewLine
                + @"System.IO.IOException: The process cannot access the file '%APPDATA%\a.ini' because it is being used by another process." + Environment.NewLine
                + @"   at Somewhere.Read(String path) in <Documents>\b.cs:line 12",
                Folders.Shorten(text));
        }

        [Fact]
        public void A_folder_named_in_letters_of_many_scripts_is_found_in_either_case()
        {
            PrivateFolders folders = PrivateFolders.Of((PrivateFolders.UsersFolder, @"C:\Users\" + ManyScriptsFolder.Letters));

            Assert.Equal(@"%USERPROFILE%\x.ini", folders.Shorten(@"C:\Users\" + ManyScriptsFolder.Letters + @"\x.ini"));
            Assert.Equal(@"%USERPROFILE%\x.ini", folders.Shorten(@"c:\users\" + ManyScriptsFolder.Letters.ToUpperInvariant() + @"\x.ini"));
            Assert.Equal(@"%USERPROFILE%\x.ini", folders.Shorten(@"c:\users\" + ManyScriptsFolder.Letters.ToLowerInvariant() + @"\x.ini"));
        }

        [Theory]
        [InlineData(@"C:\Users\Someone\")]
        [InlineData("C:/Users/Someone")]
        [InlineData(@"  C:\Users\Someone  ")]
        [InlineData(@"C:\\Users\\Someone\\")]
        public void A_folder_is_declared_with_slashes_of_either_kind_and_with_or_without_one_at_its_end(string declared)
        {
            PrivateFolders folders = PrivateFolders.Of((PrivateFolders.UsersFolder, declared));

            Assert.Equal(@"%USERPROFILE%\x.ini", folders.Shorten(@"C:\Users\Someone\x.ini"));
            Assert.Empty(folders.Unknown);
        }

        [Fact]
        public void A_folder_on_a_network_is_found_with_its_two_slashes()
        {
            PrivateFolders folders = PrivateFolders.Of((PrivateFolders.Documents, @"\\school\homes\someone\Documents"));

            Assert.Equal(@"<Documents>\Game\a.log", folders.Shorten(@"\\school\homes\someone\Documents\Game\a.log"));
            Assert.Equal(@"in '<Documents>'", folders.Shorten(@"in '\\school\homes\someone\Documents'"));
        }

        /// <summary>
        /// A folder on a network begins with slashes, so a slash is what the search looks
        /// for, and of either kind: an address of a file writes such a folder with forward
        /// ones.
        /// </summary>
        [Theory]
        [InlineData("//school/homes/someone/Documents/Game/a.log", "<Documents>/Game/a.log")]
        [InlineData("file://school/homes/someone/Documents/Game/a.log", "file:<Documents>/Game/a.log")]
        public void A_folder_on_a_network_is_found_with_forward_slashes_too(string text, string written)
        {
            PrivateFolders folders = PrivateFolders.Of((PrivateFolders.Documents, @"\\school\homes\someone\Documents"));

            Assert.Equal(written, folders.Shorten(text));
        }

        /// <summary>
        /// One folder's last letter can be another's drive. What was written short is not
        /// looked through again: a second folder that would begin inside it is left as it
        /// stands, and the line comes out whole. Without that the line would be lost.
        /// </summary>
        [Fact]
        public void A_folder_that_would_begin_inside_one_that_was_written_short_is_left_as_it_stands()
        {
            PrivateFolders folders = PrivateFolders.Of(("<One>", User), ("<Two>", @"E:\Data"));

            Assert.Equal(@"<One>:\Data\x and <Two>\y", folders.Shorten(@"C:\Users\SomeonE:\Data\x and E:\Data\y"));
        }

        /// <summary>
        /// Windows names a folder with its drive or its place on a network. A name of
        /// letters alone has neither, and it must not stop the log from opening: it is
        /// looked for by its first letter.
        /// </summary>
        [Fact]
        public void A_folder_that_is_named_by_letters_alone_is_looked_for_by_its_first_letter()
        {
            PrivateFolders folders = PrivateFolders.Of(("<Games>", "Games"));

            Assert.Empty(folders.Unknown);
            Assert.Equal(@"<Games>\x and <Games>/y", folders.Shorten(@"Games\x and games/y"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void A_folder_that_Windows_did_not_name_is_listed_as_unknown_and_not_looked_for(string? folder)
        {
            PrivateFolders folders = PrivateFolders.Of(
                (PrivateFolders.UsersFolder, folder),
                (PrivateFolders.Documents, Papers));

            Assert.Equal(new[] { PrivateFolders.UsersFolder }, folders.Unknown);
            Assert.Equal(@"C:\Users\Someone\x.ini", folders.Shorten(@"C:\Users\Someone\x.ini"));
            Assert.Equal(@"<Documents>\a.log", folders.Shorten(Papers + @"\a.log"));
        }

        /// <summary>Documents can be a whole drive. Its path names nobody, and every path on that drive begins with it.</summary>
        [Theory]
        [InlineData(@"D:\")]
        [InlineData("D:")]
        [InlineData("D:/")]
        [InlineData(@"\")]
        public void A_folder_that_is_no_more_than_a_drive_is_known_and_not_looked_for(string drive)
        {
            PrivateFolders folders = PrivateFolders.Of((PrivateFolders.Documents, drive));

            Assert.Empty(folders.Unknown);
            Assert.Equal(@"D:\Game\Logs\a.log", folders.Shorten(@"D:\Game\Logs\a.log"));
        }

        [Fact]
        public void Two_names_for_one_folder_leave_the_one_that_was_declared_first()
        {
            PrivateFolders folders = PrivateFolders.Of(
                (PrivateFolders.UsersFolder, User),
                (PrivateFolders.Documents, User));

            Assert.Equal(@"%USERPROFILE%\a.log", folders.Shorten(User + @"\a.log"));
        }

        [Fact]
        public void With_no_folder_declared_every_text_stays_as_it_is()
        {
            string text = User + @"\a.log";

            Assert.Same(text, PrivateFolders.None.Shorten(text));
            Assert.Empty(PrivateFolders.None.Unknown);
        }

        [Fact]
        public void On_this_computer_Windows_names_every_folder_that_is_asked_for()
        {
            Assert.Empty(PrivateFolders.OnThisComputer().Unknown);
        }

        /// <summary>The environment's own variable for a folder is what the short name stands for.</summary>
        [Theory]
        [InlineData("USERPROFILE", PrivateFolders.UsersFolder)]
        [InlineData("APPDATA", PrivateFolders.RoamingAppData)]
        public void On_this_computer_a_path_into_the_users_own_folder_is_written_short(string variable, string writtenAs)
        {
            string? folder = Environment.GetEnvironmentVariable(variable);
            Assert.False(string.IsNullOrWhiteSpace(folder), "The environment has no variable " + variable + " to hold the folder against.");

            string written = PrivateFolders.OnThisComputer().Shorten("Loading config " + folder + @"\alsoft.ini...");

            Assert.True(
                written == "Loading config " + writtenAs + @"\alsoft.ini...",
                "A path into the folder that the variable " + variable + " names was not written as " + writtenAs + ".");
        }

        /// <summary>
        /// Windows keeps the place of Documents in the registry, under the name Personal,
        /// and may write it there with a variable of the environment in it.
        /// </summary>
        [Fact]
        public void On_this_computer_a_path_into_Documents_is_written_short()
        {
            string? kept = Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders", "Personal", null) as string;
            Assert.False(string.IsNullOrWhiteSpace(kept), "The registry does not say where Documents lies.");
            string documents = Environment.ExpandEnvironmentVariables(kept!);

            string written = PrivateFolders.OnThisComputer().Shorten("in '" + documents + @"\Game\Logs\a.log'");

            Assert.True(
                written == @"in '<Documents>\Game\Logs\a.log'",
                "A path into the folder that the registry names as Documents was not written as " + PrivateFolders.Documents + ".");
        }
    }
}
