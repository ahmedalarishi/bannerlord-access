using System;
using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Every screen the mod narrates, as data: one partial file per screen family holds
    /// that family's registrations and the list sources they need. Adding a screen means
    /// adding a registration to its family (or a new family file) and one line below.
    /// Type names are strings so nothing here loads game assemblies; every name is
    /// verified against the decompiled game binaries before it is registered.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>Registers every screen family with the default settings.</summary>
        public static void RegisterAll(ScreenDescriptorRegistry registry) => RegisterAll(registry, new ModSettings());

        /// <summary>
        /// Registers every screen family, each from its own partial file. The settings
        /// file decides the few behaviors a player can switch (round 94: the board game's
        /// move wording).
        /// </summary>
        internal static void RegisterAll(ScreenDescriptorRegistry registry, ModSettings settings)
        {
            RegisterMenus(registry);
            RegisterCharacterCreation(registry);
            RegisterAppearance(registry);
            RegisterConversations(registry);
            RegisterTrade(registry);
            RegisterSettlement(registry);
            RegisterJournal(registry);
            RegisterClan(registry);
            RegisterEncyclopedia(registry);
            RegisterCharacterSheet(registry);
            RegisterParty(registry);
            RegisterMissions(registry, settings);
            RegisterCampaign(registry);
            RegisterKingdom(registry);
            RegisterSmithy(registry);
        }
    }
}
