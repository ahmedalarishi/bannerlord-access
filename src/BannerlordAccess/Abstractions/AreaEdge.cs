namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// Where the player stands to the edge of the scene's area, at one moment: inside, or
    /// outside with the way to the edge's nearest point. Read from the game when it is spoken,
    /// never kept.
    /// </summary>
    public readonly struct AreaEdge
    {
        private AreaEdge(bool isInside, float backX, float backY, float headingX, float headingY)
        {
            IsInside = isInside;
            BackX = backX;
            BackY = backY;
            HeadingX = headingX;
            HeadingY = headingY;
        }

        /// <summary>The player stands inside the area.</summary>
        public static AreaEdge Inside { get; } = new AreaEdge(true, 0f, 0f, 0f, 0f);

        public bool IsInside { get; }

        /// <summary>From the player to the edge's nearest point: meters to the east.</summary>
        public float BackX { get; }

        /// <summary>From the player to the edge's nearest point: meters to the north.</summary>
        public float BackY { get; }

        /// <summary>Where the player's movement goes, as every spoken direction counts from it (NavPlayerState.HeadingX).</summary>
        public float HeadingX { get; }

        public float HeadingY { get; }

        /// <summary>The player stands outside the area.</summary>
        public static AreaEdge Outside(float backX, float backY, float headingX, float headingY) =>
            new AreaEdge(false, backX, backY, headingX, headingY);
    }
}
