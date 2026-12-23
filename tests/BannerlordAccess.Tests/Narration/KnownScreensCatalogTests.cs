using System.Linq;
using BannerlordAccess.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Characterization guard for the screen catalog: the registry split (one file per
    /// screen family) must move every registration and lose none. The count and the
    /// spot checks pin the catalog as it stood before the move; a new screen updates
    /// the count deliberately.
    /// </summary>
    public class KnownScreensCatalogTests
    {
        private static ScreenDescriptorRegistry Registered()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry;
        }

        [Fact]
        public void TheCatalogRegistersEveryKnownScreenExactlyOnce()
        {
            var registry = Registered();

            Assert.Equal(67, registry.RegisteredTypeNames.Count);
            Assert.Equal(registry.RegisteredTypeNames.Count, registry.RegisteredTypeNames.Distinct().Count());
        }

        [Theory]
        [InlineData("TaleWorlds.MountAndBlade.ViewModelCollection.InitialMenu.InitialMenuVM", "Main menu")]
        [InlineData("TaleWorlds.MountAndBlade.ViewModelCollection.GameOptions.OptionsVM", "Options")]
        [InlineData("SandBox.ViewModelCollection.CampaignStartingOptions.CampaignStartingOptionsVM", "Campaign start")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.CharacterCreationCultureStageVM", "Character creation")]
        [InlineData("TaleWorlds.MountAndBlade.ViewModelCollection.FaceGenerator.FaceGenVM", "Appearance")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.Conversation.MissionConversationVM", "Conversation")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.Inventory.SPInventoryVM", "Inventory")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.Barter.BarterVM", "Barter")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyVM", "Party")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.ClanManagement.ClanManagementVM", "Clan")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.Map.MarriageOfferPopup.MarriageOfferPopupVM", "Marriage offer")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.Map.HeirSelectionPopup.HeirSelectionPopupVM", "Choice of an heir")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.KingdomManagementVM", "Kingdom")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages.EncyclopediaHeroPageVM", "Encyclopedia, hero")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper.CharacterDeveloperVM", "Character sheet")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.Education.EducationVM", "Education")]
        [InlineData("SandBox.ViewModelCollection.SaveLoad.SaveLoadVM", "Saved games")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.Quests.QuestsVM", "Quests")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuVM", "Menu")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay.SettlementMenuOverlayVM", "Settlement panel")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TroopSelection.GameMenuTroopSelectionVM", "Manage troops")]
        [InlineData("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TownManagement.TownManagementVM", "Town management")]
        [InlineData("SandBox.ViewModelCollection.Map.Incidents.MapIncidentVM", "Event")]
        [InlineData("SandBox.ViewModelCollection.GameOver.GameOverVM", "End of the campaign")]
        [InlineData("SandBox.ViewModelCollection.SPOrderOfBattleVM", "Battle deployment")]
        [InlineData("SandBox.ViewModelCollection.BoardGame.BoardGameVM", "Board game")]
        [InlineData("SandBox.ViewModelCollection.Tournament.TournamentVM", "Tournament")]
        [InlineData("TaleWorlds.MountAndBlade.ViewModelCollection.Inquiries.PopUpBaseVM", "Dialog")]
        [InlineData("TaleWorlds.Core.ViewModelCollection.Information.GameNotificationVM", "News")]
        [InlineData("TaleWorlds.MountAndBlade.ViewModelCollection.Multiplayer.MPChatVM", "Chat log")]
        [InlineData("TaleWorlds.MountAndBlade.GauntletUI.LoadingWindowViewModel", "Loading")]
        public void EveryFamilyIsStillRegistered(string typeName, string screenName)
        {
            var registry = Registered();

            Assert.Equal(screenName, registry.Find(typeName)?.ScreenName);
        }

        /// <summary>A side panel names the screen it stands beside; a name no screen has would leave it out of reach.</summary>
        [Fact]
        public void EverySidePanel_StandsBesideAScreenOfTheCatalog()
        {
            var registry = Registered();
            ScreenDescriptor[] screens = registry.RegisteredTypeNames.Select(name => registry.Find(name)!).ToArray();
            ScreenDescriptor[] panels = screens.Where(screen => screen.IsAuxiliary).ToArray();

            Assert.Equal(2, panels.Length);
            Assert.All(panels, panel => Assert.Contains(
                screens, screen => !screen.IsAuxiliary && screen.ScreenName == panel.SidePanelOf));
        }

        /// <summary>
        /// Round 150, the owner's ask: every page of the encyclopedia has the search, by Slash and
        /// by its row on top, as the game shows its search box in the bar of every page. Right
        /// opens no result there, by the owner's word.
        /// </summary>
        [Fact]
        public void EveryPageOfTheEncyclopediaOpensItsSearch()
        {
            var registry = Registered();
            string[] pages = registry.RegisteredTypeNames
                .Where(name => name.StartsWith("TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.", System.StringComparison.Ordinal)
                    && registry.Find(name)!.CompanionName == null)
                .ToArray();

            Assert.Equal(8, pages.Length);
            Assert.All(pages, name => Assert.Same(KnownScreens.EncyclopediaSearch, registry.Find(name)!.Search));
            Assert.Equal("ExecuteOnSearchActivated", KnownScreens.EncyclopediaSearch.OnOpenMethod);
            Assert.True(KnownScreens.EncyclopediaSearch.RereadWithoutHint);
            Assert.False(KnownScreens.EncyclopediaSearch.RightActivatesItem);
        }

        [Fact]
        public void TheCompanionsAndTheSearchDescriptorStayReachable()
        {
            Assert.Equal("NameMarker", KnownScreens.NameMarkerCompanion);
            Assert.Equal(
                KnownScreens.SiegeViewCompanion, Registered().Find("SandBox.ViewModelCollection.MapSiege.MapSiegeVM")?.CompanionName);
            Assert.Equal("Search", KnownScreens.EncyclopediaSearch.ScreenName);
            Assert.Contains(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.EncyclopediaNavigatorVM",
                Registered().RegisteredTypeNames);
        }
    }
}
