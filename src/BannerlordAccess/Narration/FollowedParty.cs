using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Says once that the party the player follows is out of sight (round 158, the owner's word): the
    /// one their own party rides after, or the one they chose last with the brackets. No other party
    /// is said to leave, since most that come into sight leave it again.
    ///
    /// Whoever goes while the map is not the player's, under a menu, in a talk or in a battle, is not
    /// said: that is how most chases end well.
    /// </summary>
    internal sealed class FollowedParty
    {
        /// <summary>
        /// At the edge of sight a party comes and goes, so the chosen one has to be gone for so long.
        /// The one that is chased needs no such wait: the game itself gives the chase up.
        /// </summary>
        internal const float SecondsUntilLost = 1f;

        private readonly IScreenReaderService _screenReader;
        private readonly IMapSight _sight;
        private readonly Func<MapChoice?> _choice;

        private string? _chased;
        private string? _chasedName;
        private MapChoice? _watched;
        private bool _wasInSight;
        private float _goneFor;

        public FollowedParty(IScreenReaderService screenReader, IMapSight sight, Func<MapChoice?> choice)
        {
            _screenReader = screenReader ?? throw new ArgumentNullException(nameof(screenReader));
            _sight = sight ?? throw new ArgumentNullException(nameof(sight));
            _choice = choice ?? throw new ArgumentNullException(nameof(choice));
        }

        /// <summary>The map is not the player's now: whoever is gone when it is theirs again was not lost.</summary>
        public void Rest()
        {
            _chased = null;
            _watched = null;
        }

        /// <summary>One frame of the map while it is the player's.</summary>
        public void Look(ICollection<string> inSight, float dt)
        {
            LookForTheChased(inSight);
            LookForTheChosen(inSight, dt);
        }

        /// <summary>
        /// The player's own party stands still from the moment the game gives the chase up, so it is
        /// said then. The name is asked for as the chase begins: a party that is no more has none.
        /// </summary>
        private void LookForTheChased(ICollection<string> inSight)
        {
            string? before = _chased;
            string? name = _chasedName;
            _chased = _sight.ChasedPartyId;
            if (_chased == before)
            {
                return;
            }

            _chasedName = _chased == null ? null : _sight.DescribeParty(_chased)?.Name;
            if (before == null || name == null || inSight.Contains(before))
            {
                return;
            }

            MapChoice? choice = _choice();
            if (choice?.Destination.PartyId != before)
            {
                Say(name);
            }
            else if (!choice.IsSaidToBeOutOfSight)
            {
                choice.IsSaidToBeOutOfSight = true;
                Say(name);
            }
        }

        private void LookForTheChosen(ICollection<string> inSight, float dt)
        {
            MapChoice? choice = _choice();
            if (choice != _watched)
            {
                _watched = choice;
                _wasInSight = false; // a quest's party can be chosen at any distance
            }

            if (choice?.Destination.PartyId == null || choice.IsSaidToBeOutOfSight)
            {
                return;
            }

            if (inSight.Contains(choice.Destination.PartyId))
            {
                _wasInSight = true;
                _goneFor = 0f;
                return;
            }

            _goneFor += dt;
            if (_wasInSight && _goneFor >= SecondsUntilLost)
            {
                choice.IsSaidToBeOutOfSight = true;
                Say(choice.Destination.Name);
            }
        }

        /// <summary>Said once, so it waits its turn and an enemy's warning waits for it (<see cref="AnnouncementPriority.Warning"/>).</summary>
        private void Say(string name) => _screenReader.Announce(SightWords.OutOfSight(name), AnnouncementPriority.High);
    }
}
