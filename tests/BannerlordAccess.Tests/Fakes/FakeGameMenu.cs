using System.Collections.Generic;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The game's menu as its hint reads it (round 150): the menu with its overlay type, and the options, one of which may carry the leave key.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuVM")]
    public sealed class FakeGameMenuVM
    {
        public FakeMenuContext MenuContext { get; } = new FakeMenuContext();

        public List<FakeGameMenuItemVM> ItemList { get; } = new List<FakeGameMenuItemVM>();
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
    }
}
