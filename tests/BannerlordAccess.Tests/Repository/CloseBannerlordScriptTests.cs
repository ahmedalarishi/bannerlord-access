using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// <c>tools/Close-Bannerlord.ps1</c> decides how the game leaves at the end of a check start
    /// (round 169): whether it was there to be asked, whether it left, and whether it has to be
    /// ended by force. Whatever touches a program is handed in, and here each of those is a
    /// stand-in that only writes down that it was called. The file is loaded alone, without the
    /// script that uses it, and only once it was read and calls nothing but what it is handed.
    /// So no test comes near a game that somebody plays on the computer it runs on, also not on
    /// the day on which the file is changed to reach for one. One PowerShell process takes all
    /// the cases, once for the class.
    /// </summary>
    public sealed class CloseBannerlordScriptTests : IClassFixture<CloseBannerlordScriptTests.Closes>
    {
        private readonly Closes _closes;

        public CloseBannerlordScriptTests(Closes closes) => _closes = closes;

        /// <summary>What came back in one case.</summary>
        public sealed class Close
        {
            internal Close(string count, string cleanly, string did, string[] said)
            {
                Count = count;
                Cleanly = cleanly;
                Did = did;
                Said = said;
            }

            /// <summary>How many things came back. What a step gives back itself is none of them.</summary>
            internal string Count { get; }

            /// <summary>"True" or "False", as PowerShell writes it.</summary>
            internal string Cleanly { get; }

            /// <summary>The steps that were taken, in order, each with what it was handed.</summary>
            internal string Did { get; }

            /// <summary>What there is to say.</summary>
            internal string[] Said { get; }
        }

        /// <summary>The cases, each taken once.</summary>
        public sealed class Closes
        {
            private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
                ?? throw new InvalidOperationException("The tests are not running inside the repository.");

            private readonly Dictionary<string, Close> _closes = new Dictionary<string, Close>();
            private readonly Dictionary<string, string[]> _before = new Dictionary<string, string[]>();

            public Closes()
            {
                using var scratch = new ManyScriptsFolder("close-bannerlord");
                File.WriteAllText(scratch.File(ThePlantedFile), Planted, new UTF8Encoding(false));

                // name | whether the look finds a game | whether that game leaves when it is asked
                string[] cases = { "it leaves|there|leaves", "it stays|there|stays", "it is gone|gone|" };
                foreach (ScriptDriver.Ended one in ScriptDriver.Run(
                    scratch,
                    "close-all.ps1",
                    Driver,
                    cases,
                    Mark,
                    new Dictionary<string, string>
                    {
                        ["BLA_PLANTED"] = scratch.File(ThePlantedFile),
                        ["BLA_SCRIPT"] = Path.Combine(Root, "tools", TheFile),
                    },
                    120000,
                    "The script that decides how the game leaves, with stand-ins for each step"))
                {
                    string[] parts = one.Marked.Split('|');
                    if (parts.Length == 1)
                    {
                        _before.Add(parts[0], one.Said);
                    }
                    else
                    {
                        _closes.Add(parts[0], new Close(parts[1], parts[2], parts[3], one.Said));
                    }
                }
            }

            /// <summary>What came back in the case with this name. There is none where the file was not loaded.</summary>
            internal Close this[string name] =>
                _closes.TryGetValue(name, out Close? close)
                    ? close
                    : throw new InvalidOperationException("tools/Close-Bannerlord.ps1 was not loaded, because it calls more than what it is handed: " + string.Join(", ", CallsOf(TheFile)));

            /// <summary>What a file calls and names, by the driver's search.</summary>
            internal string[] CallsOf(string file) => _before["read " + file];

            /// <summary>What a file said as it was loaded. Nothing, too, where it was held back.</summary>
            internal string[] SaidByLoading(string file) => _before["loaded " + file];

            internal const string TheFile = "Close-Bannerlord.ps1";
            internal const string ThePlantedFile = "planted.ps1";

            private const string Mark = "== closed: ";

            /// <summary>
            /// A file that does what the real one must not, without harm: it calls a command by its
            /// name, one by a name that is put together, a file, a method and a type. Where it is
            /// loaded, it says so first.
            /// </summary>
            private const string Planted = @"'the planted file was loaded'
Get-Date
& ""Get-$what""
. $file
$one.Refresh()
[System.Environment]::NewLine
";

            /// <summary>
            /// Reads a file without running it: every command and script block that it calls, every
            /// method and every type. Only a file that calls nothing but the four steps is loaded,
            /// as the check start loads it. The planted file goes the same way first, and shows
            /// that such a file is held back. Then the real one decides in every case, by
            /// stand-ins. Those that have nothing to give back give something back all the same:
            /// it must not be taken for the answer.
            /// </summary>
            private const string Driver = @"$ErrorActionPreference = 'Stop'
function Find-Reach([System.Management.Automation.Language.Ast]$Code) {
    foreach ($node in $Code.FindAll({ $true }, $true)) {
        switch ($node.GetType().Name) {
            'CommandAst' { 'calls ' + $node.CommandElements[0].Extent.Text }
            'InvokeMemberExpressionAst' { 'method ' + $node.Member.Extent.Text }
            'TypeExpressionAst' { 'type ' + $node.TypeName.FullName }
        }
    }
}
$handed = 'calls $FindGame', 'calls $AskToClose', 'calls $HasLeft', 'calls $EndByForce'
foreach ($file in $env:BLA_PLANTED, $env:BLA_SCRIPT) {
    $tokens = $null
    $errors = $null
    $reach = @(Find-Reach ([System.Management.Automation.Language.Parser]::ParseFile($file, [ref]$tokens, [ref]$errors)))
    $reach
    '== closed: read ' + (Split-Path -Leaf $file)
    $loaded = -not ($reach | Where-Object { $handed -notcontains $_ })
    if ($loaded) { . $file *>&1 }
    '== closed: loaded ' + (Split-Path -Leaf $file)
}
if (-not $loaded) { exit 0 }
foreach ($line in [System.IO.File]::ReadAllLines($env:BLA_CASES)) {
    $name, $there, $leaves = $line -split '\|'
    $did = New-Object System.Collections.ArrayList
    $close = Close-Bannerlord `
        -FindGame { $null = $did.Add('look'); if ($there -eq 'there') { 'the stand-in' } } `
        -AskToClose { param($game) $null = $did.Add('ask ' + $game); 3 } `
        -HasLeft { param($game) $null = $did.Add('wait for ' + $game); $leaves -eq 'leaves' } `
        -EndByForce { param($game) $null = $did.Add('end ' + $game); 'ended' }
    $close.Says
    '== closed: ' + $name + '|' + @($close).Count + '|' + $close.Cleanly + '|' + ($did -join ', ')
}
exit 0
";
        }

        private void AssertClose(string name, bool cleanly, string did, string says)
        {
            Close close = _closes[name];
            Assert.Equal(new[] { says }, close.Said);
            Assert.Equal(did, close.Did);
            Assert.Equal(cleanly ? "True" : "False", close.Cleanly);
            Assert.Equal("1", close.Count);
        }

        [Fact]
        public void A_game_that_leaves_when_it_is_asked_closed_cleanly()
        {
            AssertClose("it leaves", true, "look, ask the stand-in, wait for the stand-in", "The game closed by itself when asked.");
        }

        [Fact]
        public void A_game_that_does_not_leave_is_ended_by_force_and_did_not_close_cleanly()
        {
            AssertClose(
                "it stays",
                false,
                "look, ask the stand-in, wait for the stand-in, end the stand-in",
                "The game did NOT close when asked, and was ended by force: its next start will ask about safe mode.");
        }

        /// <summary>
        /// The game reached the main menu and ended by itself, by a fault for example, before
        /// anybody asked it to. Nobody closed it, so nothing is known of how it closes.
        /// </summary>
        [Fact]
        public void A_game_that_is_gone_when_it_is_to_be_closed_did_not_close_cleanly()
        {
            AssertClose("it is gone", false, "look", "The game was NOT there to be closed: it had ended by itself, or it never came up.");
        }

        [Fact]
        public void The_file_calls_what_it_is_handed_and_nothing_else()
        {
            Assert.Equal(new[] { "calls $FindGame", "calls $AskToClose", "calls $HasLeft", "calls $EndByForce" }, _closes.CallsOf(Closes.TheFile));
            Assert.Empty(_closes.SaidByLoading(Closes.TheFile));
        }

        /// <summary>
        /// The search finds each way to reach for something, and a file in which it finds one is
        /// never run. Without that, the tests would run whatever the file calls by itself once
        /// before they turn red.
        /// </summary>
        [Fact]
        public void A_file_that_calls_something_by_itself_is_not_loaded()
        {
            Assert.Equal(
                new[] { "calls Get-Date", "calls \"Get-$what\"", "calls $file", "method Refresh", "type System.Environment" },
                _closes.CallsOf(Closes.ThePlantedFile));
            Assert.Empty(_closes.SaidByLoading(Closes.ThePlantedFile));
        }
    }
}
