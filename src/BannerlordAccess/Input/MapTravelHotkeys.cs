using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// Keyboard travel keys, active only on the campaign map and quiet while any narration
    /// context (menu, dialog) is up, except a wait with nothing to choose (round 152,
    /// captivity), and a menu that the player turned to the map from (round 158). There the
    /// reading keys answer: the destinations, their categories, the choice read again, and the
    /// travel there. The click where the camera looks shares a key with the travel and is the
    /// map lookup's (round 86). The game's time keys have a table of their own
    /// (<see cref="MapTimeHotkeys"/>). Keys and location come through seams, so the table runs
    /// under the offline tests.
    /// </summary>
    internal sealed class MapTravelHotkeys
    {
        private readonly MapTravelNavigator _navigator;
        private readonly Func<MapKeysReach> _reach;
        private readonly IGameLocation _location;
        private readonly FirstPressed _travel;

        internal MapTravelHotkeys(MapTravelNavigator navigator, Func<MapKeysReach> reach, KeyReader keys, IGameLocation location)
        {
            _navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
            _reach = reach ?? throw new ArgumentNullException(nameof(reach));
            _location = location ?? throw new ArgumentNullException(nameof(location));
            _travel = new FirstPressed(keys ?? throw new ArgumentNullException(nameof(keys)))
            {
                { MapActions.NextDestination, navigator.CycleNext },
                { MapActions.NextCategory, navigator.CycleCategoryNext },
                { MapActions.PreviousDestination, navigator.CyclePrevious },
                { MapActions.PreviousCategory, navigator.CycleCategoryPrevious },
                { MapActions.RepeatDestination, navigator.AnnounceCurrent },
                { MapActions.Travel, Travel },
            };
        }

        public void Tick()
        {
            if (_location.IsOnCampaignMap && _reach() != MapKeysReach.Nothing)
            {
                _travel.Act();
            }
        }

        /// <summary>
        /// G travels where the map is the player's. Under a wait the game moves nobody, and G
        /// says why (round 152: a prisoner's reason).
        /// </summary>
        private void Travel()
        {
            if (_reach() == MapKeysReach.Everything)
            {
                _navigator.TravelToSelected();
            }
            else
            {
                _navigator.SayMapActionRefusal();
            }
        }
    }
}
