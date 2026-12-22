using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What the mod does as the campaign map puts up a notice (round 158). The game shows a
    /// picture and plays a short sound, and writes nothing into its message log.
    /// </summary>
    internal sealed class MapNoticeAnnouncer
    {
        private readonly LogService _log;

        internal MapNoticeAnnouncer(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <param name="notice">The notice that came.</param>
        /// <param name="fromALoad">Whether a load puts it up again: then it is no news.</param>
        internal void Came(MapNotice notice, bool fromALoad)
        {
            _log.Info(MapNoticeWords.LogLine(notice, fromALoad));
        }
    }
}
