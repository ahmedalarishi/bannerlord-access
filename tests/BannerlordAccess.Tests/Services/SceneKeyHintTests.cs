using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The line a scene with navigation targets begins with, once: that navigation is
    /// there, and the scene's keys. Round 135 moved it out of the scene's code as it was.
    /// </summary>
    public class SceneKeyHintTests
    {
        [Fact]
        public void The_hint_says_navigation_is_there_and_names_its_keys()
        {
            Assert.Equal(
                "Navigation available. Brackets cycle targets. Shift brackets, categories. "
                + "M snaps you onto the walking path. Comma faces the target directly. "
                + "Period repeats the directions. Slash plays what is around you, Shift Slash only enemies. Arrows turn the view. "
                + "P picks up. B wields next weapon. Q reads equipment.",
                SceneKeyHint.Line);
        }
    }
}
