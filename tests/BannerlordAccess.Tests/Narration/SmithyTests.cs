using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What the smithy's tests share (round 122): one smithy, its lists as the screen's
    /// registration builds them, and the keys a player presses on a row.
    /// </summary>
    public abstract class SmithyTests : ScreenBuilderTests
    {
        protected const string NoAction = "No action here.";

        private static readonly Lazy<ScreenDescriptor> Registered = new Lazy<ScreenDescriptor>(() =>
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(SmithyTypes.Root + "CraftingVM")!;
        });

        private protected FakeSmithy Smithy { get; } = new FakeSmithy();

        private protected static ScreenDescriptor Screen => Registered.Value;

        private protected ListSource Source() => Screen.CustomListSource!(Smithy, Log)!;

        /// <summary>The list of one of the screen's popups, found by the property the popup stands in.</summary>
        private protected ListSource Popup(string property) =>
            PopupScreen(property).PopupListSource!(ReflectionAccess.ReadProperty<object>(Smithy, property, Log)!, Smithy, Log)!;

        private protected static ScreenDescriptor PopupScreen(string property) => PopupOf(Screen, property);

        private static ScreenDescriptor PopupOf(ScreenDescriptor screen, string property) =>
            screen.AutoPopups!.Single(popup => popup.PopupProperty == property).Descriptor;

        /// <summary>The smithy as the registration builds it with this side of the game behind it (round 139), this dialog for a name (round 150), and these keys (round 153).</summary>
        private protected static ScreenDescriptor ScreenWith(ISmithyGame game, INameDialog? names = null, KeyBindings? keys = null)
        {
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(registry, new ModSettings(), new FakeItemPopup(), game, noGame, names ?? noGame, keys: keys);
            return registry.Find(SmithyTypes.Root + "CraftingVM")!;
        }

        /// <summary>One of the screen's popups, with this side of the game behind it.</summary>
        private protected static ScreenDescriptor PopupScreenWith(ISmithyGame game, string property, INameDialog? names = null) =>
            PopupOf(ScreenWith(game, names), property);

        /// <summary>Period on a row, with this side of the game behind the screen.</summary>
        private protected string? Inspect(ISmithyGame game, string start)
        {
            ScreenDescriptor screen = ScreenWith(game);
            ListSource source = screen.CustomListSource!(Smithy, Log)!;
            return screen.ItemInspect!(source.ItemAt!(Find(source, start))!, Log);
        }

        /// <summary>The tab as the screen says it when it comes up.</summary>
        private protected string? TabLine() => Screen.TabAnnounce!(Smithy, Log);

        /// <summary>What the screen does once when a tab has come up, before it says it.</summary>
        private protected void TabShown() => Screen.TabShown!(Smithy, Log);

        /// <summary>The first row that starts with these words.</summary>
        private protected static int Find(ListSource source, string start)
        {
            int index = Array.FindIndex(Spoken(source), row => row.StartsWith(start, StringComparison.Ordinal));
            Assert.True(index >= 0, $"No row starts with '{start}':\n{string.Join("\n", Spoken(source))}");
            return index;
        }

        /// <summary>A row as the arrows read it, its state included and its place in the list left out.</summary>
        private protected static string Read(ListSource source, string start)
        {
            var navigator = new ListNavigator(source);
            navigator.TryFocusIndex(Find(source, start));
            string line = TextSanitizer.Sanitize(navigator.ReadCurrent());
            return line.Substring(0, line.LastIndexOf(", ", StringComparison.Ordinal));
        }

        /// <summary>Space on a row: what it says; null when the row leaves the saying to what it opened.</summary>
        private protected static string? Press(ListSource source, string start) => Press(source, Find(source, start));

        /// <summary>Shift plus Enter: the screen's big button, wherever the cursor is.</summary>
        private protected static string? PressMain(ListSource source) =>
            Press(source, new ListNavigator(source).FindMainRow()!.Value);

        private static string? Press(ListSource source, int index)
        {
            ActivationResult result = new ListNavigator(source).Activate(index);
            return result.Activated && !result.Speak ? null : result.Announcement;
        }

        /// <summary>Right (1) or Left (-1) on a row.</summary>
        private protected static string? Adjust(ListSource source, string start, int direction) =>
            source.AdjustAt!(Find(source, start), direction);

        /// <summary>Period on a row.</summary>
        private protected string? Inspect(ListSource source, string start) =>
            Screen.ItemInspect!(source.ItemAt!(Find(source, start))!, Log);

        /// <summary>The rows the heading key stops at.</summary>
        private protected static string[] HeadingStops(ListSource source)
        {
            string[] rows = Spoken(source);
            return Marks(source)
                .Select((marks, index) => (marks, index))
                .Where(row => (row.marks & (RowMarks.Heading | RowMarks.SectionStart)) != 0)
                .Select(row => rows[row.index])
                .ToArray();
        }
    }
}
