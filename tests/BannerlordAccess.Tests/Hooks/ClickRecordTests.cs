using System;
using System.IO;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Hooks;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Hooks
{
    /// <summary>
    /// The game's records of the last click, which the mod leaves on a widget as a real click
    /// leaves them (round 154, Hooks/ClickRecord.cs). The hook needs the running game and
    /// cannot run here; every member of the game's that it and the encyclopedia's search box
    /// reach by name is held to the game, read as metadata. The compiler checks the rest.
    /// </summary>
    public sealed class ClickRecordTests : IDisposable
    {
        private const string Widget = "TaleWorlds.GauntletUI.BaseTypes.Widget";

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private readonly GameMetadata _game = new GameMetadata();

        public void Dispose() => _game.Dispose();

        /// <summary>
        /// The widget the mouse last went down on, and the one it last came up on: properties of
        /// the layer's event manager that hold a widget, with a setter the game keeps to itself
        /// (EventManager, v1.5.7). The mod writes them through that setter.
        /// </summary>
        [Theory]
        [InlineData(ClickRecord.PressedOn)]
        [InlineData(ClickRecord.ReleasedOn)]
        public void Each_record_is_a_widget_that_the_event_manager_keeps(string record)
        {
            PropertyInfo? property = _game.Find("TaleWorlds.GauntletUI.EventManager")
                .GetProperty(record, BindingFlags.Instance | BindingFlags.Public);

            Assert.NotNull(property);
            Assert.Equal(Widget, property!.PropertyType.FullName);
            Assert.NotNull(property.GetGetMethod());
            Assert.NotNull(property.GetSetMethod(nonPublic: true));
        }

        /// <summary>
        /// The encyclopedia's search box hands its press on to the search bar as the event a
        /// real press fires (round 150): a protected method of the widget's, found by its name.
        /// </summary>
        [Fact]
        public void The_search_box_fires_its_press_through_the_widgets_own_method()
        {
            MethodInfo? fired = _game.Find(Widget)
                .GetMethods(BindingFlags.Instance | BindingFlags.NonPublic)
                .SingleOrDefault(method => method.Name == "EventFired");

            Assert.NotNull(fired);
            Assert.Equal(
                new[] { "System.String", "System.Object[]" },
                fired!.GetParameters().Select(parameter => parameter.ParameterType.FullName));
            Assert.Contains(
                "GetMethod(\"EventFired\"",
                File.ReadAllText(Path.Combine(Root, "src", "BannerlordAccess", "Hooks", "EncyclopediaSearchFieldFocus.cs")));
        }
    }
}
