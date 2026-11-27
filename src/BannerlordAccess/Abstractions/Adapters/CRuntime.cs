using System.Runtime.InteropServices;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// One call into the C runtime that ships with Windows, msvcrt.dll (round 102).
    ///
    /// The sound library reads environment variables through this runtime: its import
    /// table names msvcrt's <c>_wgetenv</c> and no Windows call for the environment. The
    /// runtime answers from a copy of the environment that it makes once, and a variable
    /// set through .NET or Windows after that is not in the copy. So what the mod has to
    /// tell the library before its first use (where its settings file lies, where its log
    /// goes) is set through the runtime itself, which changes its copy and the process's
    /// environment both.
    ///
    /// Tried in round 102: set through .NET alone, the variables did reach the library in
    /// the test process, where nothing had asked the runtime for its environment before.
    /// In the game's process that cannot be counted on; this call can.
    /// </summary>
    internal static class CRuntime
    {
        /// <summary>Sets a variable in the runtime's own environment and in the process's. Zero when it worked.</summary>
        [DllImport("msvcrt.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int _wputenv_s(string name, string value);
    }
}
