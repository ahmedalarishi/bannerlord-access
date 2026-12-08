using System;
using System.IO;
using TaleWorlds.Library;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Where the game keeps the player's own files, asked of the game (round 126; read from
    /// the game's code, v1.5.7). The engine's start gives the game a file helper, the
    /// property PlatformFileHelper of the class Common in TaleWorlds.Library. On a computer
    /// that helper names a file of the kind "User" under the user's Documents folder and
    /// then the game's own name, which the engine supplies: the game's settings and saves
    /// lie there. The mod's log lies there too, so the mod asks the helper and names no
    /// folder itself.
    ///
    /// The helper answers for files and not for folders. So it is asked for a file, and the
    /// file's folder is taken.
    /// </summary>
    internal static class PlayerFiles
    {
        /// <summary>
        /// The folder in which the game would keep this file of the player's, or null with
        /// the reason. It is called before the log is open, so the reason is handed back
        /// for the log's first lines and not logged here.
        /// </summary>
        public static string? FolderOf(string folder, string fileName, out string? failure)
        {
            failure = null;
            try
            {
                IPlatformFileHelper? helper = Common.PlatformFileHelper;
                if (helper == null)
                {
                    failure = "the game has no file helper yet";
                    return null;
                }

                string? file = helper.GetFileFullPath(
                    new PlatformFilePath(new PlatformDirectoryPath(PlatformFileType.User, folder), fileName));
                string? found = string.IsNullOrWhiteSpace(file) ? null : Path.GetDirectoryName(file);
                if (string.IsNullOrWhiteSpace(found))
                {
                    failure = "the game's file helper named no folder";
                    return null;
                }

                return found;
            }
            catch (Exception exception)
            {
                failure = exception.GetType().Name + ": " + exception.Message;
                return null;
            }
        }
    }
}
