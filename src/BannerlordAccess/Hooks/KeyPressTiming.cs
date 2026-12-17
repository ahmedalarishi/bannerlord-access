using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Services;
using TaleWorlds.InputSystem;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// Measures the mod's key handling in one frame and hands a slow one to
    /// <see cref="KeyPressCost"/>, which decides what the log says (round 115), together with
    /// what the log and the speech took of it (round 121). In the common frame this costs two
    /// clock reads and the runtime's two counts; only a frame over the limit asks the game
    /// which keys went down in it. One for the whole game, made by the start and handed to
    /// each scene (round 132; static before), so a slow key is compared with the slowest
    /// before it in the same way as ever.
    /// </summary>
    internal sealed class KeyPressTiming : IKeyPressTiming
    {
        private static readonly InputKey[] Keys = Enum.GetValues(typeof(InputKey)).Cast<InputKey>().Distinct().ToArray();
        private readonly KeyPressCost _cost = new KeyPressCost();
        private readonly OutputCost _outputCost;
        private readonly IInputSource _keyboard;
        private readonly LogService _log;

        /// <param name="outputCost">What the log and the speech cost: the start's one, which both report to.</param>
        /// <param name="keyboard">The keyboard, asked for every key of the game's, also those the mod has no name for.</param>
        /// <param name="log">Where a slow key press is written.</param>
        public KeyPressTiming(OutputCost outputCost, IInputSource keyboard, LogService log)
        {
            _outputCost = outputCost ?? throw new ArgumentNullException(nameof(outputCost));
            _keyboard = keyboard ?? throw new ArgumentNullException(nameof(keyboard));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>The clock's reading at the start of the work.</summary>
        public long Start() => _outputCost.BeginKeyPress();

        public void Finish(long started, string place)
        {
            double milliseconds = (Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency;
            if (milliseconds <= KeyPressCost.LimitMilliseconds)
            {
                return;
            }

            try
            {
                string parts = _outputCost.DescribeKeyPress();
                List<string> pressed = Keys.Where(key => _keyboard.IsKeyPressed(GameInputSource.Of(key))).Select(key => key.ToString()).ToList();
                string? line = _cost.Note(pressed, place, milliseconds, parts);
                if (line != null)
                {
                    _log.Info(line);
                }
            }
            catch (Exception exception)
            {
                _log.WarnOnce("Timing a key press failed: " + exception.GetType().Name + ": " + exception.Message);
            }
        }
    }
}
