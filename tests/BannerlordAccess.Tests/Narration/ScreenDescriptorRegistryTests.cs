using System;
using BannerlordAccess.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    public class ScreenDescriptorRegistryTests
    {
        private class FakeMenuVm
        {
        }

        private class DerivedMenuVm : FakeMenuVm
        {
        }

        private class UnrelatedVm
        {
        }

        private static ScreenDescriptor CreateDescriptor(string screenName)
        {
            return new ScreenDescriptor(screenName)
            {
                ListPropertyName = "MenuOptions",
                ItemTextProperty = "NameText",
            };
        }

        [Fact]
        public void Resolve_ExactTypeNameMatch_ReturnsDescriptor()
        {
            var registry = new ScreenDescriptorRegistry();
            var descriptor = CreateDescriptor("Main menu");
            registry.Register(typeof(FakeMenuVm).FullName!, descriptor);

            Assert.Same(descriptor, registry.Resolve(typeof(FakeMenuVm)));
        }

        [Fact]
        public void Resolve_UnknownType_ReturnsNull()
        {
            var registry = new ScreenDescriptorRegistry();
            Assert.Null(registry.Resolve(typeof(UnrelatedVm)));
        }

        [Fact]
        public void Resolve_DerivedType_FallsBackToBaseTypeDescriptor()
        {
            // A total-conversion mod subclassing a vanilla ViewModel must still narrate.
            var registry = new ScreenDescriptorRegistry();
            var descriptor = CreateDescriptor("Main menu");
            registry.Register(typeof(FakeMenuVm).FullName!, descriptor);

            Assert.Same(descriptor, registry.Resolve(typeof(DerivedMenuVm)));
        }

        [Fact]
        public void Resolve_DerivedRegistrationWins_OverBaseRegistration()
        {
            var registry = new ScreenDescriptorRegistry();
            var baseDescriptor = CreateDescriptor("Base menu");
            var derivedDescriptor = CreateDescriptor("Derived menu");
            registry.Register(typeof(FakeMenuVm).FullName!, baseDescriptor);
            registry.Register(typeof(DerivedMenuVm).FullName!, derivedDescriptor);

            Assert.Same(derivedDescriptor, registry.Resolve(typeof(DerivedMenuVm)));
        }

        [Fact]
        public void Register_DuplicateWithoutOverwrite_Throws()
        {
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeMenuVm).FullName!, CreateDescriptor("First"));

            Assert.Throws<InvalidOperationException>(
                () => registry.Register(typeof(FakeMenuVm).FullName!, CreateDescriptor("Second")));
        }

        [Fact]
        public void Register_DuplicateWithOverwrite_ReplacesDescriptor()
        {
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeMenuVm).FullName!, CreateDescriptor("First"));
            var second = CreateDescriptor("Second");
            registry.Register(typeof(FakeMenuVm).FullName!, second, overwrite: true);

            Assert.Same(second, registry.Resolve(typeof(FakeMenuVm)));
        }
    }
}
