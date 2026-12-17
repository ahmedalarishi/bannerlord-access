using System;
using System.Linq;
using System.Runtime.CompilerServices;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Hooks.HarmonyPatches;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Narration;
using HarmonyLib;
using Xunit;

namespace BannerlordAccess.Tests.Hooks
{
    /// <summary>
    /// The patch over the game's methods that move everything (round 147), put on here by the
    /// Harmony library itself, over a view model of the test's own. Two of the game's methods
    /// only hand on to another (SPInventoryVM.ExecuteBuyAllItems, v1.5.7), and the runtime may
    /// copy so small a method into its caller, where no patch would be met. So the real library
    /// is asked, on the runtime that the game uses too.
    /// </summary>
    [Collection(PatchContextCollection.Name)]
    public sealed class BulkMovePatchTests : IDisposable
    {
        private sealed class FakeScreen
        {
            public int Things { get; private set; } = 5;

            public bool Refuses { get; set; }

            /// <summary>As small as the game's own.</summary>
            public void ExecuteGiveAll() => Give(all: true);

            [MethodImpl(MethodImplOptions.NoInlining)]
            private void Give(bool all)
            {
                if (Refuses)
                {
                    throw new InvalidOperationException("The game's own fault.");
                }

                Things = all ? 0 : Things - 1;
            }
        }

        private readonly Harmony _harmony = new Harmony("bannerlordaccess.tests.bulkmove." + Guid.NewGuid().ToString("N"));
        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly FakeScreen _screen = new FakeScreen();

        public void Dispose()
        {
            PatchContext.Close();
            _harmony.UnpatchAll(_harmony.Id);
        }

        private void PutOn(params string[] methods)
        {
            var log = new LogService(_sink);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(
                typeof(FakeScreen).FullName!,
                new ScreenDescriptor("Trade") { BulkMoves = methods.Select(method => new BulkMove(method, Count)).ToArray() });
            var coordinator = new NarrationCoordinator(_screenReader, registry, log);
            coordinator.OnMovieLoaded("the screen", _screen);
            _screenReader.Announced.Clear();
            PatchContext.Open(log, coordinator, null, null);
            BulkMovePatch.Apply(_harmony, registry.BulkMoves, log);
        }

        private static Func<string> Count(object viewModel, LogService log)
        {
            var screen = (FakeScreen)viewModel;
            int before = screen.Things;
            return () => $"{before - screen.Things} things given.";
        }

        /// <summary>The game's key: a caller that the runtime compiles only after the patch is on, as the game's screens are.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void PressTheGamesKey(FakeScreen screen) => screen.ExecuteGiveAll();

        [Fact]
        public void TheGamesMove_IsWatchedFromBeforeToAfter()
        {
            PutOn("ExecuteGiveAll");

            PressTheGamesKey(_screen);

            Assert.Equal(0, _screen.Things);
            Assert.Equal(("5 things given.", AnnouncementPriority.Interrupt), Assert.Single(_screenReader.Announced));
            Assert.DoesNotContain(_sink.Entries, entry => entry.Level >= LogLevel.Warning);
        }

        /// <summary>After an update of the game's: the log says which key no longer speaks, and the others still do.</summary>
        [Fact]
        public void AMethodTheGameNoLongerHas_IsNamedInTheLog_AndTheOthersAreStillWatched()
        {
            PutOn("ExecuteTakeAll", "ExecuteGiveAll");

            PressTheGamesKey(_screen);

            Assert.Single(_screenReader.Announced);
            string warning = Assert.Single(_sink.Entries, entry => entry.Level >= LogLevel.Warning).Message;
            Assert.Contains("ExecuteTakeAll", warning);
            Assert.Contains(nameof(FakeScreen), warning);
            Assert.Single(_sink.Entries, entry => entry.Level == LogLevel.Info && entry.Message == "The game's moves of everything: 1 of 2 are watched.");
        }

        /// <summary>The mod may have closed the patches' way in, as it does when it unloads: the game's move is the game's.</summary>
        [Fact]
        public void WithTheWayInClosed_TheGameMovesAsEver()
        {
            PutOn("ExecuteGiveAll");
            PatchContext.Close();

            PressTheGamesKey(_screen);

            Assert.Equal(0, _screen.Things);
            Assert.Empty(_screenReader.Announced);
        }

        /// <summary>A fault of the game's own stays the game's: it is neither hidden nor said as a move.</summary>
        [Fact]
        public void AFaultOfTheGames_IsNotHidden()
        {
            PutOn("ExecuteGiveAll");
            _screen.Refuses = true;

            Assert.Throws<InvalidOperationException>(() => PressTheGamesKey(_screen));
            Assert.Empty(_screenReader.Announced);
        }

        [Fact]
        public void ThePatch_CarriesNoHarmonyAttribute_SoPatchAllNeverAppliesIt()
        {
            Type type = typeof(BulkMovePatch);

            Assert.DoesNotContain(type.GetCustomAttributesData(), data => data.AttributeType.Name.StartsWith("Harmony", StringComparison.Ordinal));
        }
    }
}
