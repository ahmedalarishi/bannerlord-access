using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Who is heard first when a key makes the game do something (round 162). The game may say a
    /// line of its own about it, such as "Your relation is increased by 3 to 100 with
    /// Leonipardes.", while the mod still has the game's button pressed; what the mod says of the
    /// key comes a few milliseconds later, and it cut that line off. So what was being read is cut
    /// off before the game acts, the game's lines come next, and the mod's answer waits behind them.
    /// </summary>
    public sealed partial class NarrationCoordinator
    {
        /// <summary>
        /// Whether the game has said something of its own since a key last made it do something. It
        /// has three ways: its message log, a notice on its map, and the news of an overlay.
        /// </summary>
        private bool _theGameHasSpoken;

        /// <summary>A line of the game's message log. It waits for its turn, and cuts nothing off.</summary>
        public void SayMessage(string text) => SayOfTheGames(text, AnnouncementPriority.Normal);

        /// <summary>
        /// A notice that the game puts up on its map. It waits for its turn too. Nothing but a key
        /// cuts it off, no warning either, as no other line would bring it again.
        /// </summary>
        public void SayNotice(string text) => SayOfTheGames(text, AnnouncementPriority.High);

        private void SayOfTheGames(string text, AnnouncementPriority priority)
        {
            _theGameHasSpoken = true;
            _screenReader.Announce(text, priority);
        }

        /// <summary>A key is about to make the game do something.</summary>
        /// <param name="cutsOff">
        /// False for a key that may come to nothing, and only its answer cuts off then. A held arrow
        /// takes ten steps a second and says nothing at the end of the scale, so the last value has
        /// to stay heard; most rows have no second action; and a key of the game's own is refused
        /// while its button is grey.
        /// </param>
        private void TheGameActsNow(bool cutsOff = true)
        {
            _theGameHasSpoken = false;
            if (cutsOff)
            {
                _screenReader.Stop();
            }
        }

        /// <summary>
        /// How the mod's answer to that key is said: at once, or behind what the game has said of it.
        /// The mod's own lines meanwhile, such as the name of a screen that the game set anew, do
        /// not count, and the answer cuts them off.
        /// </summary>
        private AnnouncementPriority BehindTheGame =>
            _theGameHasSpoken ? AnnouncementPriority.High : AnnouncementPriority.Interrupt;
    }
}
