using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace BannerlordAccess.Setup.Core
{
    /// <summary>
    /// One published release: the version tag, the mod's package (a zip of the Modules
    /// folders) and, as its own download, the setup program (round 95).
    /// </summary>
    public sealed class Release
    {
        public Release(string tag, string? name, string? zipName, string? zipUrl, string? setupUrl = null, string? zipSha256 = null, string? setupSha256 = null)
        {
            Tag = tag;
            Name = name;
            ZipName = zipName;
            ZipUrl = zipUrl;
            SetupUrl = setupUrl;
            ZipSha256 = zipSha256;
            SetupSha256 = setupSha256;
        }

        public string Tag { get; }

        public string? Name { get; }

        public string? ZipName { get; }

        public string? ZipUrl { get; }

        /// <summary>The setup program's own download, when the release carries one.</summary>
        public string? SetupUrl { get; }

        /// <summary>The SHA-256 GitHub published for the mod's package, in small letters; null when it sent none.</summary>
        public string? ZipSha256 { get; }

        /// <summary>The SHA-256 GitHub published for the setup program, in small letters; null when it sent none.</summary>
        public string? SetupSha256 { get; }
    }

    /// <summary>
    /// GitHub's "latest release" JSON (api.github.com/repos/{owner}/{repo}/releases/latest)
    /// read without any JSON library: the tag is the version, the first zip asset is the
    /// download. Version tags compare numerically part by part, with or without a
    /// leading v, so v0.1.10 is newer than v0.1.9.
    /// </summary>
    public static class ReleaseFeed
    {
        /// <summary>
        /// The setup program's file name, the same in every release, so one address always
        /// points at the newest: .../releases/latest/download/BannerlordAccess.Setup.exe.
        /// </summary>
        public const string SetupAssetName = "BannerlordAccess.Setup.exe";

        [DataContract]
        private sealed class ReleaseDto
        {
            [DataMember(Name = "tag_name")]
            public string? TagName { get; set; }

            [DataMember(Name = "name")]
            public string? Name { get; set; }

            [DataMember(Name = "assets")]
            public List<AssetDto>? Assets { get; set; }
        }

        [DataContract]
        private sealed class AssetDto
        {
            [DataMember(Name = "name")]
            public string? Name { get; set; }

            [DataMember(Name = "browser_download_url")]
            public string? Url { get; set; }

            /// <summary>GitHub's checksum of the file, written "sha256:" and the hex digits.</summary>
            [DataMember(Name = "digest")]
            public string? Digest { get; set; }
        }

        public static Release? Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || json.TrimStart().Length == 0 || json.TrimStart()[0] != '{')
            {
                return null;
            }

            try
            {
                var serializer = new DataContractJsonSerializer(typeof(ReleaseDto));
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    var dto = serializer.ReadObject(stream) as ReleaseDto;
                    if (dto?.TagName == null || dto.TagName.Length == 0)
                    {
                        return null;
                    }

                    AssetDto? zip = null;
                    AssetDto? setup = null;
                    if (dto.Assets != null)
                    {
                        foreach (AssetDto asset in dto.Assets)
                        {
                            if (asset.Name == null)
                            {
                                continue;
                            }

                            if (zip == null && asset.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                            {
                                zip = asset;
                            }
                            else if (setup == null && string.Equals(asset.Name, SetupAssetName, StringComparison.OrdinalIgnoreCase))
                            {
                                setup = asset;
                            }
                        }
                    }

                    return new Release(dto.TagName, dto.Name, zip?.Name, zip?.Url, setup?.Url, Sha256Of(zip?.Digest), Sha256Of(setup?.Digest));
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>The hex digits of a "sha256:" checksum, in small letters; null for none or another kind.</summary>
        private static string? Sha256Of(string? digest)
        {
            const string Prefix = "sha256:";
            if (digest == null || !digest.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            string hex = digest.Substring(Prefix.Length).Trim();
            return hex.Length == 0 ? null : hex.ToLowerInvariant();
        }

        /// <summary>Positive when left is newer than right, zero when equal, negative when older.</summary>
        public static int CompareVersions(string left, string right)
        {
            string[] a = Normalize(left).Split('.');
            string[] b = Normalize(right).Split('.');
            int length = Math.Max(a.Length, b.Length);
            for (int i = 0; i < length; i++)
            {
                string partA = i < a.Length ? a[i] : "0";
                string partB = i < b.Length ? b[i] : "0";
                bool numeric = int.TryParse(partA, out int numberA) & int.TryParse(partB, out int numberB);
                int comparison = numeric
                    ? numberA.CompareTo(numberB)
                    : string.Compare(partA, partB, StringComparison.OrdinalIgnoreCase);
                if (comparison != 0)
                {
                    return comparison;
                }
            }

            return 0;
        }

        private static string Normalize(string version)
        {
            string trimmed = version.Trim();
            if (trimmed.Length > 0 && (trimmed[0] == 'v' || trimmed[0] == 'V'))
            {
                trimmed = trimmed.Substring(1);
            }

            return trimmed;
        }
    }
}
