using System;
using System.IO;
using System.Net;
using System.Net.Http;
using BannerlordAccess.Setup.Core;

namespace BannerlordAccess.Setup
{
    /// <summary>
    /// The update check against GitHub's releases: the latest release's tag is the
    /// newest version, its zip asset the download. GitHub answers 404 for a repository
    /// with no public releases, which the setup program reports as exactly that.
    /// </summary>
    internal static class UpdateChecker
    {
        public const string DefaultFeedUrl = "https://api.github.com/repos/ahmedalarishi/bannerlord-access/releases/latest";

        public static Release? FetchLatest(string feedUrl, out string? error)
        {
            error = null;
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("BannerlordAccess.Setup/0.1");
                    client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
                    client.Timeout = TimeSpan.FromSeconds(20);
                    using (HttpResponseMessage response = client.GetAsync(feedUrl).GetAwaiter().GetResult())
                    {
                        if (response.StatusCode == HttpStatusCode.NotFound)
                        {
                            error = "The update server has no public release yet.";
                            return null;
                        }

                        if (!response.IsSuccessStatusCode)
                        {
                            error = "The update server answered " + (int)response.StatusCode + " " + response.ReasonPhrase + ".";
                            return null;
                        }

                        string json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                        Release? release = ReleaseFeed.Parse(json);
                        if (release == null)
                        {
                            error = "The update server's answer could not be read.";
                        }

                        return release;
                    }
                }
            }
            catch (Exception exception)
            {
                error = "The update server could not be reached: " + exception.Message;
                return null;
            }
        }

        public static void Download(string url, string destinationPath)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("BannerlordAccess.Setup/0.1");
                client.Timeout = TimeSpan.FromMinutes(10);
                using (HttpResponseMessage response = client.GetAsync(url).GetAwaiter().GetResult())
                {
                    response.EnsureSuccessStatusCode();
                    using (Stream source = response.Content.ReadAsStreamAsync().GetAwaiter().GetResult())
                    using (FileStream target = File.Create(destinationPath))
                    {
                        source.CopyTo(target);
                    }
                }
            }
        }
    }
}
