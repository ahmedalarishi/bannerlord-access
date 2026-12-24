using System;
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

        /// <summary>The screen that asked last, as a refusal of the game's side names it.</summary>
        public string? AskedFor;

        public int Released;

        public int Kept;

        /// <summary>When set, a dialog of the game is over the mod's screen and has the keys.</summary>
        public bool DialogOnTop;

        /// <summary>
        /// What a test does as the keyboard is taken, and as it is given back: in the game
        /// another layer has it then, and the game says so when it is asked.
        /// </summary>
        public Action? OnTaken;

        public Action? OnReleased;

        public bool IsHeld { get; private set; }

        public bool HasKeyboard => IsHeld && !DialogOnTop;

        public bool TryTake(string screen, out string? refusal)
        {
            AskedFor = screen;
            refusal = Refuse;
            if (Refuse != null)
            {
                return false;
            }

            Taken++;
            IsHeld = true;
            OnTaken?.Invoke();
            return true;
        }

        public void Release()
        {
            if (IsHeld)
            {
                Released++;
                IsHeld = false;
                OnReleased?.Invoke();
            }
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
