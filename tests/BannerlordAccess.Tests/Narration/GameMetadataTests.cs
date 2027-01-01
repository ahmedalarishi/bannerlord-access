using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The game's assemblies are opened once for tests that read them one after the other, and no
    /// two tests have the same ones at one time.
    /// </summary>
    public class GameMetadataTests
    {
        [Fact]
        public void What_a_test_is_done_with_goes_to_the_next_and_two_at_one_time_have_each_their_own()
        {
            // A place of its own to hand them on, so that no other class's test takes them in between.
            var doneWith = new ConcurrentBag<GameMetadata.Opened>();
            var first = new GameMetadata(doneWith);
            IReadOnlyList<Assembly> opened = first.Assemblies;
            using (var beside = new GameMetadata(doneWith))
            {
                Assert.NotSame(opened, beside.Assemblies);
                Assert.Equal(opened.Count, beside.Assemblies.Count);

                // Disposed twice, it still hands them on only once.
                first.Dispose();
                first.Dispose();
                Assert.Same(opened, Assert.Single(doneWith).Assemblies);

                using (var next = new GameMetadata(doneWith))
                {
                    Assert.Same(opened, next.Assemblies);
                    Assert.Empty(doneWith);
                }
            }

            Assert.Equal(2, doneWith.Count);
        }

        [Fact]
        public void One_that_handed_them_on_reads_nothing_any_more()
        {
            var game = new GameMetadata();
            Assert.NotEmpty(game.Assemblies);

            game.Dispose();

            Assert.Throws<ObjectDisposedException>(() => game.Assemblies);
            Assert.Throws<ObjectDisposedException>(() => game.Find("TaleWorlds.Core.GameEntity"));
            Assert.Throws<ObjectDisposedException>(() => game.Mod);
        }
    }
}
