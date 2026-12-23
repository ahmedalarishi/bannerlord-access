namespace BannerlordAccess.Services
{
    /// <summary>
    /// A movement key pressed while seated says so (round 94, the user's ask). The game
    /// locks a seated player in place (AnimationPoint sets LockUserPositions) and stands
    /// them up only on F or the crouch key (ChairUsePoint.OnTick; decompile-verified
    /// v1.5.7); the movement keys do nothing and say nothing. The field log had
    /// walking presses from a board game seat that went nowhere. Spoken once per press:
    /// a held key does not repeat, and a key already held when the player sat down is
    /// not a new press.
    /// </summary>
    public sealed class SeatedMoveNotice
    {
        public static string Line => KeyNames.In("You are sitting. {F} stands you up.");

        private bool _wasPressing;

        public bool ShouldSpeak(bool seated, bool movementInput)
        {
            bool speak = seated && movementInput && !_wasPressing;
            _wasPressing = movementInput;
            return speak;
        }
    }
}
