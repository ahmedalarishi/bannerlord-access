using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The notices of the campaign map (round 158), read from the game's code, v1.5.7. The game
    /// hands each one, an InformationData, to MBInformationManager.AddNotice, whose event the map
    /// makes its picture from. A load does the same once more for every notice that still stands
    /// (CampaignInformationManager.OnGameLoaded), before it calls the game loaded
    /// (SandBoxGameManager.OnLoadFinished).
    /// </summary>
    internal sealed class MapNoticesAdapter
    {
        private readonly LogService _log;

        public MapNoticesAdapter(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>Whether a load is still running: a notice that comes then is put up again.</summary>
        public static bool ALoadIsRunning => MBGameManager.Current?.IsLoaded == false;

        /// <summary>A notice as the game hands it out. A part that cannot be read is left out, and the log says so.</summary>
        public MapNotice Read(InformationData data) => new MapNotice(
            data.GetType().Name,
            ReflectionAccess.Guard(_log, "map notice title", null, () => data.TitleText?.ToString()),
            ReflectionAccess.Guard(_log, "map notice text", null, () => data.DescriptionText?.ToString()));
    }
}
