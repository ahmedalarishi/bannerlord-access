using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What the mod does as the campaign map puts up a notice (round 158). The game shows a
    /// picture and plays a short sound; its text comes only with the mouse over it. The mod
    /// writes each into its log, and says those that no other line tells, in their turn. Nothing
    /// but a key cuts one off, as no other line would bring it again.
    /// </summary>
    internal sealed class MapNoticeAnnouncer
    {
        private readonly IScreenReaderService _screenReader;
        private readonly LogService _log;

        internal MapNoticeAnnouncer(IScreenReaderService screenReader, LogService log)
        {
            _screenReader = screenReader ?? throw new ArgumentNullException(nameof(screenReader));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>
        /// After a load: how many notices stand on the map, and the key that opens their list, in
        /// one line behind the map's first. Nothing where there is none.
        /// </summary>
        /// <param name="isInAnArmy">Whether the key opens the army's panel too, by way of a short list (round 160).</param>
        internal void SayHowMany(IMapNotices onTheMap, KeyBindings keys, bool isInAnArmy)
        {
            string howMany = MapNoticeWords.HowMany(onTheMap.Standing()?.Count ?? 0, keys, isInAnArmy);
            if (howMany.Length > 0)
            {
                _screenReader.Announce(howMany, AnnouncementPriority.High);
            }
        }

        /// <param name="notice">The notice that came.</param>
        /// <param name="fromALoad">Whether a load puts it up again: then it is no news.</param>
        internal void Came(MapNotice notice, bool fromALoad)
        {
            _log.Info(MapNoticeWords.LogLine(notice, fromALoad));
            if (!fromALoad && MapNoticeKinds.Of(notice.Kind).IsSaid)
            {
                _screenReader.Announce(MapNoticeWords.Line(notice), AnnouncementPriority.High);
            }
        }
    }
}
