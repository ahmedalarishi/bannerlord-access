using System.Globalization;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// A value that goes into a text of the mod's own, by the name the text gives it (round
    /// 129): a number, which a translation may decide by, or a text, which reaches the line
    /// as it was given.
    /// </summary>
    public readonly struct TextValue
    {
        private TextValue(string name, int? number, string? text)
        {
            Name = name;
            Number = number;
            Text = text;
        }

        public string Name { get; }

        /// <summary>The number, where the value is one.</summary>
        public int? Number { get; }

        /// <summary>The text, where the value is one.</summary>
        public string? Text { get; }

        /// <summary>How the value is written into a line: a number in digits, a text as it is.</summary>
        public string Written => Number.HasValue ? Number.Value.ToString(CultureInfo.InvariantCulture) : Text ?? string.Empty;

        public static TextValue Of(string name, int number) => new TextValue(name, number, null);

        public static TextValue Of(string name, string text) => new TextValue(name, null, text ?? string.Empty);
    }
}
