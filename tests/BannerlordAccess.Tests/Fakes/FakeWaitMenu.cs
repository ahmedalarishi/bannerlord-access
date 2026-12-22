using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The game's menu that waits, as the test sets it: none until it does.</summary>
    public sealed class FakeWaitMenu : IWaitMenu
    {
        public const string Siege = "menu_siege_strategies";

        public WaitMenuState? Now { get; set; }

        public WaitMenuState? Read() => Now;

        /// <summary>The siege's menu, with its wait started and time in the given mode.</summary>
        public void IsASiege(string timeMode) => Now = new WaitMenuState(Siege, isWaiting: true, timeMode);
    }
}
