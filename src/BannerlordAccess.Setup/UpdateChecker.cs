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

        /// <summary>
        /// True for an address that is a file on this computer (a path, or a file: address):
        /// a release kept in a folder, for checking one before it is published and for
        /// installing without an internet connection.
        /// </summary>
        private static bool IsLocalFile(string address, out string path)
        {
            path = string.Empty;
            if (Uri.TryCreate(address, UriKind.Absolute, out Uri? uri) && uri.IsFile)
            {
                path = uri.LocalPath;
                return true;
            }

            return false;
        }

        public static Release? FetchLatest(string feedUrl, out string? error)
        {
            error = null;
            try
            {
                if (IsLocalFile(feedUrl, out string feedFile))
                {
                    Release? local = ReleaseFeed.Parse(File.ReadAllText(feedFile));
                    if (local == null)
                    {
                        error = "The release description " + feedFile + " could not be read.";
                    }

                    return local;
                }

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

        /// <summary>
        /// The pauses before each further try of a download, in seconds: five tries in
        /// all, about half a minute of waiting. An antivirus needs that long to pass a
        /// program it has not seen before.
        /// </summary>
        private static readonly int[] RetryPausesSeconds = { 2, 4, 8, 16 };

        /// <summary>
        /// Downloads one file, whole or not at all. A download that ends short of the
        /// length the server announced, or breaks off, is tried again (an antivirus
        /// that holds an unknown program mid-stream does exactly that: in trials,
        /// local downloads of a freshly built program were cut
        /// short after a stall two and three times in a row before one came through).
        /// The last failure is thrown.
        /// </summary>
        public static void Download(string url, string destinationPath, Action<string>? report = null)
        {
            if (IsLocalFile(url, out string localFile))
            {
                File.Copy(localFile, destinationPath, overwrite: true);
                return;
            }

            Exception? last = null;
            for (int attempt = 0; attempt <= RetryPausesSeconds.Length; attempt++)
            {
                try
                {
                    DownloadOnce(url, destinationPath);
                    return;
                }
                catch (Exception exception) when (exception is HttpRequestException || exception is IOException
                    || exception is System.Threading.Tasks.TaskCanceledException)
                {
                    last = exception;
                    if (attempt < RetryPausesSeconds.Length)
                    {
                        report?.Invoke("The download was interrupted. Trying again.");
                        System.Threading.Thread.Sleep(TimeSpan.FromSeconds(RetryPausesSeconds[attempt]));
                    }
                }
            }

            throw new IOException(
                "The download kept breaking off (" + (last?.Message ?? "no reason given")
                + "). An antivirus program may be holding it; try again in a minute.", last);
        }

        private static void DownloadOnce(string url, string destinationPath)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("BannerlordAccess.Setup/0.1");
                client.Timeout = TimeSpan.FromMinutes(10);
                using (HttpResponseMessage response = client
                    .GetAsync(url, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult())
                {
                    response.EnsureSuccessStatusCode();
                    long? announced = response.Content.Headers.ContentLength;
                    long written;
                    using (Stream source = response.Content.ReadAsStreamAsync().GetAwaiter().GetResult())
                    using (FileStream target = File.Create(destinationPath))
                    {
                        source.CopyTo(target);
                        written = target.Length;
                    }

                    if (announced.HasValue && written != announced.Value)
                    {
                        throw new IOException("Only " + written + " of " + announced.Value + " bytes arrived.");
                    }
                }
            }
        }
    }
}
