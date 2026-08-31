using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Some game commands take an argument — the kingdom decision's support-strength
    /// buttons bind OnSupportStrengthChange(int index). The invoker must reach
    /// non-public methods (the game binds those too) and fail loudly, never silently.
    /// </summary>
    public class ReflectionAccessInvokeWithArgsTests
    {
        private sealed class FakeOption
        {
            public int LastIndex { get; private set; } = -1;

            private void OnSupportStrengthChange(int index) => LastIndex = index;
        }

        private readonly LogService _log = new LogService(new FakeLogSink());

        [Fact]
        public void InvokesANonPublicMethodWithAnIntArgument()
        {
            var option = new FakeOption();

            bool invoked = ReflectionAccess.InvokeMethodWithArgs(
                option, "OnSupportStrengthChange", new object[] { 2 }, _log);

            Assert.True(invoked);
            Assert.Equal(2, option.LastIndex);
        }

        [Fact]
        public void AMissingMethodReturnsFalse()
        {
            bool invoked = ReflectionAccess.InvokeMethodWithArgs(
                new FakeOption(), "NoSuchMethod", new object[] { 1 }, _log);

            Assert.False(invoked);
        }
    }
}
