using System.Collections.Generic;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The game's menu as its hint reads it (round 150): the menu with its overlay type, and the options, one of which may carry the leave key.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuVM")]
    public sealed class FakeGameMenuVM
    {
        public FakeMenuContext MenuContext { get; } = new FakeMenuContext();

        public List<FakeGameMenuItemVM> ItemList { get; } = new List<FakeGameMenuItemVM>();

        /// <summary>The menu by the game's own name for it, such as "menu_siege_strategies".</summary>
        public string MenuId { get; set; } = string.Empty;

        /// <summary>The menu's title, set where the menu has one (a town's Town Center); empty in a wait.</summary>
        public string TitleText { get; set; } = string.Empty;

        /// <summary>The menu's text: the description, or captivity's "You are taken captive by Deserters.".</summary>
        public string ContextText { get; set; } = string.Empty;
    }

    [StandsFor("TaleWorlds.CampaignSystem.GameState.MenuContext")]
    public sealed class FakeMenuContext
    {
        public FakeGameMenuOfTheCampaign GameMenu { get; } = new FakeGameMenuOfTheCampaign();
    }

    /// <summary>The campaign's own menu, behind the view model: what kind of panel the game shows beside it.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.GameMenus.GameMenu")]
    public sealed class FakeGameMenuOfTheCampaign
    {
        public FakeMenuOverlayType OverlayType { get; set; }

        /// <summary>A wait menu whose wait has started: the game runs time in it and reads its own time keys there (GameMenu.StartWait).</summary>
        public bool IsWaitActive { get; set; }
    }

    /// <summary>GameMenu.MenuOverlayType, by the game's names.</summary>
    public enum FakeMenuOverlayType
    {
        None,
        SettlementWithParties,
        SettlementWithCharacters,
        SettlementWithBoth,
        Encounter,
    }

    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuItemVM")]
    public sealed class FakeGameMenuItemVM
    {
        public FakeGameMenuItemVM(string item, bool leaves = false)
        {
            Item = item;
            ShortcutKey = leaves ? new object() : null;
        }

        public string Item { get; set; }

        /// <summary>The key's sign beside the option. The game gives it to the option it marks as leaving, and to no other.</summary>
        public object? ShortcutKey { get; set; }

        public bool IsEnabled { get; set; } = true;

        public FakeHint ItemHint { get; } = new FakeHint();

        [OnlyInTheFake]
        public int Runs { get; private set; }

        /// <summary>What the game does when the option is chosen, as far as a test needs it.</summary>
        [OnlyInTheFake]
        public System.Action? WhenRun { get; set; }

        public void ExecuteAction()
        {
            Runs++;
            WhenRun?.Invoke();
        }
    }
}
