namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The full names of the game's screen types that the mod tells apart by name (round 132).
    /// A check by name keeps the mod free of a reference to the SandBox assembly, where the
    /// map screen lives. The adapters, the tour's stops and the start all check the map
    /// screen, so its name stands here, before all of them in the folders' order. The tour's
    /// contract test holds it to the game's reference assemblies.
    /// </summary>
    public static class GameScreenTypes
    {
        /// <summary>The campaign map's screen, read from the game's code, v1.5.7.</summary>
        public const string Map = "SandBox.View.Map.MapScreen";
    }
}
