using System;
using System.Collections.Generic;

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
        /// <summary>"OneHanded" → "One Handed" for skill/trait ids spoken as words.</summary>
        private static string SplitCamelCase(string identifier)
        {
            var builder = new System.Text.StringBuilder(identifier.Length + 4);
            for (int i = 0; i < identifier.Length; i++)
            {
                if (i > 0 && char.IsUpper(identifier[i]) && !char.IsUpper(identifier[i - 1]))
                {
                    builder.Append(' ');
                }

                builder.Append(identifier[i]);
            }

            return builder.ToString();
        }

        /// <summary>Registers every screen family, each from its own partial file.</summary>
        public static void RegisterAll(ScreenDescriptorRegistry registry)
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
            RegisterMissions(registry);
            RegisterCampaign(registry);
            RegisterKingdom(registry);
        }
    }
}
