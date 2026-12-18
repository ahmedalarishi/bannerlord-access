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
                // The map bar's speed number (MapInfoVM.UpdatePlayerInfo, decompile-verified
                // v1.4.8): the army leader's speed when in an army, zero without a valid face.
                MobileParty speedParty = party.Army?.LeaderParty ?? party;
                float speed = speedParty.IsActive && speedParty.CurrentNavigationFace.IsValid()
                    ? speedParty.Speed
                    : 0f;
                return CampaignStatusComposer.ComposeResources(
                    Hero.MainHero.Gold,
                    (int)Clan.PlayerClan.Influence,
                    party.MemberRoster.TotalHealthyCount,
                    party.MemberRoster.TotalManCount,
                    party.Party.PartySizeLimit,
                    (int)party.Morale,
                    speed);
            });
        }

        public string? ReadLocation()
        {
            return GuardedRead("location", () =>
            {
                MobileParty party = MobileParty.MainParty;
                string? settlementName = party.CurrentSettlement?.Name?.ToString();
                // Round 152: a prisoner is where the clan screen says (CampaignUIHelper,
                // read from the game's code, v1.5.7): "Prisoner of" the party, or "Prisoner at"
                // the settlement.
                Hero hero = Hero.MainHero;
                string? heldWhere = hero != null && hero.IsPrisoner
                    ? TaleWorlds.CampaignSystem.ViewModelCollection.CampaignUIHelper.GetHeroBehaviorText(hero)
                    : null;
                return CampaignStatusComposer.ComposeLocation(settlementName, party.IsMoving, heldWhere);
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
            // Exact-name mapping: "StoppablePlay" is normal play and contains "Stop" —
            // the old substring check announced "Paused" during normal play.
            return CampaignStatusComposer.DescribeTimeMode(mode.ToString());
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
