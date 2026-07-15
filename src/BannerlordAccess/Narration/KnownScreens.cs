namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Every screen the mod narrates, as data. Adding a screen means adding a registration
    /// here — no new hook code. Type names are strings so nothing here loads game assemblies.
    /// All names below are verified against decompiled v1.4.7 binaries.
    /// </summary>
    public static class KnownScreens
    {
        public static void RegisterAll(ScreenDescriptorRegistry registry)
        {
            // GauntletInitialScreen.OnInitialize: LoadMovie("InitialScreen", new InitialMenuVM(...))
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.InitialMenu.InitialMenuVM",
                new ScreenDescriptor("Main menu")
                {
                    ListPropertyName = "MenuOptions",
                    ItemTextProperty = "NameText",
                    ItemDisabledProperty = "IsDisabled",
                    ItemHiddenProperty = "IsHidden",
                    ItemActivateMethod = "ExecuteAction",
                });
        }
    }
}
