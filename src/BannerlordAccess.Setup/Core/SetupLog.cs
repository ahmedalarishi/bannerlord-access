using System;
using System.IO;
using BannerlordAccess.Services;

namespace BannerlordAccess.Setup.Core
{
    /// <summary>
    /// The setup program's own log: one file beside the program, a line for each start of
    /// the game through Steam's Play button and for what went wrong on the way.
    ///
    /// A line names the game's program by its path, and what went wrong can name a file.
    /// Where such a path lies inside a folder of the user's own, it would name the
    /// Windows account. So every line follows the rule of the mod's log (round 127):
    /// <see cref="PrivateFolders"/> writes such a folder by a short name.
    /// </summary>
    public static class SetupLog
    {
        public const string FileName = "BannerlordAccess.Setup.log";

        /// <summary>
        /// Adds one line, after its time. A file that cannot be written stops nothing: the
        /// program is on its way to starting the game, and there is no other place to say it.
        /// </summary>
        public static void Append(string programDirectory, string line)
        {
            try
            {
                File.AppendAllText(
                    Path.Combine(programDirectory, FileName),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + PrivateFolders.OnThisComputer().Shorten(line) + Environment.NewLine);
            }
            catch (Exception)
            {
            }
        }
    }
}
