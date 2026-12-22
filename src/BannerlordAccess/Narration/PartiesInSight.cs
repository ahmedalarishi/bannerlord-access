using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Says by itself, on the campaign map and in every menu that waits over it, that a party has
    /// come into sight (round 158, the owner's word): one short line, since the brackets have the
    /// troops and the way there. An enemy's line comes at once (<see cref="AnnouncementPriority.Warning"/>);
    /// the other types wait their turn, and each type is said where its option is on.
    ///
    /// It looks who is in sight in every frame. The game has an event for it, and that does not
    /// serve: it is raised for a new party before anyone can see it, and for the parties of a
    /// loaded game it is not raised at all (MobileParty.Initialize and IsVisible, read from the
    /// game's code, v1.5.7).
    ///
    /// Each party is said once. At the edge of sight one comes and goes many times, so it is new
    /// again only when it has been gone for a while of the campaign's time. That one is gone is said
    /// of the party the player follows only (<see cref="FollowedParty"/>).
    /// </summary>
    internal sealed class PartiesInSight
    {
        /// <summary>So many campaign hours out of sight, and a party is new again.</summary>
        internal const double HoursUntilNewAgain = 6;

        /// <summary>
        /// The campaign has to be free to go on for so long before the mod speaks. Between the menus
        /// of one encounter the map is bare for a moment.
        /// </summary>
        internal const float SecondsUntilItSpeaks = 0.5f;

        /// <summary>
        /// Lines about others come no closer than this. Near a busy town, in fast forward, they would
        /// come faster than a voice says them, and a line that waits long is no longer true.
        /// </summary>
        internal const float SecondsBetweenOthers = 3f;

        private readonly IScreenReaderService _screenReader;
        private readonly IMapSight _sight;
        private readonly Func<TimeKeysReach> _timeReach;
        private readonly Func<MapKeysReach> _reach;
        private readonly IGameLocation _location;
        private readonly Func<PartyType, bool> _isWanted;
        private readonly LogService _log;
        private readonly FollowedParty _followed;

        /// <summary>Who has been dealt with, by the game's id, with the campaign hour at which they were last in sight.</summary>
        private readonly Dictionary<string, double> _known = new Dictionary<string, double>(StringComparer.Ordinal);

        /// <summary>Others who came into sight and are not said yet.</summary>
        private readonly List<string> _others = new List<string>();

        /// <summary>Who is in sight in this frame, and the names of the enemies new in it. Kept only to spare the game new lists in every frame.</summary>
        private readonly List<string> _inSight = new List<string>();
        private readonly List<string> _enemies = new List<string>();

        private bool _hasLooked;
        private float _campaignGoesOnFor;
        private float _untilOthersAreSaid;

        /// <param name="timeReach">Whether the game takes its time keys now. It does on the open map and in every menu that waits, and there who comes is said.</param>
        /// <param name="reach">How far the map's keys reach now. That the party the player follows is lost is said where they are at the map.</param>
        /// <param name="isWanted">Whether the player wants to hear of a type of party. It is asked for each that comes.</param>
        /// <param name="choice">What the player chose last with the brackets, null for nothing.</param>
        public PartiesInSight(
            IScreenReaderService screenReader, IMapSight sight, Func<TimeKeysReach> timeReach, Func<MapKeysReach> reach,
            IGameLocation location, Func<PartyType, bool> isWanted, Func<MapChoice?> choice, LogService log)
        {
            _screenReader = screenReader ?? throw new ArgumentNullException(nameof(screenReader));
            _sight = sight ?? throw new ArgumentNullException(nameof(sight));
            _timeReach = timeReach ?? throw new ArgumentNullException(nameof(timeReach));
            _reach = reach ?? throw new ArgumentNullException(nameof(reach));
            _location = location ?? throw new ArgumentNullException(nameof(location));
            _isWanted = isWanted ?? throw new ArgumentNullException(nameof(isWanted));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _followed = new FollowedParty(screenReader, sight, choice);
        }

        /// <summary>A campaign's map comes up. Whoever is in sight there has not come into sight: the brackets list them.</summary>
        public void Forget()
        {
            _known.Clear();
            _others.Clear();
            _hasLooked = false;
            _followed.Rest();
        }

        public void Tick(float dt)
        {
            if (!_location.IsOnCampaignMap)
            {
                _campaignGoesOnFor = 0f;
                _followed.Rest();
                return;
            }

            try
            {
                Look(dt);
            }
            catch (Exception exception)
            {
                // A failure on every frame would flood the file.
                _log.ErrorOnce("Looking for parties that come into sight failed (further identical failures suppressed).", exception);
            }
        }

        private void Look(float dt)
        {
            double? hours = _sight.CampaignHours;
            if (hours == null)
            {
                return;
            }

            _inSight.Clear();
            _sight.CollectPartiesInSight(_inSight);
            ForgetWhoIsLongGone(hours.Value);

            // Under a menu that does not wait, on the map behind one (round 159), in a talk and on
            // another screen nothing is said. Who comes meanwhile stays unknown, and is said once
            // the campaign can go on again.
            _campaignGoesOnFor = _timeReach().TheGameTakesThem() ? _campaignGoesOnFor + dt : 0f;
            bool maySpeak = _campaignGoesOnFor >= SecondsUntilItSpeaks;

            _enemies.Clear();
            foreach (string id in _inSight)
            {
                if (_hasLooked && !_known.ContainsKey(id))
                {
                    if (!maySpeak)
                    {
                        continue;
                    }

                    Meet(id);
                }

                _known[id] = hours.Value;
            }

            _hasLooked = true;
            if (_enemies.Count > 0)
            {
                _screenReader.Announce(SightWords.InSight(_enemies, hostile: true), AnnouncementPriority.Warning);
            }

            if (_reach().IsAtTheMap())
            {
                _followed.Look(_inSight, dt);
            }
            else
            {
                _followed.Rest();
            }

            _untilOthersAreSaid -= dt;
            if (maySpeak && _untilOthersAreSaid <= 0f && _others.Count > 0)
            {
                SayTheOthers();
            }
        }

        private void ForgetWhoIsLongGone(double hours)
        {
            List<string>? gone = null;
            foreach (KeyValuePair<string, double> party in _known)
            {
                if (hours - party.Value > HoursUntilNewAgain)
                {
                    (gone ??= new List<string>()).Add(party.Key);
                }
            }

            gone?.ForEach(id => _known.Remove(id));
        }

        /// <summary>A party that has just come into sight. The members of an army are left out: the party that leads it stands for them.</summary>
        private void Meet(string id)
        {
            MapParty? met = _sight.DescribeParty(id);
            if (met == null || met.Value.IsInAnArmy || !_isWanted(met.Value.Type))
            {
                return;
            }

            if (met.Value.Type == PartyType.Enemy)
            {
                _enemies.Add(met.Value.Name);
            }
            else
            {
                _others.Add(id);
            }
        }

        private void SayTheOthers()
        {
            var names = new List<string>();
            foreach (string id in _others)
            {
                MapParty? party = _inSight.Contains(id) ? _sight.DescribeParty(id) : null;
                if (party != null)
                {
                    names.Add(party.Value.Name);
                }
            }

            _others.Clear();
            if (names.Count > 0)
            {
                _untilOthersAreSaid = SecondsBetweenOthers;
                _screenReader.Announce(SightWords.InSight(names, hostile: false), AnnouncementPriority.Normal);
            }
        }
    }
}
