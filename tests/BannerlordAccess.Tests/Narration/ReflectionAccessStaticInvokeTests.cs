using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 163: a helper of the game's with static functions alone, in an assembly that the mod
    /// is not built against. It is asked at every key, so what goes wrong is logged once.
    /// </summary>
    public class ReflectionAccessStaticInvokeTests
    {
        private class Engine
        {
        }

        private sealed class Ram : Engine
        {
        }

        private static class Helper
        {
            public static string Tell(Engine engine) => "engine " + engine.GetType().Name;

            public static string Tell(Engine engine, int number) => "engine " + number;

            public static string Fail(Engine engine) => throw new InvalidOperationException("planted in the helper");
        }

        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly LogService _log;

        public ReflectionAccessStaticInvokeTests()
        {
            _log = new LogService(_sink);
        }

        [Fact]
        public void TheFunctionThatTakesTheArguments_IsCalled()
        {
            Assert.Equal("engine Ram", ReflectionAccess.InvokeStaticFunction(typeof(Helper), "Tell", new object?[] { new Ram() }, _log));
            Assert.Equal("engine 2", ReflectionAccess.InvokeStaticFunction(typeof(Helper), "Tell", new object?[] { new Ram(), 2 }, _log));
            Assert.Empty(_sink.Entries);
        }

        [Theory]
        [InlineData("NoSuchFunction", "has no static method 'NoSuchFunction'")]
        [InlineData("Fail", "planted in the helper")]
        public void OneThatIsNotThere_AndOneThatThrows_GiveNothing_AndAreLoggedOnce(string function, string said)
        {
            for (int key = 0; key < 2; key++)
            {
                Assert.Null(ReflectionAccess.InvokeStaticFunction(typeof(Helper), function, new object?[] { new Ram() }, _log));
            }

            Assert.Contains(said, Assert.Single(_sink.Entries, entry => entry.Level == LogLevel.Error).Message);
        }
    }
}
