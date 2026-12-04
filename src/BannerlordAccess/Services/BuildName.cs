using System;
using System.Collections.Generic;
using System.Globalization;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The name of a build for the log (round 115): its version, the commit it was built
    /// from, and when its library was written. The version comes from the assembly's
    /// informational version, which the .NET SDK writes as "0.1.0+" and the commit. A
    /// report from the game is held against the build it was made with, and a deploy in the
    /// middle of a round carries changes no commit has yet: the time tells those apart.
    /// </summary>
    internal static class BuildName
    {
        private const int CommitLength = 7;

        public static string Of(string? informationalVersion, DateTime? written)
        {
            var parts = new List<string>();
            string text = (informationalVersion ?? string.Empty).Trim();
            int plus = text.IndexOf('+');
            string version = plus < 0 ? text : text.Substring(0, plus);
            parts.Add(version.Length == 0 ? "an unnamed build" : version);

            string commit = plus < 0 ? string.Empty : text.Substring(plus + 1);
            if (commit.Length > 0)
            {
                parts.Add("commit " + commit.Substring(0, Math.Min(CommitLength, commit.Length)));
            }

            if (written != null)
            {
                parts.Add("built " + written.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            }

            return string.Join(", ", parts);
        }
    }
}
