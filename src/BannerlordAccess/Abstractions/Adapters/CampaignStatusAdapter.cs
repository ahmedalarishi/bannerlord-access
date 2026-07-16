using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Extensions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Reads live campaign state through the game's own APIs (verified v1.4.7:
    /// Campaign.Current, Hero.MainHero, MobileParty.MainParty, Clan.PlayerClan,
    /// Attributes.All / Skills.All). Every read is guarded — a failed read logs and
    /// returns null rather than crashing narration.
    /// </summary>
    public sealed class CampaignStatusAdapter : ICampaignStatusProvider
    {
        private const int TopSkillCount = 6;

        private readonly LogService _log;

        public CampaignStatusAdapter(LogService log)
        {
            _log = log;
        }

        public bool IsCampaignActive => Guarded("campaign presence", () => Campaign.Current != null && Hero.MainHero != null);

        public string? ReadDateAndTime()
        {
            return GuardedRead("date and time", () =>
            {
                CampaignTime now = CampaignTime.Now;
                string? timeState = DescribeTimeControl(Campaign.Current.TimeControlMode);
                return CampaignStatusComposer.ComposeDateTime(
                    now.GetDayOfSeason + 1, now.GetSeasonOfYear.ToString(), now.GetYear, timeState);
            });
        }

        public string? ReadResources()
        {
            return GuardedRead("resources", () =>
            {
                MobileParty party = MobileParty.MainParty;
                return CampaignStatusComposer.ComposeResources(
                    Hero.MainHero.Gold,
                    (int)Clan.PlayerClan.Influence,
                    party.MemberRoster.TotalHealthyCount,
                    party.MemberRoster.TotalManCount,
                    party.Party.PartySizeLimit);
            });
        }

        public string? ReadLocation()
        {
            return GuardedRead("location", () =>
            {
                MobileParty party = MobileParty.MainParty;
                string? settlementName = party.CurrentSettlement?.Name?.ToString();
                return CampaignStatusComposer.ComposeLocation(settlementName, party.IsMoving);
            });
        }

        public string? ReadCharacterStats()
        {
            return GuardedRead("character stats", () =>
            {
                Hero hero = Hero.MainHero;
                var attributes = new List<KeyValuePair<string, int>>();
                foreach (CharacterAttribute attribute in Attributes.All)
                {
                    attributes.Add(new KeyValuePair<string, int>(
                        attribute.Name.ToString(), hero.GetAttributeValue(attribute)));
                }

                var topSkills = Skills.All
                    .Select(skill => new KeyValuePair<string, int>(skill.Name.ToString(), hero.GetSkillValue(skill)))
                    .Where(pair => pair.Value > 0)
                    .OrderByDescending(pair => pair.Value)
                    .Take(TopSkillCount)
                    .ToList();

                return CampaignStatusComposer.ComposeCharacterStats(
                    hero.Name.ToString(), hero.Level, attributes, topSkills);
            });
        }

        private static string? DescribeTimeControl(CampaignTimeControlMode mode)
        {
            string name = mode.ToString();
            if (name.IndexOf("Stop", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Paused";
            }

            return name.IndexOf("FastForward", StringComparison.OrdinalIgnoreCase) >= 0 ? "Fast forward" : "Playing";
        }

        private bool Guarded(string what, Func<bool> read)
        {
            try
            {
                return read();
            }
            catch (Exception exception)
            {
                _log.Error($"Campaign {what} check failed.", exception);
                return false;
            }
        }

        private string? GuardedRead(string what, Func<string> read)
        {
            if (!IsCampaignActive)
            {
                return null;
            }

            try
            {
                return read();
            }
            catch (Exception exception)
            {
                _log.Error($"Campaign {what} read failed.", exception);
                return null;
            }
        }
    }
}
