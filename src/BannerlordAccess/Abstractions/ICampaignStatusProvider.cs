namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// Live campaign state reads for on-demand status narration. This is the IGameDataProvider
    /// seam in action: the only place that asks the campaign anything. Each call re-queries the
    /// game; null means the information is not available right now (e.g. no campaign running).
    /// </summary>
    public interface ICampaignStatusProvider
    {
        bool IsCampaignActive { get; }

        /// <summary>"Day 12 of Summer, year 1084. Paused."</summary>
        string? ReadDateAndTime();

        /// <summary>"Gold 1200. Influence 15. Party 34 of 40, 2 wounded."</summary>
        string? ReadResources();

        /// <summary>"At Pravend." / "Traveling." / "Holding position."</summary>
        string? ReadLocation();

        /// <summary>"Aldric, level 5. Vigor 4, ... Top skills: Riding 75, ..."</summary>
        string? ReadCharacterStats();
    }
}
