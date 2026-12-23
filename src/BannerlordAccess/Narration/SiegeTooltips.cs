using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// What the mouse shows over a siege on the campaign map (round 163): over a kind of engine that
    /// can be chosen, over an engine on its place, and over a wall. The game has one public helper
    /// for all of them, in an assembly that the mod is not built against, and it gives a tooltip's
    /// rows (SandBoxUIHelper, read from the game's code, v1.5.7). They are asked for at every call.
    /// </summary>
    internal sealed class SiegeTooltips
    {
        /// <summary>The game's helper, by its full name.</summary>
        internal const string GamesHelper = "SandBox.ViewModelCollection.SandBoxUIHelper";

        private readonly Type? _helper;
        private readonly LogService _log;

        /// <param name="helper">The game's helper; null where the game has none by that name.</param>
        internal SiegeTooltips(Type? helper, LogService log)
        {
            _helper = helper;
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>The game's helper, from the library that its view of a siege is from; null where it is not there.</summary>
        internal static Type? HelperBeside(object view) => view.GetType().Assembly.GetType(GamesHelper);

        /// <summary>A kind of engine: its name, what it is, what it costs. Null where the game says nothing.</summary>
        internal string? OfAKind(object? kind) => Whole(KindsRows(kind));

        /// <summary>An engine on its place: its kind, and how it stands.</summary>
        internal string? OfAnEngine(object? engine) => Whole(EnginesRows(engine));

        /// <summary>One wall section of a settlement, by the game's number for it, which begins at 0.</summary>
        internal string? OfAWall(object settlement, int number) => Whole(WallsRows(settlement, number));

        /// <summary>
        /// How an engine on its place stands, in the game's words: "In Progress: 40%", "Currently
        /// Building". The game's tooltip has all that is true of its kind before that, and the place's
        /// row leaves it to Period.
        /// </summary>
        internal IReadOnlyList<string> HowItStands(object? engine)
        {
            List<string> lines = TooltipReader.Lines(EnginesRows(engine), _log);
            foreach (string line in TooltipReader.Lines(KindsRows(ReflectionAccess.ReadProperty<object>(engine, "SiegeEngine", _log)), _log))
            {
                lines.Remove(line);
            }

            return lines;
        }

        /// <summary>How a wall section stands: "Hit Points: 85% (425 / 500)", or "Breached".</summary>
        internal IReadOnlyList<string> HowAWallStands(object settlement, int number) =>
            TooltipReader.Lines(WallsRows(settlement, number), _log, withoutTitle: true);

        private string? Whole(IEnumerable rows) => TooltipReader.ComposeRows(rows, _log);

        private IEnumerable KindsRows(object? kind) => Rows("GetSiegeEngineTooltip", kind);

        private IEnumerable EnginesRows(object? engine) => Rows("GetSiegeEngineInProgressTooltip", engine);

        private IEnumerable WallsRows(object settlement, int number) => Rows("GetWallSectionTooltip", settlement, number);

        private IEnumerable Rows(string function, params object?[] of)
        {
            if (of[0] == null)
            {
                return Enumerable.Empty<object>(); // a place without an engine
            }

            if (_helper == null)
            {
                _log.ErrorOnce($"The game has no {GamesHelper}: how a siege's engines and walls stand is not read.");
                return Enumerable.Empty<object>();
            }

            return ReflectionAccess.InvokeStaticFunction(_helper, function, of, _log) as IEnumerable ?? Enumerable.Empty<object>();
        }
    }
}
