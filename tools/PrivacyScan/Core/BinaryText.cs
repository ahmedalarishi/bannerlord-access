using System;
using System.Text;

namespace BannerlordAccess.PrivacyScan.Core
{
    /// <summary>
    /// Turns a file's bytes into text the rules can read. Text files are decoded by their
    /// byte order mark (UTF-8 without one). Programs, libraries and debug files are read
    /// three ways at once, because a build writes folder paths into them both as single
    /// bytes and as the two-byte characters .NET strings use, at even and at odd offsets.
    /// </summary>
    public static class BinaryText
    {
        /// <summary>How far git itself looks for a zero byte before calling a file binary.</summary>
        private const int ProbeLength = 8000;

        public static bool LooksBinary(byte[] bytes)
        {
            if (HasUtf16Mark(bytes))
            {
                return false;
            }

            int probe = Math.Min(bytes.Length, ProbeLength);
            for (int i = 0; i < probe; i++)
            {
                if (bytes[i] == 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A text file's content: UTF-16 by its mark, otherwise UTF-8.</summary>
        public static string DecodeText(byte[] bytes)
        {
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            }

            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
            }

            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            }

            return Encoding.UTF8.GetString(bytes);
        }

        /// <summary>
        /// Everything readable in a binary file, as lines: the bytes as UTF-8, then as
        /// two-byte characters from offset 0, then from offset 1. Whatever is not a
        /// character of text becomes a line break, so each embedded string ends where it ends.
        /// </summary>
        public static string ExtractStrings(byte[] bytes)
        {
            char[] single = Encoding.UTF8.GetChars(bytes);
            char[] even = Encoding.Unicode.GetChars(bytes, 0, bytes.Length & ~1);
            char[] odd = bytes.Length > 1
                ? Encoding.Unicode.GetChars(bytes, 1, (bytes.Length - 1) & ~1)
                : new char[0];

            var all = new char[single.Length + even.Length + odd.Length + 2];
            single.CopyTo(all, 0);
            all[single.Length] = '\n';
            even.CopyTo(all, single.Length + 1);
            all[single.Length + 1 + even.Length] = '\n';
            odd.CopyTo(all, single.Length + even.Length + 2);

            for (int i = 0; i < all.Length; i++)
            {
                char c = all[i];
                if (c < ' ' || c == '\u007f' || c == '�')
                {
                    all[i] = '\n';
                }
            }

            return new string(all);
        }

        private static bool HasUtf16Mark(byte[] bytes)
        {
            return bytes.Length >= 2
                && ((bytes[0] == 0xFF && bytes[1] == 0xFE) || (bytes[0] == 0xFE && bytes[1] == 0xFF));
        }
    }
}
