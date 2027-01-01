using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.PrivacyScan.Core;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// Every rule of the catalog against a planted finding it must report and against the
    /// look-alikes it must leave alone: a checker is trusted only after it has been seen to
    /// find a known hit.
    /// </summary>
    public class RuleCatalogTests
    {
        private static readonly TextScanner Scanner = new TextScanner(RuleCatalog.Standard);

        private static List<string> Found(string ruleId, string line)
        {
            return Scanner.ScanLine(line).Where(h => h.Rule.Id == ruleId).Select(h => h.Value).ToList();
        }

        private static List<string> RulesThatFire(string line)
        {
            return Scanner.ScanLine(line).Select(h => h.Rule.Id).ToList();
        }

        [Fact]
        public void RuleIdsAreUnique()
        {
            List<string> ids = RuleCatalog.Standard.Select(r => r.Id).Concat(RuleCatalog.FileNames.Select(r => r.Rule.Id)).ToList();

            Assert.Equal(ids.Count, ids.Distinct().Count());
        }

        [Fact]
        public void EveryRuleNamesAWordOrASignThatItsFindingsHold()
        {
            IEnumerable<Rule> own = new IdentityTerms("Marisol", Sample.Profile("Marisol"), "WORKBENCH-7Q", new[] { "Zub" }, new[] { "marisol-quint" }).ToRules();

            Assert.Empty(RuleCatalog.Standard.Concat(own).Where(rule => rule.LooksAtEveryLine).Select(rule => rule.Id));
        }

        // ---- Credentials -----------------------------------------------------------------

        [Fact]
        public void AGitHubTokenIsFound()
        {
            Assert.Equal(new[] { Sample.GitHubToken }, Found("github-token", "token: " + Sample.GitHubToken + " (pasted)"));
            Assert.Equal(new[] { Sample.FineGrainedToken }, Found("github-token", "export GH=" + Sample.FineGrainedToken));
        }

        [Fact]
        public void ATokenPrefixWithTooFewCharactersIsNotAToken()
        {
            Assert.Empty(Found("github-token", "the prefix gh" + "p_ and then " + Sample.Mixed(10)));
            Assert.Empty(Found("github-token", "gh" + "p_" + Sample.Mixed(12)));
        }

        [Fact]
        public void AnAnthropicKeyIsFiledUnderItsOwnRule()
        {
            string line = "ANTHROPIC_API_KEY=" + Sample.AnthropicKey;

            Assert.Equal(new[] { Sample.AnthropicKey }, Found("anthropic-key", line));
            Assert.Empty(Found("openai-key", line));
        }

        [Fact]
        public void OtherIssuersKeysAreFound()
        {
            Assert.Single(Found("openai-key", "key " + Sample.OpenAiKey));
            Assert.Single(Found("aws-access-key", "aws_access_key_id = " + Sample.AwsKey));
            Assert.Single(Found("google-api-key", "maps?key=" + Sample.GoogleKey + "&x=1"));
            Assert.Single(Found("slack-token", Sample.SlackToken));
            Assert.Single(Found("stripe-key", Sample.StripeKey));
            Assert.Single(Found("nuget-key", "nuget push -k " + Sample.NuGetKey));
            Assert.Single(Found("private-key", Sample.PrivateKeyHeader));
            Assert.Single(Found("web-token", "Cookie: session=" + Sample.WebToken));
        }

        [Fact]
        public void AWordThatOnlyContainsAKeyPrefixIsLeftAlone()
        {
            Assert.Empty(RulesThatFire("the task-" + Sample.Lower(40) + " ran"));
            Assert.Empty(RulesThatFire("MALAYSIA" + Sample.Upper(16)));
        }

        [Fact]
        public void APasswordInsideAWebAddressIsFound()
        {
            string password = Sample.Mixed(14);

            Assert.Equal(new[] { password }, Found("address-with-password", "git clone https://someone:" + password + "@host.invalid/a/b.git"));
        }

        [Fact]
        public void AWebAddressWithAPortOrAPlaceholderHasNoPassword()
        {
            Assert.Empty(Found("address-with-password", "http://localhost:8080/path@x"));
            Assert.Empty(Found("address-with-password", "https://user:password@host.invalid/"));
            Assert.Empty(Found("address-with-password", "https://user:${TOKEN}@host.invalid/"));
        }

        [Fact]
        public void AValueAssignedToASecretNameIsFound()
        {
            string value = Sample.Mixed(20);

            Assert.Equal(new[] { value }, Found("named-secret", "ApiKey = \"" + value + "\";"));
            Assert.Equal(new[] { value }, Found("named-secret", "\"client_secret\": \"" + value + "\","));
            Assert.Equal(new[] { value }, Found("named-secret", "password: '" + value + "'"));
        }

        [Fact]
        public void ABareValueAsSettingsFilesWriteItIsFoundToo()
        {
            string value = Sample.Mixed(24);

            Assert.Equal(new[] { value }, Found("named-secret", "API_KEY=" + value));
            Assert.Equal(new[] { value }, Found("named-secret", "  password: " + value));
            Assert.Equal(new[] { value }, Found("named-secret", "$env:GH_TOKEN = " + value + ";"));
        }

        [Fact]
        public void ProgramTextThatAssignsToASecretNameIsNotASecret()
        {
            Assert.Empty(Found("named-secret", "Token token = tokens[index + 1];"));
            Assert.Empty(Found("named-secret", "string apiKey = configuration1234567890.Value;"));
            Assert.Empty(Found("named-secret", "var secret = ComputeTheSecretFromInput42(bytes);"));
            Assert.Empty(Found("named-secret", "TokenCount = 1234567890123456;"));
            Assert.Empty(Found("named-secret", "password = Environment.GetEnvironmentVariable(name);"));
        }

        [Fact]
        public void AnOrdinaryStringAssignedToASecretNameIsNot()
        {
            Assert.Empty(Found("named-secret", "token = \"InitiateAllChat\";"));
            Assert.Empty(Found("named-secret", "const string TokenKind = \"str_inventory_weapon\";"));
            Assert.Empty(Found("named-secret", "password: \"" + Sample.Mixed(8) + "\""));
            Assert.Empty(Found("named-secret", "secret = \"{PLACEHOLDER_VALUE_1}\""));
        }

        [Fact]
        public void ACredentialInAnAuthorizationHeaderIsFound()
        {
            string credential = Sample.Mixed(30);

            Assert.Equal(new[] { credential }, Found("authorization-header", "Authorization: Bearer " + credential));
        }

        // ---- Personal data ----------------------------------------------------------------

        [Fact]
        public void AnAccountFolderGivesTheAccountName_InEverySpelling()
        {
            string path = Sample.Profile("Marisol", "Documents", "notes.txt");

            Assert.Equal(new[] { "marisol" }, Found("account-folder", "opened " + path));
            Assert.Equal(new[] { "marisol" }, Found("account-folder", "\"path\": \"" + Sample.Escaped(path) + "\""));
            Assert.Equal(new[] { "marisol" }, Found("account-folder", "\"" + Sample.Escaped(Sample.Escaped(path)) + "\""));
            Assert.Equal(new[] { "marisol" }, Found("account-folder", Sample.Forward(path)));
            Assert.Equal(new[] { "marisol" }, Found("account-folder", "cd " + Sample.Shell('c', "Users", "Marisol", "src")));
        }

        [Fact]
        public void AnAccountNameEndsWhereItsQuotingEnds()
        {
            Assert.Equal(new[] { "marisol" }, Found("account-folder", "the folder `" + Sample.Profile("Marisol") + "`."));
            Assert.Equal(new[] { "marisol" }, Found("account-folder", "(see " + Sample.Profile("Marisol") + ")"));
        }

        [Fact]
        public void AccountFoldersThatNameNobodyAreLeftAlone()
        {
            Assert.Empty(Found("account-folder", Sample.Profile("Public", "Desktop")));
            Assert.Empty(Found("account-folder", Sample.Profile("username", "AppData")));
            Assert.Empty(Found("account-folder", Sample.Windows('C', "Users", "%USERNAME%", "AppData")));
            Assert.Empty(Found("account-folder", Sample.Windows('C', "Users", "$env:USERNAME")));
            Assert.Empty(Found("account-folder", Sample.Windows('C', "Users", "{account}", "x")));
        }

        [Fact]
        public void AHomeFolderGivesTheAccountName()
        {
            Assert.Equal(new[] { "marisol" }, Found("home-folder", "export HOME=" + Sample.Home("marisol", "work")));
            Assert.Equal(new[] { "Marisol" }, Found("home-folder", "in /" + "Users" + "/Marisol/Library"));
        }

        [Fact]
        public void AWebAddressPathIsNotAHomeFolder()
        {
            Assert.Empty(Found("home-folder", "https://site.invalid" + Sample.Home("marisol")));
            Assert.Empty(Found("home-folder", Sample.Home("runner", "work")));
            // The Windows spellings belong to the account-folder rule alone.
            Assert.Empty(Found("home-folder", Sample.Forward(Sample.Profile("Marisol"))));
            Assert.Empty(Found("home-folder", Sample.Shell('c', "Users", "Marisol")));
        }

        [Fact]
        public void AnEmailAddressIsFound_LowerCased()
        {
            Assert.Equal(new[] { Sample.Mail("marisol.q", "mailbox.io") }, Found("email", "Write to <" + Sample.Mail("Marisol.Q", "Mailbox.io") + ">."));
        }

        [Fact]
        public void AddressesThatArePublicByDesignOrReachNobodyAreLeftAlone()
        {
            Assert.Empty(Found("email", Sample.Mail("12345+someone", "users.noreply.github.com")));
            Assert.Empty(Found("email", Sample.Mail("noreply", "anthropic.com")));
            Assert.Empty(Found("email", "git clone " + Sample.Mail("git", "github.com") + ":owner/repo.git"));
            Assert.Empty(Found("email", Sample.Mail("someone", "example.com")));
            Assert.Empty(Found("email", Sample.Mail("someone", "mail.test")));
            Assert.Empty(Found("email", "the image " + Sample.Mail("icon", "2x.png")));
        }

        [Fact]
        public void ASteamIdIsFound_ButNotTheNumberIdsAreCountedFrom()
        {
            Assert.Equal(new[] { Sample.SteamId }, Found("steam-id", "profiles/" + Sample.SteamId + "/"));
            Assert.Empty(Found("steam-id", "accountId = id64 - 7656" + "1197960265728"));
        }

        [Fact]
        public void ASteamAccountNumberInAUserdataPathIsFound()
        {
            Assert.Equal(new[] { "123456789" }, Found("steam-account-folder", "Steam" + Sample.Back + "userdata" + Sample.Back + "123456789" + Sample.Back + "config"));
            Assert.Empty(Found("steam-account-folder", "userdata" + Sample.Back + "{accountId}" + Sample.Back + "config"));
        }

        [Fact]
        public void AWindowsAccountIdentifierIsFound()
        {
            Assert.Equal(new[] { Sample.Sid }, Found("windows-sid", "owner " + Sample.Sid + "."));
        }

        // ---- One machine's layout ----------------------------------------------------------

        [Fact]
        public void AMachineFolderIsReportedByItsDriveAndFirstFolder()
        {
            string expected = Sample.Windows('E', "GameLibrary");

            Assert.Equal(new[] { expected }, Found("machine-folder", "at " + Sample.Windows('E', "GameLibrary", "apps", "common", "A Game") + "."));
            Assert.Equal(new[] { expected }, Found("machine-folder", "\"" + Sample.Escaped(Sample.Windows('e', "GameLibrary", "apps")) + "\""));
            Assert.Equal(new[] { expected }, Found("machine-folder", "cd \"" + Sample.Shell('e', "GameLibrary", "apps", "common") + "\""));
            Assert.Equal(new[] { expected }, Found("machine-folder", "ls /mnt" + Sample.Shell('e', "GameLibrary", "apps")));
            Assert.Equal(new[] { expected }, Found("machine-folder", Sample.Forward(Sample.Windows('e', "GameLibrary", "apps"))));
        }

        [Fact]
        public void FoldersEveryMachineHasAndTextThatOnlyLooksLikeADriveAreLeftAlone()
        {
            Assert.Empty(Found("machine-folder", Sample.Windows('C', "Program Files (x86)", "Steam")));
            Assert.Empty(Found("machine-folder", Sample.Windows('C', "Windows", "System32")));
            Assert.Empty(Found("machine-folder", Sample.Windows('C', "...")));
            Assert.Empty(Found("machine-folder", "https://x/Banner/setup.exe"));
            Assert.Empty(Found("machine-folder", "\"Press G:" + Sample.Back + "nNext line\""));
            // An account folder is the account-folder rule's, once.
            Assert.Empty(Found("machine-folder", Sample.Profile("Marisol", "x")));
            Assert.Empty(Found("machine-folder", "keys J/L/I/K/H and a/b/c"));
        }

        [Fact]
        public void ACloudFolderIsReportedWithTheFolderInsideIt()
        {
            Assert.Equal(new[] { "OneDrive" + Sample.Back + "Papers" }, Found("cloud-folder", "in One" + "Drive" + Sample.Back + "Papers" + Sample.Back + "x.txt"));
            Assert.Equal(
                new[] { "OneDrive - Some Company" + Sample.Back + "Files" },
                Found("cloud-folder", "One" + "Drive - Some Company" + Sample.Back + "Files" + Sample.Back + "x"));
            Assert.Empty(Found("cloud-folder", "%One" + "Drive%" + Sample.Back + "Papers"));
        }

        [Fact]
        public void ANetworkShareGivesItsHost()
        {
            Assert.Equal(new[] { "fileserver" }, Found("network-share", "copy to " + Sample.Share("FileServer", "builds")));
            Assert.Equal(new[] { "fileserver" }, Found("network-share", "\"" + Sample.Escaped(Sample.Share("FileServer", "builds")) + "\""));
        }

        [Fact]
        public void ADoubledBackslashInsideADrivePathIsNotAShare()
        {
            Assert.Empty(Found("network-share", "\"" + Sample.Escaped(Sample.Profile("Marisol", "x")) + "\""));
            Assert.Empty(Found("network-share", "\"" + Sample.Escaped(Sample.Escaped(Sample.Profile("Marisol", "x"))) + "\""));
        }

        [Fact]
        public void ANetworkAddressIsFound()
        {
            Assert.Equal(new[] { Sample.Address(192, 168, 1, 20) }, Found("ip-address", "the server at " + Sample.Address(192, 168, 1, 20) + " answered"));
            Assert.Equal(new[] { Sample.Address(5, 62, 14, 9) }, Found("ip-address", "from " + Sample.Address(5, 62, 14, 9)));
        }

        [Fact]
        public void VersionNumbersAndAddressesOfNoMachineAreLeftAlone()
        {
            Assert.Empty(Found("ip-address", "Harmony, version " + Sample.Address(2, 4, 2, 248)));
            Assert.Empty(Found("ip-address", "AssemblyVersion(\"" + Sample.Address(1, 0, 0, 0) + "\")"));
            Assert.Empty(Found("ip-address", "v" + Sample.Address(2, 4, 2, 248)));
            Assert.Empty(Found("ip-address", Sample.Address(127, 0, 0, 1)));
            Assert.Empty(Found("ip-address", "build " + Sample.Address(1, 5, 7, 125) + "802"));
        }

        [Fact]
        public void ANetworkCardAddressIsFound_AndATimeOfDayIsNot()
        {
            Assert.Equal(new[] { Sample.CardAddress }, Found("network-card-address", "ether " + Sample.CardAddress.ToUpperInvariant()));
            Assert.Equal(new[] { Sample.CardAddress.Replace(':', '-') }, Found("network-card-address", Sample.CardAddress.Replace(':', '-')));
            Assert.Empty(Found("network-card-address", "2026-11-27 04:38:48.798"));
            // Two times of day joined by a dash: six pairs of digits, two kinds of separator.
            Assert.Empty(Found("network-card-address", "between 10:18:31-10:18:45 and later"));
        }

        // ---- Nothing private -----------------------------------------------------------------

        [Theory]
        [InlineData("public static string Title => \"Main menu\";")]
        [InlineData("Shift+G is the map click; F1 to F4 read the status.")]
        [InlineData("see docs/CODE-MAP.md and src/BannerlordAccess/SubModule.cs:42")]
        [InlineData("https://github.com/some-owner/some-repo/releases/latest/download/Setup.exe")]
        [InlineData("%LOCALAPPDATA%\\BannerlordAccess\\Setup\\tolk-1.0")]
        [InlineData("Modules\\BannerlordAccess\\bin\\Win64_Shipping_Client\\BannerlordAccess.dll")]
        [InlineData("2026-11-26 13:27:08.412 [Debug  ] Spoke [Normal]: Loading.")]
        [InlineData("<PackageReference Include=\"xunit\" Version=\"2.9.2\" />")]
        public void OrdinaryProjectTextRaisesNothing(string line)
        {
            Assert.Empty(RulesThatFire(line));
        }

        // ---- File names ------------------------------------------------------------------------

        [Theory]
        [InlineData("certs/server.pfx", "key-file")]
        [InlineData(".env", "key-file")]
        [InlineData("deploy/.env.production", "key-file")]
        [InlineData("keys/id_ed25519", "key-file")]
        [InlineData(".claude/settings.local.json", "local-settings-file")]
        [InlineData("src/App/App.csproj.user", "local-settings-file")]
        [InlineData("logs/session.log", "local-settings-file")]
        [InlineData(".vscode/settings.json", "editor-state-file")]
        public void FilesThatArePrivateByTheirNameAreRecognised(string path, string ruleId)
        {
            List<string> matched = RuleCatalog.FileNames.Where(r => r.Matches(path)).Select(r => r.Rule.Id).ToList();

            Assert.Equal(new[] { ruleId }, matched);
        }

        [Theory]
        [InlineData("src/Program.cs")]
        [InlineData("docs/environment.md")]
        [InlineData("tools/keys.md")]
        [InlineData("src/Input/Key.cs")]
        [InlineData("src/Services/LogService.cs")]
        public void OrdinaryFileNamesAreNot(string path)
        {
            Assert.DoesNotContain(RuleCatalog.FileNames, r => r.Matches(path));
        }
    }
}
