using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The keyboard as a scripted thing to take and give back.</summary>
    internal sealed class FakeModalHost : IModalHost
    {
        /// <summary>When set, the next take is refused with this sentence.</summary>
        public string? Refuse;

        /// <summary>When set, the host says at the next frame that what it held is lost.</summary>
        public bool Lose;

        public int Taken;

        public int Released;

        public int Kept;

        /// <summary>When set, a dialog of the game is over the mod's screen and has the keys.</summary>
        public bool DialogOnTop;

        public bool IsHeld { get; private set; }

        public bool HasKeyboard => IsHeld && !DialogOnTop;

        public bool TryTake(out string? refusal)
        {
            refusal = Refuse;
            if (Refuse != null)
            {
                return false;
            }

            Taken++;
            IsHeld = true;
            return true;
        }

        public void Release()
        {
            if (IsHeld)
            {
                Released++;
            }

            IsHeld = false;
        }

        public bool Keep()
        {
            Kept++;
            if (Lose)
            {
                IsHeld = false;
                return false;
            }

            return IsHeld;
        }
    }
}
