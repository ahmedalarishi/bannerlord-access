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
        /// <summary>Whether the game has said something of its own since a key last made it do something.</summary>
        private bool _theGameHasSpoken;

        /// <summary>A line of the game's message log. It waits for its turn, and cuts nothing off.</summary>
        public void SayMessage(string text)
        {
            _theGameHasSpoken = true;
            _screenReader.Announce(text, AnnouncementPriority.Normal);
        }

        /// <summary>
        /// A key is about to make the game do something. A step of an amount cuts nothing off by
        /// itself: a held arrow takes ten of them a second, and at the end of the scale it says
        /// nothing, so the last value has to stay heard.
        /// </summary>
        private void TheGameActsNow(bool isAStep = false)
        {
            _theGameHasSpoken = false;
            if (!isAStep)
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
