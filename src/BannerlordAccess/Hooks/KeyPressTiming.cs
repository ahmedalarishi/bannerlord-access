using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BannerlordAccess.Services;
using TaleWorlds.InputSystem;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// Measures the mod's key handling in one frame and hands a slow one to
    /// <see cref="KeyPressCost"/>, which decides what the log says (round 115), together with
    /// what the log and the speech took of it (round 121). In the common frame this costs two
    /// clock reads and the runtime's two counts; only a frame over the limit asks the game
    /// which keys went down in it.
    /// </summary>
    internal static class KeyPressTiming
    {
        private static readonly InputKey[] Keys = Enum.GetValues(typeof(InputKey)).Cast<InputKey>().Distinct().ToArray();
        private static readonly KeyPressCost Cost = new KeyPressCost();

        /// <summary>The clock's reading at the start of the work.</summary>
        public static long Start() => SubModule.OutputCost.BeginKeyPress();

        public static void Finish(long started, string place, LogService log)
        {
            double milliseconds = (Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency;
            if (milliseconds <= KeyPressCost.LimitMilliseconds)
            {
                return;
            }

            try
            {
                string parts = SubModule.OutputCost.DescribeKeyPress();
                List<string> pressed = Keys.Where(TaleWorlds.InputSystem.Input.IsKeyPressed).Select(key => key.ToString()).ToList();
                string? line = Cost.Note(pressed, place, milliseconds, parts);
                if (line != null)
                {
                    log.Info(line);
                }
            }
            catch (Exception exception)
            {
                log.WarnOnce("Timing a key press failed: " + exception.GetType().Name + ": " + exception.Message);
            }
        }
    }
}
