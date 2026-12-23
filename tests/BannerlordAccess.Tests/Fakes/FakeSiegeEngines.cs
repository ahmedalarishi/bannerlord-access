using System.Collections.Generic;
using BannerlordAccess.Narration;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A kind of siege engine, with the numbers that the mouse shows of it (round 163). The kinds
    /// below are the game's, by their names and costs of v1.5.7. Each is one object, as in the game,
    /// which tells them apart by that.
    /// </summary>
    [StandsFor("TaleWorlds.Core.SiegeEngineType")]
    internal sealed class FakeSiegeEngineType
    {
        public FakeSiegeEngineType(string name, string description, int cost, int hitPoints, bool isRanged = false)
        {
            Name = name;
            Description = description;
            ManDayCost = cost;
            BaseHitPoints = hitPoints;
            IsRanged = isRanged;
        }

        public static readonly FakeSiegeEngineType Ram =
            new FakeSiegeEngineType("Battering Ram", "A heavy log on wheels, for breaking a gate.", cost: 12, hitPoints: 4000);

        public static readonly FakeSiegeEngineType Tower =
            new FakeSiegeEngineType("Siege Tower", "A tower on wheels, for getting onto a wall.", cost: 16, hitPoints: 5000);

        public static readonly FakeSiegeEngineType Ballista =
            new FakeSiegeEngineType("Ballista", "It shoots bolts.", cost: 8, hitPoints: 500, isRanged: true);

        public static readonly FakeSiegeEngineType Catapult =
            new FakeSiegeEngineType("Catapult", "It throws stones from a wall.", cost: 16, hitPoints: 800, isRanged: true);

        public static readonly FakeSiegeEngineType Onager =
            new FakeSiegeEngineType("Onager", "It throws stones.", cost: 20, hitPoints: 1000, isRanged: true);

        public static readonly FakeSiegeEngineType Trebuchet =
            new FakeSiegeEngineType("Trebuchet", "It throws large stones.", cost: 24, hitPoints: 3200, isRanged: true);

        public string Name { get; }

        public string Description { get; }

        public int ManDayCost { get; }

        public int BaseHitPoints { get; }

        public bool IsRanged { get; }
    }

    /// <summary>One siege engine, from its first hour on: the game keeps one object for it, wherever it is moved to.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.Siege.SiegeEvent+SiegeEngineConstructionProgress")]
    internal sealed class FakeSiegeEngine
    {
        public FakeSiegeEngine(FakeSiegeEngineType kind, float progress = 0f, float redeployed = 1f)
        {
            SiegeEngine = kind;
            Progress = progress;
            RedeploymentProgress = redeployed;
            MaxHitPoints = kind.BaseHitPoints;
            Hitpoints = kind.BaseHitPoints;
        }

        public FakeSiegeEngineType SiegeEngine { get; }

        public float Progress { get; set; }

        public float RedeploymentProgress { get; set; }

        public float Hitpoints { get; set; }

        public float MaxHitPoints { get; }

        public bool IsConstructed => Progress >= 1f;

        public bool IsBeingRedeployed => RedeploymentProgress < 1f;

        public bool IsActive => IsConstructed && !IsBeingRedeployed;

        /// <summary>
        /// Its place in the queue of the player's side, which the game counts from the siege at each
        /// tooltip: 0 for the one being built, -1 for the other side's engines.
        /// </summary>
        [OnlyInTheFake]
        public int InQueue { get; set; } = -1;
    }

    /// <summary>The besieged settlement, as far as the mouse shows it: how much of each wall section stands.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.Settlements.Settlement")]
    internal sealed class FakeBesiegedSettlement
    {
        public bool IsFortification { get; set; } = true;

        public float MaxHitPointsOfOneWallSection { get; } = 500f;

        public List<float> SettlementWallSectionHitPointsRatioList { get; } = new List<float> { 0.85f, 0f };
    }

    /// <summary>
    /// The tooltips over a siege, row by row as the game's helper builds them (read from the game's
    /// code, v1.5.7). A blank cell is one space there.
    /// </summary>
    [StandsFor(SiegeTooltips.GamesHelper)]
    internal static class FakeSiegeTooltipHelper
    {
        public static List<FakeTooltipRow> GetSiegeEngineTooltip(FakeSiegeEngineType? engine)
        {
            var rows = new List<FakeTooltipRow>();
            if (engine == null)
            {
                return rows;
            }

            rows.Add(FakeTooltipRow.Title(engine.Name));
            rows.Add(new FakeTooltipRow(string.Empty, engine.Description, mark: 1));
            rows.Add(new FakeTooltipRow("Build Cost", engine.ManDayCost + ".0"));
            rows.Add(new FakeTooltipRow("Hit Points", engine.BaseHitPoints.ToString()));
            if (engine.IsRanged)
            {
                rows.Add(new FakeTooltipRow("Daily Rate of Fire", "12.0"));
                rows.Add(new FakeTooltipRow("Projectile Damage", "120.0"));
                rows.Add(new FakeTooltipRow(" ", " "));
            }

            return rows;
        }

        public static List<FakeTooltipRow> GetSiegeEngineInProgressTooltip(FakeSiegeEngine? engineInProgress)
        {
            List<FakeTooltipRow> rows = GetSiegeEngineTooltip(engineInProgress?.SiegeEngine);
            if (engineInProgress == null)
            {
                return rows;
            }

            if (engineInProgress.IsActive)
            {
                rows.Add(new FakeTooltipRow("Hit Points", HitPoints(engineInProgress.Hitpoints, engineInProgress.MaxHitPoints)));
                return rows;
            }

            rows.Add(engineInProgress.IsBeingRedeployed
                ? new FakeTooltipRow("Redeploying", Percent(engineInProgress.RedeploymentProgress))
                : new FakeTooltipRow("In Progress", Percent(engineInProgress.Progress)));
            if (engineInProgress.InQueue == 0)
            {
                rows.Add(new FakeTooltipRow("Currently Building", " "));
            }
            else if (engineInProgress.InQueue > 0)
            {
                rows.Add(new FakeTooltipRow("In Queue", engineInProgress.InQueue.ToString()));
            }

            return rows;
        }

        public static List<FakeTooltipRow> GetWallSectionTooltip(FakeBesiegedSettlement settlement, int wallIndex)
        {
            var rows = new List<FakeTooltipRow>();
            if (settlement.IsFortification)
            {
                rows.Add(FakeTooltipRow.Title("Wall"));
                rows.Add(new FakeTooltipRow(" ", " "));
                float stands = settlement.SettlementWallSectionHitPointsRatioList[wallIndex] * settlement.MaxHitPointsOfOneWallSection;
                rows.Add(stands > 0f
                    ? new FakeTooltipRow("Hit Points", HitPoints(stands, settlement.MaxHitPointsOfOneWallSection))
                    : new FakeTooltipRow("Breached", " "));
            }

            return rows;
        }

        [OnlyInTheFake]
        private static string HitPoints(float now, float most) => $"{(int)(now / most * 100f)}% ({(int)now} / {(int)most})";

        [OnlyInTheFake]
        private static string Percent(float progress) => (int)System.Math.Round(progress * 100f) + "%";
    }
}
