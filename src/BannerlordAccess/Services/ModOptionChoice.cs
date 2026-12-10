namespace BannerlordAccess.Services
{
    /// <summary>One thing an option can be set to: what the settings file holds, and the words spoken for it.</summary>
    internal sealed class ModOptionChoice
    {
        public ModOptionChoice(string value, string words)
        {
            Value = value;
            Words = words;
        }

        public string Value { get; }

        public string Words { get; }
    }
}
