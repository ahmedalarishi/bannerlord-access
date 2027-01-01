using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Tests.Audio;
using BannerlordAccess.Tests.Input;
using BannerlordAccess.Tests.PrivacyScan;
using Xunit;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>The order in which the classes of a run begin (<see cref="ToolsFirst"/>), and that this run has it (round 171).</summary>
    public sealed class ToolsFirstTests
    {
        private static readonly Assembly Tests = typeof(ToolsFirstTests).Assembly;

        [Fact]
        public void The_tools_begin_first_and_the_sounds_behind_them_and_the_count_comes_last_and_none_is_lost()
        {
            var assembly = new TestAssembly(Reflector.Wrap(Tests));
            ITestCollection Of(Type type) => new TestCollection(assembly, null, "Test collection for " + type.FullName);
            ITestCollection Shared(Type definition, string name) => new TestCollection(assembly, Reflector.Wrap(definition), name);
            ITestCollection count = Shared(typeof(CountedLastCollection), CountedLastCollection.Name);
            ITestCollection scratch = Shared(typeof(ScratchRepositoryCollection), ScratchRepositoryCollection.Name);
            ITestCollection[] tools = { scratch, Of(typeof(PushScanTests)), Of(typeof(DevToolsTests)) };
            ITestCollection[] sounds = { Of(typeof(CueSoundsTests)), Of(typeof(SurroundSweepTests)) };
            ITestCollection[] others = Tests.GetTypes().Where(type => type.Namespace == typeof(KeyPlacesTests).Namespace).Select(Of).ToArray();

            ITestCollection[] ordered = new ToolsFirst().OrderTestCollections(others.Prepend(count).Concat(sounds).Concat(tools)).ToArray();

            Assert.Equal(Names(tools), Names(ordered.Take(tools.Length)));
            Assert.Equal(Names(sounds), Names(ordered.Skip(tools.Length).Take(sounds.Length)));
            Assert.Equal(Names(others), Names(ordered.Skip(tools.Length + sounds.Length).Take(others.Length)));
            Assert.Same(count, ordered.Skip(tools.Length + sounds.Length + others.Length).Single());
        }

        private static IEnumerable<string> Names(IEnumerable<ITestCollection> collections) =>
            collections.Select(collection => collection.DisplayName).OrderBy(name => name, StringComparer.Ordinal);

        /// <summary>
        /// Without the line that names the order xUnit draws by lot, and says nothing. A name that is
        /// not there needs no test: then xUnit ends the run before the first test, and says why.
        /// </summary>
        [Fact]
        public void This_run_is_ordered_so()
        {
            CustomAttributeData named = Assert.Single(Tests.GetCustomAttributesData(), attribute => attribute.AttributeType == typeof(TestCollectionOrdererAttribute));

            Assert.Equal(new[] { typeof(ToolsFirst).FullName, Tests.GetName().Name }, named.ConstructorArguments.Select(argument => (string?)argument.Value));
        }
    }
}
