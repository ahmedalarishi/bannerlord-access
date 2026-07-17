using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>Category names for grouped target browsing (Shift+brackets switch groups).</summary>
    public static class NavTargetCategories
    {
        public const string PointsOfInterest = "Points of interest";
        public const string Items = "Items";
        public const string Characters = "Characters";
    }

    /// <summary>
    /// A navigable point of interest in the current mission, re-read live on every query —
    /// positions are never cached across announcements.
    /// </summary>
    public sealed class NavTarget
    {
        public NavTarget(
            string id, string name, float x, float y, float z,
            string category = NavTargetCategories.PointsOfInterest)
        {
            Id = id;
            Name = name;
            X = x;
            Y = y;
            Z = z;
            Category = category;
        }

        /// <summary>Stable identity across re-queries (selection survives list reordering).</summary>
        public string Id { get; }

        public string Name { get; }

        public float X { get; }

        public float Y { get; }

        public float Z { get; }

        public string Category { get; }
    }

    /// <summary>Live player pose: position plus the ground-plane facing direction.</summary>
    public readonly struct NavPlayerState
    {
        public NavPlayerState(float x, float y, float z, float facingX, float facingY)
        {
            X = x;
            Y = y;
            Z = z;
            FacingX = facingX;
            FacingY = facingY;
        }

        public float X { get; }

        public float Y { get; }

        public float Z { get; }

        public float FacingX { get; }

        public float FacingY { get; }
    }

    /// <summary>
    /// Supplies navigation targets for the current mission. Implementations decide their own
    /// applicability (contribute nothing when their mission type isn't active) and must
    /// re-query the game live on every call.
    /// </summary>
    public interface IMissionNavTargetSource
    {
        void Collect(List<NavTarget> into);
    }
}
