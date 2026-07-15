namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Declarative description of how one screen narrates. Registering a descriptor is all it
    /// takes to make a new screen speak — no per-screen hook code. Property names are resolved
    /// by reflection against the live ViewModel so this type stays free of game references.
    /// </summary>
    public sealed class ScreenDescriptor
    {
        public ScreenDescriptor(string screenName)
        {
            ScreenName = screenName;
        }

        /// <summary>Spoken name announced when the screen appears, e.g. "Main menu".</summary>
        public string ScreenName { get; }

        /// <summary>Name of the ViewModel property holding the navigable item list, e.g. "MenuOptions".</summary>
        public string? ListPropertyName { get; set; }

        /// <summary>Property on a list item that yields its spoken text, e.g. "NameText".</summary>
        public string? ItemTextProperty { get; set; }

        /// <summary>Optional bool property marking an item disabled, e.g. "IsDisabled".</summary>
        public string? ItemDisabledProperty { get; set; }

        /// <summary>Optional bool property marking an item hidden (skipped in navigation), e.g. "IsHidden".</summary>
        public string? ItemHiddenProperty { get; set; }

        /// <summary>Parameterless method on a list item that activates it, e.g. "ExecuteAction".</summary>
        public string? ItemActivateMethod { get; set; }
    }
}
