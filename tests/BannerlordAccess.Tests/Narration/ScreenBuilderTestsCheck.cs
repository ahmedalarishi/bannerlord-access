using Xunit;
using Xunit.Sdk;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The quiet log of a screen's tests can fail (round 116): a warning or an error from the
    /// builder fails the test when it ends, and the builder's own debug lines do not.
    /// </summary>
    public class ScreenBuilderTestsCheck
    {
        private sealed class Sample : ScreenBuilderTests
        {
            public void Write(string level, string message)
            {
                switch (level)
                {
                    case "debug":
                        Log.Debug(message);
                        break;
                    case "warning":
                        Log.WarnOnce(message);
                        break;
                    default:
                        Log.Error(message);
                        break;
                }
            }
        }

        [Theory]
        [InlineData("warning", "Type Sample has no property or field 'Nam'; using default.")]
        [InlineData("error", "Type Sample has no parameterless method 'ExecuteSaveLoad'.")]
        public void A_warning_or_an_error_from_the_builder_fails_the_test(string level, string message)
        {
            var sample = new Sample();
            sample.Write(level, message);

            TrueException failure = Assert.Throws<TrueException>(() => sample.Dispose());
            Assert.Contains(message, failure.Message);
        }

        [Fact]
        public void The_builders_own_debug_lines_are_allowed()
        {
            var sample = new Sample();
            sample.Write("debug", "Perk is not in a selectable state.");

            sample.Dispose();
        }
    }
}
