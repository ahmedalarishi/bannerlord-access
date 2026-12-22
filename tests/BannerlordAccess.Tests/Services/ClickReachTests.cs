using System;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Whether a click of the mouse would reach a widget (round 159): the game's own rule
    /// (EventManager.CollectEnableWidgetsAt, read from the game's code, v1.5.7), over the widget
    /// and each of its parents.
    /// </summary>
    public class ClickReachTests
    {
        /// <summary>A widget that is on, shows, takes a click and lets its children have theirs.</summary>
        private static readonly ClickGate Open = new ClickGate(isEnabled: true, isVisible: true, takesClicks: true, passesClicksOn: true);

        private static readonly ClickGate Off = new ClickGate(isEnabled: false, isVisible: true, takesClicks: true, passesClicksOn: true);

        private static readonly ClickGate Hidden = new ClickGate(isEnabled: true, isVisible: false, takesClicks: true, passesClicksOn: true);

        private static readonly ClickGate TakesNone = new ClickGate(isEnabled: true, isVisible: true, takesClicks: false, passesClicksOn: true);

        private static readonly ClickGate KeepsThem = new ClickGate(isEnabled: true, isVisible: true, takesClicks: true, passesClicksOn: false);

        [Fact]
        public void An_open_widget_under_open_parents_is_reached()
        {
            Assert.True(ClickReach.Reaches(new[] { Open }));
            Assert.True(ClickReach.Reaches(new[] { Open, Open, Open }));
        }

        [Fact]
        public void One_that_is_off_or_hidden_stops_a_click_wherever_it_stands()
        {
            foreach (ClickGate shut in new[] { Off, Hidden })
            {
                Assert.False(ClickReach.Reaches(new[] { shut, Open, Open }));
                Assert.False(ClickReach.Reaches(new[] { Open, shut, Open }));
                Assert.False(ClickReach.Reaches(new[] { Open, Open, shut }));
            }
        }

        /// <summary>A panel that takes no click itself lets its buttons have theirs: a story notice's stand in one. The button itself has to take it.</summary>
        [Fact]
        public void Taking_a_click_is_asked_of_the_widget_alone()
        {
            Assert.False(ClickReach.Reaches(new[] { TakesNone, Open }));
            Assert.True(ClickReach.Reaches(new[] { Open, TakesNone, TakesNone }));
        }

        /// <summary>A button that keeps clicks from the texts on it is reached. Under a parent that keeps them, as a story notice's picture does once a button was pressed, it is not.</summary>
        [Fact]
        public void Passing_a_click_on_is_asked_of_the_parents_alone()
        {
            Assert.True(ClickReach.Reaches(new[] { KeepsThem, Open }));
            Assert.False(ClickReach.Reaches(new[] { Open, KeepsThem, Open }));
            Assert.False(ClickReach.Reaches(new[] { Open, Open, KeepsThem }));
        }

        [Fact]
        public void Where_there_is_no_widget_nothing_is_reached()
        {
            Assert.False(ClickReach.Reaches(Array.Empty<ClickGate>()));
        }
    }
}
