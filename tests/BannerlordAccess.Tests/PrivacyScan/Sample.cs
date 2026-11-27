using System.Linq;
using System.Text;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// The planted findings these tests use, put together while the tests run. No file in
    /// the repository spells a token, an account folder or an address out, so the scanner
    /// stays quiet about its own tests.
    /// </summary>
    internal static class Sample
    {
        public const string Back = "\\";

        /// <summary>A drive path: Windows('E', "Library", "apps") is drive E, then the folders.</summary>
        public static string Windows(char drive, params string[] parts) => drive + ":" + Back + string.Join(Back, parts);

        /// <summary>The same path the way a JSON or C# string spells it, each backslash doubled.</summary>
        public static string Escaped(string path) => path.Replace(Back, Back + Back);

        /// <summary>The same path with forward slashes.</summary>
        public static string Forward(string path) => path.Replace(Back, "/");

        /// <summary>The shell's spelling of a drive path: a slash, the drive's letter, then the folders.</summary>
        public static string Shell(char drive, params string[] parts) => "/" + drive + "/" + string.Join("/", parts);

        public static string Profile(string account, params string[] more) =>
            Windows('C', new[] { "Users", account }.Concat(more).ToArray());

        public static string Home(string account, params string[] more) =>
            "/" + "home" + "/" + string.Join("/", new[] { account }.Concat(more));

        public static string Mail(string local, string domain) => local + "@" + domain;

        /// <summary>Letters and digits, never the same twice in a row, of exactly this length.</summary>
        public static string Mixed(int length)
        {
            const string alphabet = "aB3dE6gH9jK2mN5pQ8sT1vW4yZ7c";
            var text = new StringBuilder(length);
            for (int i = 0; i < length; i++)
            {
                text.Append(alphabet[(i * 5 + 3) % alphabet.Length]);
            }

            return text.ToString();
        }

        public static string Upper(int length) => Mixed(length).ToUpperInvariant();

        public static string Lower(int length) => Mixed(length).ToLowerInvariant();

        public static string GitHubToken => "gh" + "p_" + Mixed(36);

        public static string FineGrainedToken => "github" + "_pat_" + Mixed(30);

        public static string AnthropicKey => "sk" + "-ant-" + Mixed(40);

        public static string OpenAiKey => "sk" + "-proj-" + Mixed(40);

        public static string AwsKey => "AK" + "IA" + Upper(16);

        public static string GoogleKey => "AI" + "za" + Mixed(35);

        public static string SlackToken => "xo" + "xb-" + Mixed(24);

        public static string StripeKey => "sk" + "_live_" + Mixed(24);

        public static string NuGetKey => "oy" + "2" + Lower(43);

        public static string PrivateKeyHeader => "-----BEGIN RSA " + "PRIVATE KEY-----";

        public static string WebToken => "ey" + "J" + Mixed(12) + "." + "ey" + "J" + Mixed(20) + "." + Mixed(22);

        public static string SteamId => "7656" + "119" + "8012345678";

        public static string Sid => "S-1-5-" + "21-1234567890-2345678901-3456789012-1001";

        public static string Address(int a, int b, int c, int d) => a + "." + b + "." + c + "." + d;

        public static string CardAddress => string.Join(":", new[] { "3c", "52", "82", "a1", "0f", "9e" });

        public static string Share(string host, string share) => Back + Back + host + Back + share;
    }
}
