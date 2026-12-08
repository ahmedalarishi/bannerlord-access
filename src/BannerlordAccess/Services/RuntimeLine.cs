namespace BannerlordAccess.Services
{
    /// <summary>
    /// The log's line about the runtime the game runs the mod on (round 98), with the kind
    /// of garbage collector (round 124). The latency mode says whether the collector also
    /// works in the background: "Interactive" with it, "Batch" without. A thread that waits
    /// for a background collection waits for one that was counted when it began, so a slow
    /// stretch with "Garbage collections meanwhile: 0" can still be such a wait.
    /// </summary>
    internal static class RuntimeLine
    {
        public static string Describe(string framework, bool is64Bit, bool serverCollector, string latencyMode)
        {
            return "Runtime: " + framework
                + ", " + (is64Bit ? "64" : "32") + "-bit process"
                + ", " + (serverCollector ? "server" : "workstation") + " garbage collector"
                + ", latency mode " + latencyMode + ".";
        }
    }
}
