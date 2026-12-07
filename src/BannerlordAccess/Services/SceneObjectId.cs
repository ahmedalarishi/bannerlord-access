using System.Globalization;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The identity of a thing in a scene: a seat, a door, an item, a training target. The
    /// navigator and the sweep find a thing again by it, so no two things may share one.
    ///
    /// It is the game's own number for the thing. Round 121: it was the place in whole
    /// meters, so two seats side by side could be one. The brackets could not step past
    /// such a pair, and a sweep would have played one of the two places twice.
    ///
    /// The game numbers a scene's own things and those made later apart, and has -1 for
    /// one that got no number (MissionObject.OnPreInit and Mission.GetFreeRuntimeMissionObjectId,
    /// decompiled, v1.5.7). Then the place tells them apart, to a tenth of a meter.
    /// </summary>
    public static class SceneObjectId
    {
        public static string Of(string kind, int number, bool createdAtRuntime, float x, float y, float z)
        {
            return number >= 0
                ? string.Format(CultureInfo.InvariantCulture, "{0}:{1} {2}", kind, createdAtRuntime ? "new" : "scene", number)
                : string.Format(CultureInfo.InvariantCulture, "{0}:at {1:F1}:{2:F1}:{3:F1}", kind, x, y, z);
        }
    }
}
