using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Keyboard travel on the campaign map, mirroring the proven mission pattern:
    /// brackets cycle destinations nearest-first within a category, Shift+brackets switch
    /// categories (in a fixed order, <see cref="CategoryRank"/>), M re-reads the selection
    /// live, G issues the game's own travel command. Shift+G is the map lookup's key.
    /// Selection is tracked by identity; every announcement re-queries live state. Where the
    /// selected party is out of sight and so out of the list, that is said first (round 158).
    ///
    /// It also keeps what the player turned to last, the selection or the ground under the map's
    /// camera, for Period, which reads the details of the one or the other (round 158).
    /// </summary>
    public sealed class MapTravelNavigator
    {
        private readonly IScreenReaderService _screenReader;
        private readonly IMapTravelProvider _provider;
        private readonly LogService _log;

        private string? _currentCategory;

        public MapTravelNavigator(
            IScreenReaderService screenReader, IMapTravelProvider provider, LogService log)
        {
            _screenReader = screenReader;
            _provider = provider;
            _log = log;
        }

        /// <summary>
        /// Nothing is chosen any more. A campaign's map calls it as it comes up: a place that was
        /// chosen in the campaign before would else still be what G sets off for (round 147).
        /// </summary>
        public void Forget()
        {
            Choice = null;
            _currentCategory = null;
            IsChoiceInFocus = false;
        }

        /// <summary>What the player chose last, null where nothing is chosen. A new one for each key that chooses it.</summary>
        internal MapChoice? Choice { get; private set; }

        /// <summary>
        /// The player turned to the selection last, with a bracket, a category key or M, and not to
        /// the ground under the camera. The keys that travel, stop or tell the time turn to neither.
        /// </summary>
        public bool IsChoiceInFocus { get; private set; }

        /// <summary>
        /// How many keys of the player's have been answered here: those that choose, and the one that
        /// travels. The map lookup looks at it (round 162): a line of its own that was due before such
        /// an answer is not said into it.
        /// </summary>
        public int Answers { get; private set; }

        /// <summary>The camera was panned, or brought back to the party: the ground under it is what the player looks at now.</summary>
        public void LookAtTheGround() => IsChoiceInFocus = false;

        /// <summary>
        /// The game has turned its camera to a place, as its click on a notice does: the place is
        /// chosen as if a bracket had named it (round 162, the owner's word). Nothing is said here:
        /// the line about where the camera goes names it. Null where the brackets do not list the place.
        /// </summary>
        internal MapChoice? TurnTo(string placeId)
        {
            MapDestination? place = ReadDestinations().Find(destination => destination.Id == placeId);
            if (place == null)
            {
                _log.Info($"The place '{placeId}' is not among the map's destinations: it is not chosen.");
                return null;
            }

            Choose(place);
            return Choice;
        }

        public void CycleNext() => Cycle(+1);

        public void CyclePrevious() => Cycle(-1);

        public void CycleCategoryNext() => CycleCategory(+1);

        public void CycleCategoryPrevious() => CycleCategory(-1);

        public void AnnounceCurrent()
        {
            Answers++;
            if (!TryGetContext(out MapPartyState party, out List<MapDestination> destinations))
            {
                return;
            }

            int index = IndexOfCurrent(destinations);
            Announce(destinations, index < 0 ? 0 : index, party, ThatTheChosenIsOutOfSight(destinations));
        }

        /// <summary>
        /// All that the game's tooltip says over the selection now (round 158, the owner's word).
        /// With nothing selected yet, as after a category key, that is the nearest, as for M. Where
        /// the game shows no tooltip, the row is read again: a key that says nothing looks broken.
        /// A selected party that is out of sight has no details, and no other is read in its place.
        /// </summary>
        public void AnnounceDetails()
        {
            if (!TryGetContext(out MapPartyState party, out List<MapDestination> destinations)
                || SaysThatTheChosenIsOutOfSight(destinations))
            {
                return;
            }

            int index = Math.Max(0, IndexOfCurrent(destinations));
            MapDestination destination = destinations[index];
            string? details = ReadDetailsSafely(destination.Id);
            if (string.IsNullOrWhiteSpace(details))
            {
                Announce(destinations, index, party);
                return;
            }

            Choose(destination);
            _screenReader.Announce(
                MapTravelComposer.ComposeDetails(destination.Name, details!), AnnouncementPriority.Interrupt);
        }

        private string? ReadDetailsSafely(string destinationId)
        {
            try
            {
                string? details = _provider.DescribeDestination(destinationId);
                if (string.IsNullOrWhiteSpace(details))
                {
                    _log.Debug($"The game shows no tooltip over '{destinationId}' now: no details to read, its row is read again.");
                }

                return details;
            }
            catch (Exception exception)
            {
                _log.Error($"Reading the details of '{destinationId}' failed; its row is read again.", exception);
                return null;
            }
        }

        /// <summary>
        /// The game's link to the encyclopedia page of the selection, null where it has none (round
        /// 158, the owner's word). With nothing selected yet it is the nearest, as for Period, and
        /// that is selected then. False where there is nothing to select, or the selected party is out
        /// of sight: that has been said.
        /// </summary>
        public bool TryFindPage(out string? link)
        {
            link = null;
            if (!TryGetContext(out _, out List<MapDestination> destinations)
                || SaysThatTheChosenIsOutOfSight(destinations))
            {
                return false;
            }

            MapDestination destination = destinations[Math.Max(0, IndexOfCurrent(destinations))];
            Choose(destination);
            try
            {
                link = _provider.EncyclopediaLinkOf(destination.Id);
            }
            catch (Exception exception)
            {
                _log.Error($"Finding the encyclopedia page of '{destination.Id}' failed.", exception);
            }

            return true;
        }

        public void TravelToSelected()
        {
            Answers++;
            if (!TryGetContext(out MapPartyState party, out List<MapDestination> destinations)
                || SaysThatTheChosenIsOutOfSight(destinations))
            {
                return;
            }

            int index = IndexOfCurrent(destinations);
            if (index < 0)
            {
                _screenReader.Announce("No destination selected.", AnnouncementPriority.Interrupt);
                return;
            }

            MapDestination destination = destinations[index];
            Choice = new MapChoice(destination);
            TravelVerdict verdict;
            try
            {
                verdict = _provider.TryTravelTo(destination.Id);
            }
            catch (Exception exception)
            {
                _log.Error("Travel command failed.", exception);
                verdict = TravelVerdict.Refused;
            }

            switch (verdict)
            {
                case TravelVerdict.Refused:
                    _screenReader.Announce("Cannot travel there.", AnnouncementPriority.Interrupt);
                    return;
                case TravelVerdict.OutOfSight:
                    _screenReader.Announce(SightWords.OutOfSight(destination.Name), AnnouncementPriority.Interrupt);
                    return;
                case TravelVerdict.AlreadyThere:
                    // Nothing about Space: the game does not wait for it, and its own screen speaks
                    // next. And no word that sounds like a refusal (round 162): the order was given,
                    // and at a hostile town's gate as at one's own, or before a party, it ends here.
                    _screenReader.Announce("Arriving.", AnnouncementPriority.Interrupt);
                    return;
            }

            float dx = destination.X - party.X;
            float dy = destination.Y - party.Y;
            float distance = (float)Math.Sqrt((double)dx * dx + (double)dy * dy);
            string? eta = MapTravelComposer.DescribeEta(distance, party.SpeedPerHour);
            _screenReader.Announce(
                MapTravelComposer.ComposeTravelStarted(
                    destination.Name, eta, party.IsTimePaused, party.IsTimeLocked),
                AnnouncementPriority.Interrupt);
        }

        /// <summary>
        /// Travel to a point on the map — the keyboard's map click (round 85): the game's own
        /// refusals, as for G, then "Traveling there" with the travel time. Returns true when
        /// the game took it.
        /// </summary>
        public bool TravelToPoint(float x, float y)
        {
            MapPartyState? partyState = ReadPartySafely();
            if (partyState == null)
            {
                _screenReader.Announce("Travel unavailable.", AnnouncementPriority.Interrupt);
                return false;
            }

            MapPartyState party = partyState.Value;
            PointTravelVerdict verdict;
            try
            {
                verdict = _provider.TryTravelToPoint(x, y);
            }
            catch (Exception exception)
            {
                _log.Error("Travel to a map point failed.", exception);
                verdict = PointTravelVerdict.Unavailable;
            }

            switch (verdict)
            {
                case PointTravelVerdict.Unreachable:
                    _screenReader.Announce("Cannot travel there.", AnnouncementPriority.Interrupt);
                    return false;
                case PointTravelVerdict.InEncounter:
                    _screenReader.Announce("Your party is in an encounter.", AnnouncementPriority.Interrupt);
                    return false;
                case PointTravelVerdict.Unavailable:
                    _screenReader.Announce("Travel unavailable.", AnnouncementPriority.Interrupt);
                    return false;
            }

            float dx = x - party.X;
            float dy = y - party.Y;
            float distance = (float)Math.Sqrt((double)dx * dx + (double)dy * dy);
            _screenReader.Announce(
                MapTravelComposer.ComposeTravelStartedToPoint(
                    MapTravelComposer.DescribeEta(distance, party.SpeedPerHour), party.IsTimePaused, party.IsTimeLocked),
                AnnouncementPriority.Interrupt);
            return true;
        }

        /// <summary>The live party state, guarded; null without a campaign (shared with the map lookup keys).</summary>
        public MapPartyState? ReadParty() => ReadPartySafely();

        /// <summary>Every destination the map offers right now, unsorted, guarded (shared with the map lookup keys).</summary>
        public List<MapDestination> ReadDestinations()
        {
            var collected = new List<MapDestination>();
            try
            {
                _provider.CollectDestinations(collected);
            }
            catch (Exception exception)
            {
                _log.Error("Collecting map destinations failed.", exception);
            }

            return collected;
        }

        /// <summary>A leaked portrait time lock was healed through the game's own close event.</summary>
        public void AnnounceStuckLockCleared()
        {
            _screenReader.Announce("Cleared a stuck game popup.", AnnouncementPriority.Interrupt);
        }

        /// <summary>
        /// Feedback for the game's own time keys (Space, 1-3): the resulting state, read
        /// a tick after the press, in the words of F1, and the honest reason when the game
        /// refuses changes.
        /// </summary>
        /// <param name="priority">How it stands to what is being said: an answer to a key cuts that off, unless it follows a row's own words.</param>
        public void AnnounceTimeState(AnnouncementPriority priority = AnnouncementPriority.Interrupt)
        {
            MapPartyState? partyState = ReadPartySafely();
            if (partyState == null)
            {
                return;
            }

            MapPartyState party = partyState.Value;
            string text = party.IsTimeLocked ? "Time is locked by the game." : Sentences.Finish(party.TimeShown);
            _screenReader.Announce(text, priority);
        }

        /// <summary>
        /// And where the player pressed one on the map that they turned to from a menu in which
        /// the game runs no time (round 159). The state would be no answer: nothing came of the
        /// press, for the game took no key.
        /// </summary>
        public void AnnounceTimeStandsInTheMenu() => _screenReader.Announce("Time stands still in this menu.", AnnouncementPriority.Interrupt);

        /// <summary>
        /// What is said where the game gives no reason (round 158): it has none for one who is in
        /// a town, or who waits with an army, and yet it moves neither the party nor the camera
        /// while a menu is open (MapScreen, read from the game's code, v1.5.7).
        /// </summary>
        private const string NotAtAMenu = "Not while a menu is open.";

        /// <summary>
        /// A key that would move the party or the camera, where the game allows neither (round
        /// 152, captivity): the game's own reason, or the mod's where it gives none.
        /// </summary>
        public void SayMapActionRefusal()
        {
            string? reason;
            try
            {
                reason = _provider.MapActionRefusal();
            }
            catch (Exception exception)
            {
                _log.Error("Reading why the game refuses its map actions failed.", exception);
                return;
            }

            _screenReader.Announce(string.IsNullOrWhiteSpace(reason) ? NotAtAMenu : Sentences.Finish(reason!), AnnouncementPriority.Interrupt);
        }

        public void StopParty()
        {
            try
            {
                _provider.Stop();
            }
            catch (Exception exception)
            {
                _log.Error("Stop command failed.", exception);
                return;
            }

            _screenReader.Announce("Holding position.", AnnouncementPriority.Interrupt);
        }

        private void Cycle(int step)
        {
            Answers++;
            if (!TryGetContext(out MapPartyState party, out List<MapDestination> destinations))
            {
                return;
            }

            int index = IndexOfCurrent(destinations);
            int next = index < 0 ? 0 : Modulo(index + step, destinations.Count);
            Announce(destinations, next, party, ThatTheChosenIsOutOfSight(destinations));
        }

        /// <summary>
        /// The line that the selected party is out of sight, where that is why the brackets do not
        /// list it any more, otherwise null (round 158, the owner's word). M and the brackets begin
        /// anew at the nearest then, and without this line that would pass for the selected one.
        ///
        /// Null too for a party that is no more, as after a battle the player won: they know, and
        /// out of sight it is not. Whoever was told that it is out of sight hears the same later on:
        /// its end, somewhere unseen, is not theirs to know.
        /// </summary>
        private string? ThatTheChosenIsOutOfSight(List<MapDestination> destinations)
        {
            if (Choice == null || Choice.Destination.Category != MapDestinationCategories.Parties || IndexOfCurrent(destinations) >= 0)
            {
                return null;
            }

            return Choice.IsSaidToBeOutOfSight || !IsNoMore(Choice.Destination.PartyId)
                ? SightWords.OutOfSight(Choice.Destination.Name)
                : null;
        }

        /// <summary>The answer of a key that does something with the selected party, where that is out of sight. It stays selected.</summary>
        private bool SaysThatTheChosenIsOutOfSight(List<MapDestination> destinations)
        {
            string? line = ThatTheChosenIsOutOfSight(destinations);
            if (line == null)
            {
                return false;
            }

            Choice!.IsSaidToBeOutOfSight = true;
            _screenReader.Announce(line, AnnouncementPriority.Interrupt);
            return true;
        }

        private bool IsNoMore(string? partyId)
        {
            try
            {
                return partyId != null && _provider.DescribeParty(partyId) == null;
            }
            catch (Exception exception)
            {
                _log.Error($"Asking whether the party '{partyId}' is still on the map failed.", exception);
                return false;
            }
        }

        private void CycleCategory(int step)
        {
            Answers++;
            MapPartyState? partyState = ReadPartySafely();
            if (partyState == null)
            {
                _screenReader.Announce("Travel unavailable.", AnnouncementPriority.Interrupt);
                return;
            }

            List<MapDestination> all = QueryDestinations(partyState.Value);
            if (all.Count == 0)
            {
                _screenReader.Announce("No destinations.", AnnouncementPriority.Interrupt);
                return;
            }

            List<string> categories = CategoriesInRankOrder(all);
            int index = _currentCategory == null ? 0 : Math.Max(0, categories.IndexOf(_currentCategory));
            _currentCategory = categories[Modulo(index + step, categories.Count)];

            if (Choice != null && (Choice.Destination.Category != _currentCategory || all.All(d => d.Id != Choice.Destination.Id)))
            {
                Choice = null;
            }

            IsChoiceInFocus = true;
            int count = all.Count(d => d.Category == _currentCategory);
            string noun = count == 1 ? "destination" : "destinations";
            _screenReader.Announce($"{_currentCategory}: {count} {noun}.", AnnouncementPriority.Interrupt);
        }

        /// <param name="first">A line that is said before the row, null for none.</param>
        private void Announce(List<MapDestination> destinations, int index, MapPartyState party, string? first = null)
        {
            MapDestination destination = destinations[index];
            Choose(destination);
            string row = MapTravelComposer.ComposeDestination(
                destination.Name,
                destination.X - party.X,
                destination.Y - party.Y,
                party.SpeedPerHour,
                index + 1,
                destinations.Count,
                destination.Detail,
                destination.Note,
                destination.Plate,
                destination.IsHere);
            _screenReader.Announce(first == null ? row : first + " " + row, AnnouncementPriority.Interrupt);
        }

        private void Choose(MapDestination destination)
        {
            Choice = new MapChoice(destination);
            _currentCategory = destination.Category;
            IsChoiceInFocus = true;
        }

        private bool TryGetContext(out MapPartyState party, out List<MapDestination> destinations)
        {
            destinations = new List<MapDestination>();
            MapPartyState? partyState = ReadPartySafely();
            if (partyState == null)
            {
                party = default;
                _screenReader.Announce("Travel unavailable.", AnnouncementPriority.Interrupt);
                return false;
            }

            party = partyState.Value;
            List<MapDestination> all = QueryDestinations(party);
            if (all.Count == 0)
            {
                _screenReader.Announce("No destinations.", AnnouncementPriority.Interrupt);
                return false;
            }

            List<string> categories = CategoriesInRankOrder(all);
            // The first category stands in for one that is empty now, such as Parties with none in
            // sight, until something is chosen there: a party that comes back is found again.
            string category = _currentCategory != null && categories.Contains(_currentCategory) ? _currentCategory : categories[0];
            destinations = all.Where(d => d.Category == category).ToList();
            return true;
        }

        private MapPartyState? ReadPartySafely()
        {
            try
            {
                return _provider.ReadParty();
            }
            catch (Exception exception)
            {
                _log.Error("Reading map party state failed.", exception);
                return null;
            }
        }

        private List<MapDestination> QueryDestinations(MapPartyState party)
        {
            return ReadDestinations()
                .OrderBy(d => DistanceSquared(party, d))
                .ThenBy(d => d.Id, StringComparer.Ordinal)
                .ToList();
        }

        private int IndexOfCurrent(List<MapDestination> destinations)
        {
            return Choice == null ? -1 : destinations.FindIndex(d => d.Id == Choice.Destination.Id);
        }

        private static List<string> CategoriesInRankOrder(List<MapDestination> destinations)
        {
            return destinations
                .Select(d => d.Category)
                .Distinct()
                .OrderBy(CategoryRank)
                .ThenBy(c => c, StringComparer.Ordinal)
                .ToList();
        }

        private static int CategoryRank(string category)
        {
            switch (category)
            {
                case MapDestinationCategories.Towns: return 0;
                case MapDestinationCategories.Castles: return 1;
                case MapDestinationCategories.Villages: return 2;
                case MapDestinationCategories.Parties: return 3;
                case MapDestinationCategories.Hideouts: return 4;
                case MapDestinationCategories.QuestTargets: return 5;
                default: return 6;
            }
        }

        private static double DistanceSquared(MapPartyState party, MapDestination destination)
        {
            double dx = destination.X - party.X;
            double dy = destination.Y - party.Y;
            return dx * dx + dy * dy;
        }

        private static int Modulo(int value, int count) => ((value % count) + count) % count;
    }
}
