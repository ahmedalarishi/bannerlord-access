using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The word of each key on a US keyboard (round 146), which is the manual's: a sign by its
    /// name, a letter and a digit by themselves, a key of the numpad with "Numpad" before it. The
    /// left and the right Ctrl have one word, and so have the two Shifts and the two Alts. What a
    /// player hears is <see cref="KeyNames"/>', which follows their own keyboard (round 164).
    /// </summary>
    internal static class UsKeyNames
    {
        internal const string Numpad = "Numpad";

        internal static string Of(Key key) => key switch
        {
            Key.BackSpace => "Backspace",
            Key.SemiColon => "Semicolon",
            Key.EqualsSign => "Equals",
            Key.OpenBraces => "left bracket",
            Key.CloseBraces => "right bracket",
            Key.LeftControl or Key.RightControl => "Ctrl",
            Key.LeftShift or Key.RightShift => "Shift",
            Key.LeftAlt or Key.RightAlt => "Alt",
            Key.NumpadPlus => Numpad + " plus",
            Key.NumpadMinus => Numpad + " minus",
            Key.NumpadMultiply => Numpad + " star",
            Key.NumpadSlash => Numpad + " slash",
            Key.NumpadPeriod => Numpad + " period",
            _ => OfMember(key.ToString()),
        };

        /// <summary>The word of a key whose member in <see cref="Key"/> is its word, or nearly: "D7" is the digit 7, "Numpad7" the numpad's.</summary>
        private static string OfMember(string member)
        {
            if (member.Length == 2 && member[0] == 'D')
            {
                return member.Substring(1);
            }

            return member.StartsWith(Numpad, StringComparison.Ordinal) ? Numpad + " " + member.Substring(Numpad.Length) : member;
        }
    }
}
