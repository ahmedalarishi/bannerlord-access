namespace BannerlordAccess.Services
{
    /// <summary>
    /// The F press that stands the player up must not sit them back down (round 87,
    /// log-proven: every "Standing up." was followed three milliseconds later by the
    /// mod's own "Sitting via F", because the game's handler runs first in the frame
    /// and the mod's fallback then saw a free-standing player with no focus). The
    /// game's object-release event notes the moment; for a short grace after it the
    /// mod's F paths stay silent. Pure; the mission clock is supplied by the caller.
    /// </summary>
    public sealed class StandUpGrace
    {
        public const float Seconds = 1f;

        private float? _releasedAt;

        public void Note(float now) => _releasedAt = now;

        public bool Blocks(float now) =>
            _releasedAt.HasValue && now >= _releasedAt.Value && now - _releasedAt.Value < Seconds;

        public void Reset() => _releasedAt = null;
    }
}
