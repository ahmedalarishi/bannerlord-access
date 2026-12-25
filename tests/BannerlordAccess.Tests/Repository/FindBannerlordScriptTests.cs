using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// <c>tools/Find-Bannerlord.ps1</c> finds the game through Steam's own records, for the four
    /// scripts that load it (round 169). Here Steam is a few folders made for the test, and a
    /// stand-in answers in place of the registry: no test looks for the game on the computer it
    /// runs on. The folders lie in one whose name no code page holds whole, so a list that is
    /// read as anything but UTF-8 leads nowhere. One PowerShell process asks in every case, once
    /// for the class.
    /// </summary>
    public sealed class FindBannerlordScriptTests : IClassFixture<FindBannerlordScriptTests.Answers>
    {
        private const string Find = "Find-BannerlordFolder";
        private const string Resolve = "Resolve-BannerlordFolder";

        /// <summary>The three places in the registry that name Steam's folder, in the order in which they are asked.</summary>
        private const string OfTheUser = @"HKCU:\Software\Valve\Steam";
        private const string OfTheMachine = @"HKLM:\SOFTWARE\WOW6432Node\Valve\Steam";
        private const string OfTheMachineToo = @"HKLM:\SOFTWARE\Valve\Steam";

        /// <summary>The game's folder below a library.</summary>
        private const string Game = @"steamapps\common\Mount & Blade II Bannerlord";

        private const string NotFound = "THROWN: Bannerlord was not found through Steam. Pass -GameDir with the game's folder.";

        private readonly Answers _answers;

        public FindBannerlordScriptTests(Answers answers) => _answers = answers;

        /// <summary>What came back in one case.</summary>
        public sealed class Answer
        {
            internal Answer(string[] said, string[] asked)
            {
                Said = said;
                Asked = asked;
            }

            /// <summary>
            /// The folder, "nothing", or the error behind "THROWN: ". The scratch folder is written
            /// "SCRATCH", so nothing here goes through a code page on its way back.
            /// </summary>
            internal string[] Said { get; }

            /// <summary>The keys of the registry that were asked for, in order.</summary>
            internal string[] Asked { get; }
        }

        /// <summary>The cases, each asked once.</summary>
        public sealed class Answers
        {
            private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
                ?? throw new InvalidOperationException("The tests are not running inside the repository.");

            private readonly Dictionary<string, Answer> _answers = new Dictionary<string, Answer>();

            public Answers()
            {
                using var scratch = new ManyScriptsFolder("find-bannerlord");
                foreach (string library in new[] { "Library", "Steam of the user", "Steam of the machine", "Steam of the machine too" })
                {
                    File.WriteAllText(scratch.File(library, Program), string.Empty);
                }

                // The game was taken off this library: the folders on the way to its program are made, and no program.
                _ = scratch.File("Emptied", Program);

                // The list as Steam writes it: a path with its backslashes doubled, as UTF-8. The
                // last path ends with one, as that of a library does which is a whole drive.
                foreach (string steam in new[] { "Steam", "Steam [2]" })
                {
                    string[] libraries = { scratch.File(steam), scratch.File("Emptied"), NotThere, scratch.File("Library") + "\\" };
                    File.WriteAllText(
                        scratch.File(steam, "steamapps", "libraryfolders.vdf"),
                        "\"libraryfolders\"\n{\n" + string.Concat(libraries.Select((library, at) =>
                            "\t\"" + at + "\"\n\t{\n\t\t\"path\"\t\t\"" + library.Replace("\\", "\\\\") + "\"\n\t\t\"label\"\t\t\"\"\n\t}\n")) + "}\n",
                        new UTF8Encoding(false));
                }

                // Steam writes the user's key with forward slashes.
                string OfUser(string steam) => OfTheUser + "=SteamPath=" + scratch.File(steam).Replace('\\', '/');
                string OfMachine(string steam) => OfTheMachine + "=InstallPath=" + scratch.File(steam);
                string OfMachineToo(string steam) => OfTheMachineToo + "=InstallPath=" + scratch.File(steam);

                // name | function | the folder that is passed | the registry's keys, each with a value
                string[] cases =
                {
                    "a library|" + Find + "||" + OfUser("Steam"),
                    "Steam in brackets|" + Find + "||" + OfUser("Steam [2]"),
                    "all three keys|" + Find + "||" + OfMachineToo("Steam of the machine too") + "|" + OfMachine("Steam of the machine") + "|" + OfUser("Steam of the user"),
                    "both keys of the machine|" + Find + "||" + OfMachineToo("Steam of the machine too") + "|" + OfMachine("Steam of the machine"),
                    "the last key alone|" + Find + "||" + OfMachineToo("Steam of the machine too"),
                    "no key|" + Find + "||",
                    "no game|" + Find + "||" + OfUser("Emptied"),
                    "Steam on no drive|" + Find + "||" + OfTheUser + "=SteamPath=" + NotThere,
                    "resolve what Steam knows|" + Resolve + "||" + OfUser("Steam"),
                    "resolve without Steam|" + Resolve + "||",
                    "resolve with Steam on no drive|" + Resolve + "||" + OfTheUser + "=SteamPath=" + NotThere,
                    "resolve a folder|" + Resolve + "|" + scratch.File("Library", Game) + "\\|" + OfUser("Steam of the user"),
                    "resolve a folder without the game|" + Resolve + "|" + scratch.File("Emptied", Game) + "|" + OfUser("Steam of the user"),
                    "resolve a folder on no drive|" + Resolve + "|" + NotThere + "|" + OfUser("Steam of the user"),
                };
                foreach (ScriptDriver.Ended one in ScriptDriver.Run(
                    scratch,
                    "ask-all.ps1",
                    Driver,
                    cases,
                    Mark,
                    new Dictionary<string, string>
                    {
                        ["BLA_SCRIPT"] = Path.Combine(Root, "tools", "Find-Bannerlord.ps1"),
                        ["BLA_SCRATCH"] = scratch.Path,
                    },
                    120000,
                    "The script that finds the game, beside a stand-in for the registry"))
                {
                    string[] parts = one.Marked.Split('|');
                    _answers.Add(parts[0], new Answer(one.Said, parts[1].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)));
                }
            }

            internal Answer this[string name] => _answers[name];

            /// <summary>A folder on a drive that this computer does not have.</summary>
            internal static string NotThere { get; } =
                "ZYXWVUTSRQPONMLKJIHGFED".First(letter => DriveInfo.GetDrives().All(drive => char.ToUpperInvariant(drive.Name[0]) != letter)) + @":\Folder\Library";

            /// <summary>The game's program, below a library.</summary>
            private const string Program = Game + @"\bin\Win64_Shipping_Client\Bannerlord.exe";

            private const string Mark = "== asked: ";

            /// <summary>
            /// Loads the script as its four callers do, and stops at errors as they do. A function
            /// goes before a command of the same name, so the script asks the stand-in where it
            /// means the registry. A key that is not there is an error, as the registry has it.
            /// </summary>
            private const string Driver = @"$ErrorActionPreference = 'Stop'
$asked = @()
$registry = @{}
function Get-ItemProperty {
    [CmdletBinding()]
    param([string]$Path)
    $script:asked += $Path
    if ($script:registry.ContainsKey($Path)) { [pscustomobject]$script:registry[$Path] }
    else { Write-Error ""There is no key $Path."" }
}
. $env:BLA_SCRIPT *>&1
'== asked: loading|' + ($asked -join ',')
foreach ($line in [System.IO.File]::ReadAllLines($env:BLA_CASES)) {
    $name, $function, $folder, $keys = $line -split '\|'
    $asked = @()
    $registry = @{}
    foreach ($entry in @($keys | Where-Object { $_ })) {
        $key, $value, $where = $entry -split '=', 3
        $registry[$key] = @{ $value = $where }
    }
    $answer = try { & $function $folder } catch { 'THROWN: ' + $_ }
    if ($null -eq $answer) { 'nothing' } else { ([string]$answer).Replace($env:BLA_SCRATCH, 'SCRATCH') }
    '== asked: ' + $name + '|' + ($asked -join ',')
}
exit 0
";
        }

        /// <summary>Holds what came back in a case, and which keys of the registry were asked for on the way.</summary>
        private void AssertAnswer(string name, string expected, params string[] asked)
        {
            Answer answer = _answers[name];
            Assert.Equal(new[] { expected }, answer.Said);
            Assert.Equal(asked, answer.Asked);
        }

        [Fact]
        public void As_it_is_loaded_it_says_nothing_and_asks_for_nothing()
        {
            Assert.Empty(_answers["loading"].Said);
            Assert.Empty(_answers["loading"].Asked);
        }

        /// <summary>
        /// The list names Steam's own folder, a library that holds the game's folders without its
        /// program, one on a drive that is not there, and the one that holds the game.
        /// </summary>
        [Fact]
        public void The_game_is_in_the_library_that_holds_its_program()
        {
            AssertAnswer("a library", @"SCRATCH\Library\" + Game, OfTheUser);
        }

        /// <summary>PowerShell's own commands read brackets in a path as a pattern, which this folder does not fit.</summary>
        [Fact]
        public void The_list_is_read_in_a_folder_of_Steams_whose_name_holds_brackets()
        {
            AssertAnswer("Steam in brackets", @"SCRATCH\Library\" + Game, OfTheUser);
        }

        /// <summary>Each of the three Steam folders here holds the game itself and has no list, so the answer tells which key was taken.</summary>
        [Theory]
        [InlineData("all three keys", "Steam of the user", 1)]
        [InlineData("both keys of the machine", "Steam of the machine", 2)]
        [InlineData("the last key alone", "Steam of the machine too", 3)]
        public void Steams_folder_is_what_the_first_key_with_a_value_names_and_it_is_a_library_too(string name, string steam, int asked)
        {
            AssertAnswer(name, @"SCRATCH\" + steam + "\\" + Game, new[] { OfTheUser, OfTheMachine, OfTheMachineToo }.Take(asked).ToArray());
        }

        [Fact]
        public void Where_Steam_is_not_there_or_has_no_game_nothing_comes_back()
        {
            AssertAnswer("no key", "nothing", OfTheUser, OfTheMachine, OfTheMachineToo);
            AssertAnswer("no game", "nothing", OfTheUser);
        }

        [Fact]
        public void A_script_that_was_given_no_folder_gets_the_one_that_Steam_knows()
        {
            AssertAnswer("resolve what Steam knows", @"SCRATCH\Library\" + Game, OfTheUser);
        }

        [Fact]
        public void A_script_that_was_given_no_folder_stops_with_what_to_do_where_Steam_knows_none()
        {
            AssertAnswer("resolve without Steam", NotFound, OfTheUser, OfTheMachine, OfTheMachineToo);
        }

        /// <summary>The registry names Steam's folder also while the drive that holds it is not there. PowerShell's own commands stop at such a drive with an error that tells nobody what to do.</summary>
        [Fact]
        public void Where_Steams_own_drive_is_not_there_the_game_is_not_found_and_a_script_stops_with_what_to_do()
        {
            AssertAnswer("Steam on no drive", "nothing", OfTheUser);
            AssertAnswer("resolve with Steam on no drive", NotFound, OfTheUser);
        }

        [Fact]
        public void A_folder_that_was_given_is_taken_as_it_is_and_Steam_is_not_asked()
        {
            AssertAnswer("resolve a folder", @"SCRATCH\Library\" + Game + "\\");
        }

        /// <summary>Steam knows the game in both cases here: a folder that was given wrong is not passed over for that one.</summary>
        [Fact]
        public void A_folder_that_was_given_without_the_game_in_it_stops_the_script_and_is_named()
        {
            AssertAnswer("resolve a folder without the game", @"THROWN: Bannerlord is not at 'SCRATCH\Emptied\" + Game + "'. Pass -GameDir with the game's folder.");
            AssertAnswer("resolve a folder on no drive", "THROWN: Bannerlord is not at '" + Answers.NotThere + "'. Pass -GameDir with the game's folder.");
        }
    }
}
