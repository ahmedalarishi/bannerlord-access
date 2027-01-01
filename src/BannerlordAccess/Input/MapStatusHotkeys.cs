using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// On-demand campaign status keys on the campaign map: the date and time, the gold and the
    /// party, the place, and the character's stats. Keys and location come through seams, so
    /// the table runs under the offline tests.
    ///
    /// In character creation F4 reads the panel that adds up the choices, the screen's own
    /// summary, as F1 does there through the screen (round 150, the owner's choice). Read from
    /// the game's code, v1.5.7: the game keeps the hero at 2 in every attribute until creation
    /// ends, so the hero's stats said 2 where the screen showed 6. The map's gold, party and
    /// place are not on those screens, so F2 and F3 rest there.
    ///
    /// A screen can lie over the map and have numbers of its own on F1, as an offer of marriage
    /// does. That key is the screen's there, and the date would only cut off what it says.
    /// </summary>
    internal sealed class MapStatusHotkeys
    {
        private readonly IScreenReaderService _screenReader;
        private readonly KeyReader _keys;
        private readonly IGameLocation _location;
        private readonly Func<bool> _hasASummary;
        private readonly FirstPressed _onTheMap;
        private readonly FirstPressed _inCharacterCreation;

        /// <param name="hasASummary">Whether the screen in front has numbers of its own.</param>
        /// <param name="readScreenSummary">Reads them.</param>
        internal MapStatusHotkeys(
            ICampaignStatusProvider status, IScreenReaderService screenReader,
            KeyReader keys, IGameLocation location, Func<bool> hasASummary, Action readScreenSummary)
        {
            if (status == null)
            {
                throw new ArgumentNullException(nameof(status));
            }

            _screenReader = screenReader ?? throw new ArgumentNullException(nameof(screenReader));
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _location = location ?? throw new ArgumentNullException(nameof(location));
            _hasASummary = hasASummary ?? throw new ArgumentNullException(nameof(hasASummary));
            if (readScreenSummary == null)
            {
                throw new ArgumentNullException(nameof(readScreenSummary));
            }

            _onTheMap = new FirstPressed(keys)
            {
                { MapActions.DateAndTime, () => ReadTheDateUnlessTheScreenAnswers(status) },
                { MapActions.Resources, () => Announce(status.ReadResources()) },
                { MapActions.WhereYouAre, () => Announce(status.ReadLocation()) },
                { MapActions.Character, () => Announce(status.ReadCharacterStats()) },
            };
            _inCharacterCreation = new FirstPressed(keys)
            {
                { MapActions.Character, readScreenSummary },
            };
        }

        public void Tick()
        {
            if (_location.IsOnCampaignMap)
            {
                _onTheMap.Act();
            }
            else if (_location.IsInCharacterCreation)
            {
                _inCharacterCreation.Act();
            }
        }

        /// <summary>The screens' key table goes before this one in a frame: where it had this press, the answer is given.</summary>
        private void ReadTheDateUnlessTheScreenAnswers(ICampaignStatusProvider status)
        {
            if (!_hasASummary() || !_keys.WentDown(ScreenActions.Summary))
            {
                Announce(status.ReadDateAndTime());
            }
        }

        private void Announce(string? text)
        {
            _screenReader.Announce(text ?? "Status not available.", AnnouncementPriority.Interrupt);
        }
    }
}
