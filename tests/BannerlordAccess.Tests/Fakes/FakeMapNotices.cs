using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The notices of a campaign map, set by the test. Each has a picture of its own, by which it is known again.</summary>
    internal sealed class FakeMapNotices : IMapNotices
    {
        private List<MapNotice> _onTheMap = new List<MapNotice>();

        /// <summary>Whether the game's notices can be read at all.</summary>
        public bool CanBeRead { get; set; } = true;

        /// <summary>Whether the game does what it is asked: a click, or putting one away.</summary>
        public bool TheGameActs { get; set; } = true;

        /// <summary>The titles of the notices that were opened.</summary>
        public List<string> Opened { get; } = new List<string>();

        /// <summary>The titles of the notices that were put away.</summary>
        public List<string> PutAwayOnes { get; } = new List<string>();

        /// <summary>What the game does as a notice is opened or put away.</summary>
        public Action? Then { get; set; }

        /// <summary>A notice comes: the newest one stands first.</summary>
        public MapNotice Add(string kind, string title, string text)
        {
            var notice = new MapNotice(kind, title, text) { Item = new object() };
            _onTheMap.Insert(0, notice);
            return notice;
        }

        /// <summary>A notice goes, as the game takes one away by itself.</summary>
        public void End(MapNotice notice) => _onTheMap = _onTheMap.Where(other => other.Item != notice.Item).ToList();

        /// <summary>Read anew at each call, as the game's are: the same pictures, and never the same objects of the mod's.</summary>
        public IReadOnlyList<MapNotice>? Standing() => !CanBeRead ? null : _onTheMap.Select(notice => new MapNotice(notice.Kind, notice.Title, notice.Text)
        {
            Item = notice.Item,
            HasToBeOpened = notice.HasToBeOpened,
            HasNoClick = notice.HasNoClick,
            IsUnderAMenu = notice.IsUnderAMenu,
            IsWithoutAKingdom = notice.IsWithoutAKingdom,
            PlaceId = notice.PlaceId,
        }).ToList();

        public bool Open(MapNotice notice) => Act(notice, Opened);

        public bool PutAway(MapNotice notice)
        {
            if (!Act(notice, PutAwayOnes))
            {
                return false;
            }

            End(notice);
            return true;
        }

        private bool Act(MapNotice notice, List<string> done)
        {
            if (!TheGameActs || !_onTheMap.Exists(other => other.Item == notice.Item))
            {
                return false;
            }

            done.Add(notice.Title);
            Then?.Invoke();
            return true;
        }
    }
}
