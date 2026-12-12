using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// A measurement for the log, at each press of the path key (round 121, the owner's
    /// word: measure first). In one session a walk stopped at the end of a fence. The mod
    /// asks the game for a path as if a body had no width, and such a path may run too
    /// close to a fence. So the log gets that way and the one for the player's own body,
    /// from the same spot: whether the two differ says what the width is worth.
    ///
    /// It writes the points as the game gives them, because the guidance leaves out a first
    /// point that is near, which may be the very one that leads away from a fence.
    ///
    /// It changes nothing the player hears or does, and goes out once the cause is settled.
    /// </summary>
    internal sealed class PathWidthNote
    {
        /// <summary>How many of a way's points the line names: the stretch the player walks next.</summary>
        private const int PointsNamed = 3;

        private const double SamePlaceMeters = 0.01;

        private readonly IPathPointSource _paths;
        private readonly Func<float> _bodyRadius;
        private readonly LogService _log;

        public PathWidthNote(IPathPointSource paths, Func<float> bodyRadius, LogService log)
        {
            _paths = paths;
            _bodyRadius = bodyRadius;
            _log = log;
        }

        public void Write(NavPlayerState player, NavTarget target)
        {
            try
            {
                float radius = _bodyRadius();
                IReadOnlyList<(float X, float Y)>? asToday = Ask(player, target, 0f);
                IReadOnlyList<(float X, float Y)>? forTheBody = Ask(player, target, radius);
                _log.Info(string.Format(
                    CultureInfo.InvariantCulture,
                    "Way to {0} from {1:F2}, {2:F2}: {3}. For a body of {4:F2} m: {5}.",
                    target.Name,
                    player.X,
                    player.Y,
                    Describe(player, target, asToday, 0f),
                    radius,
                    AreTheSame(asToday, forTheBody) ? "the same" : Describe(player, target, forTheBody, radius)));
            }
            catch (Exception exception)
            {
                _log.Error("The way for the player's body could not be measured.", exception);
            }
        }

        private IReadOnlyList<(float X, float Y)>? Ask(NavPlayerState player, NavTarget target, float radius)
        {
            return _paths.GetPathPoints(player.X, player.Y, player.Z, target.X, target.Y, target.Z, radius);
        }

        /// <summary>
        /// Which of the game's answers left no way (round 129): the log of one session had
        /// "none" one meter from a fighter, and could not tell a place off the mesh from a
        /// search that failed.
        ///
        /// Since round 145 it also says where the two faces lie, and what the game answers
        /// from the body's own place: <see cref="FaceNote"/> and <see cref="BodysOwnAnswer"/>
        /// say what each is for.
        /// </summary>
        internal static string WhyNone(PathAnswer answer)
        {
            if (!answer.HasScene)
            {
                return "none, no scene to ask";
            }

            string said;
            if (!answer.StartOnMesh || !answer.TargetOnMesh)
            {
                said = !answer.StartOnMesh && !answer.TargetOnMesh
                    ? "none, no mesh at the start and none at the target"
                    : !answer.StartOnMesh ? "none, no mesh at the start" : "none, no mesh at the target";
            }
            else
            {
                said = $"none, {Search(answer.GameSaidYes, answer.Points)}, {(answer.OnOneFace ? "on one face" : "between two faces")}";
            }

            if (answer.FacesAsked)
            {
                said += "; the start's face " + (answer.StartFace is FaceNote start ? "is on " + Lies(start, ", its", "the body") : "has no record")
                    + "; the target's face " + (answer.TargetFace is FaceNote target ? "is on " + Lies(target, ", its", "it") : "has no record");
            }

            if (answer.BodysOwn is BodysOwnAnswer own)
            {
                said += !own.HasFace
                    ? "; the body's own place as the game keeps it has no face"
                    : "; from the body's own place as the game keeps it, on "
                        + (own.Face is FaceNote face ? Lies(face, " with its", "the body") : "a face with no record")
                        + ", " + Search(own.GameSaidYes, own.Points);
            }

            return said;
        }

        private static string Search(bool gameSaidYes, int points)
        {
            return gameSaidYes
                ? string.Format(CultureInfo.InvariantCulture, "the game says yes with {0} points", points)
                : "the game says no";
        }

        /// <summary>A face's part of the mesh and its height, in words: "island 1, its middle 6.80 m above the body".</summary>
        private static string Lies(FaceNote face, string its, string above)
        {
            // By the number as it is written: a height that rounds to nothing is not "below".
            double written = Math.Round(face.MiddleAbove, 2, MidpointRounding.AwayFromZero);
            return string.Format(
                CultureInfo.InvariantCulture,
                "island {0}{1} middle {2:F2} m {3} {4}",
                face.Island,
                its,
                Math.Abs(written),
                written < 0 ? "below" : "above",
                above);
        }

        private string Describe(NavPlayerState player, NavTarget target, IReadOnlyList<(float X, float Y)>? way, float radius)
        {
            if (way == null)
            {
                return WhyNone(_paths.AskAgain(player.X, player.Y, player.Z, target.X, target.Y, target.Z, radius));
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} points, {1:F2} m, first {2}",
                way.Count,
                PathGuide.RemainingDistance(player.X, player.Y, way, 0),
                string.Join("; ", way.Take(PointsNamed).Select(point => string.Format(CultureInfo.InvariantCulture, "{0:F2} {1:F2}", point.X, point.Y))));
        }

        private static bool AreTheSame(IReadOnlyList<(float X, float Y)>? one, IReadOnlyList<(float X, float Y)>? other)
        {
            if (one == null || other == null)
            {
                return one == other;
            }

            return one.Count == other.Count
                && one.Zip(other, (a, b) => Math.Abs(a.X - b.X) < SamePlaceMeters && Math.Abs(a.Y - b.Y) < SamePlaceMeters).All(same => same);
        }
    }
}
