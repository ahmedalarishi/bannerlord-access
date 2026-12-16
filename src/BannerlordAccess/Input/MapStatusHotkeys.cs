using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// On-demand campaign status keys, active on the campaign map and during character
    /// creation (the hero exists there, so cumulative attributes are readable while
    /// making story choices): the date and time, the gold and the party, the place, and the
    /// character's stats. Keys and location come through seams, so the table runs under the
    /// offline tests.
    /// </summary>
    internal sealed class MapStatusHotkeys
    {
        private readonly IScreenReaderService _screenReader;
        private readonly IGameLocation _location;
        private readonly FirstPressed _status;

        internal MapStatusHotkeys(
            ICampaignStatusProvider status, IScreenReaderService screenReader,
            KeyReader keys, IGameLocation location)
        {
            if (status == null)
            {
                throw new ArgumentNullException(nameof(status));
            }

            _screenReader = screenReader ?? throw new ArgumentNullException(nameof(screenReader));
            _location = location ?? throw new ArgumentNullException(nameof(location));
            _status = new FirstPressed(keys)
            {
                { MapActions.DateAndTime, () => Announce(status.ReadDateAndTime()) },
                { MapActions.Resources, () => Announce(status.ReadResources()) },
                { MapActions.WhereYouAre, () => Announce(status.ReadLocation()) },
                { MapActions.Character, () => Announce(status.ReadCharacterStats()) },
            };
        }

        public void Tick()
        {
            if (_location.IsOnCampaignMap || _location.IsInCharacterCreation)
            {
                _status.Act();
            }
        }

        private void Announce(string? text)
        {
            _screenReader.Announce(text ?? "Status not available.", AnnouncementPriority.Interrupt);
        }
    }
}
