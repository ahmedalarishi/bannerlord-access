using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The words an option's row adds to what the game shows (round 131, the translation's
    /// second family): what kind of option it is, whether a switch is on, and the group
    /// its first row opens. Each is a text of the mod's own, said in the language of the
    /// game's texts where a translation has it, and in English everywhere else. The game's
    /// options screen, the campaign start screen and every checkbox of the game's that the
    /// mod reads take them from here. The mod's own options screen words its switches in
    /// its own table, beside names of its own in English, and is not of this family.
    /// </summary>
    internal static class OptionWords
    {
        internal static readonly ModText ToggleText = new ModText("BannerlordAccess.Option.Toggle", "toggle");

        internal static readonly ModText SliderText = new ModText("BannerlordAccess.Option.Slider", "slider");

        internal static readonly ModText SelectorText = new ModText("BannerlordAccess.Option.Selector", "selector");

        internal static readonly ModText ButtonText = new ModText("BannerlordAccess.Option.Button", "button");

        internal static readonly ModText NumberText = new ModText("BannerlordAccess.Option.Number", "number");

        internal static readonly ModText OnText = new ModText("BannerlordAccess.Option.On", "on");

        internal static readonly ModText OffText = new ModText("BannerlordAccess.Option.Off", "off");

        internal static readonly ModText FirstRowOfGroupText = new ModText("BannerlordAccess.Option.GroupFirstRow", "{GROUP} group. {ROW}");

        /// <summary>An option that is on or off: the game shows a checkbox.</summary>
        public static string Toggle() => Words.Say(ToggleText);

        /// <summary>An option set along a range.</summary>
        public static string Slider() => Words.Say(SliderText);

        /// <summary>An option chosen from a list, one choice at a time.</summary>
        public static string Selector() => Words.Say(SelectorText);

        /// <summary>An option that does something when pressed.</summary>
        public static string Button() => Words.Say(ButtonText);

        /// <summary>An option that holds a whole number, such as the campaign's world seed.</summary>
        public static string Number() => Words.Say(NumberText);

        /// <summary>Whether a switch, or a checkbox of the game's, is on.</summary>
        public static string OnOrOff(bool on) => Words.Say(on ? OnText : OffText);

        /// <summary>
        /// A group's first row, after the group it opens, by the game's name for it: "Volumes
        /// group. Master Volume, slider, 80". The sign between the two comes from the language
        /// file with the word (round 132): a screen reader may speak the mod's period in
        /// another language.
        /// </summary>
        public static string FirstRowOfGroup(string group, string row) =>
            Words.Say(FirstRowOfGroupText, TextValue.Of("GROUP", group), TextValue.Of("ROW", row));
    }
}
