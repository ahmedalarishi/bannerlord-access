using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A screen can name the row at which it begins (ScreenDescriptor.RowToBeginAt, round 164): the
    /// party screen does, which the game makes anew after a talk that began there. The row is said
    /// behind the introduction, and the arrows go on from it.
    /// </summary>
    public class NarrationCoordinatorRowToBeginAtTests
    {
        private sealed class FakeScreen
        {
        }

        private static readonly string[] Rows = { "Polmarc", "Gudra", "Ellea" };

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeLogSink _log = new FakeLogSink();
        private readonly List<int> _focused = new List<int>();

        /// <summary>The rows are told by their names.</summary>
        private ListSource Source() => new ListSource(
            count: () => Rows.Length,
            textAt: i => Rows[i] + (_theGameFollows && _focused.Contains(i) ? ", selected" : string.Empty),
            isDisabledAt: _ => false,
            isHiddenAt: _ => false,
            activateAt: _ => { },
            focusAt: i => _focused.Add(i),
            identities: () => Rows);

        /// <summary>The game selects the row that the cursor stands on, and shows it there.</summary>
        private bool _theGameFollows;

        private NarrationCoordinator Open(Func<object, LogService, object?>? rowToBeginAt)
        {
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeScreen).FullName!, new ScreenDescriptor("Party")
            {
                CustomListSource = (vm, log) => Source(),
                RowToBeginAt = rowToBeginAt,
            });
            var coordinator = new NarrationCoordinator(_reader, registry, new LogService(_log));
            coordinator.OnMovieLoaded("PartyScreen", new FakeScreen());
            return coordinator;
        }

        private string[] Said => _reader.Announced.Select(line => line.Text).ToArray();

        [Fact]
        public void TheCursorBeginsAtTheRow_WhichIsSaidBehindTheIntroduction()
        {
            NarrationCoordinator coordinator = Open((vm, log) => "Gudra");

            Assert.Equal(new[] { "Party", "Gudra, 2 of 3" }, Said);
            Assert.All(_reader.Announced, line => Assert.Equal(AnnouncementPriority.High, line.Priority));
            Assert.Equal(new[] { 1 }, _focused);

            coordinator.MoveNext();
            Assert.Equal("Ellea, 3 of 3", Said.Last());
        }

        /// <summary>The row is read as it stands once the game has followed the cursor, as after every key that moves it.</summary>
        [Fact]
        public void TheRowIsRead_AfterTheGameHasFollowed()
        {
            _theGameFollows = true;

            Open((vm, log) => "Gudra");

            Assert.Equal("Gudra, selected, 2 of 3", Said.Last());
        }

        /// <summary>No declaration, no row to name now, or a row that is gone: the screen begins at its top, without a word more. The log has the row that is gone.</summary>
        [Theory]
        [InlineData(false, null, false)]
        [InlineData(true, null, false)]
        [InlineData(true, "Caladog", true)]
        public void WithoutSuchARow_TheScreenBeginsAtItsTop(bool declares, string? row, bool isLogged)
        {
            NarrationCoordinator coordinator = Open(declares ? (vm, log) => row : (Func<object, LogService, object?>?)null);

            Assert.Equal(new[] { "Party" }, Said);
            Assert.Empty(_focused);
            Assert.Equal(isLogged, _log.Entries.Any(entry => entry.Message.Contains("begins at its top")));
            Assert.DoesNotContain(_log.Entries, entry => entry.Level >= LogLevel.Warning);

            coordinator.MoveNext();
            Assert.Equal("Polmarc, 1 of 3", Said.Last());
        }

        [Fact]
        public void ARowThatCannotBeRead_IsLogged_AndTheScreenBeginsAtItsTop()
        {
            Open((vm, log) => throw new InvalidOperationException("The party is gone."));

            Assert.Equal(new[] { "Party" }, Said);
            Assert.Contains(_log.Entries, entry => entry.Level == LogLevel.Error && entry.Message.Contains("row to begin at"));
        }
    }
}
