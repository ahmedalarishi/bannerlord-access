using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Encyclopedia article pages become browsable lists: control entries from the
    /// navigator companion (Forward) sit on top, followed by the page's own linked
    /// entities. Right activates the focused item like Enter (the drill-into
    /// metaphor), opt-in per descriptor.
    /// </summary>
    public class NarrationCoordinatorCompanionEntriesTests
    {
        private sealed class FakeBar
        {
            public bool IsForwardEnabled { get; set; } = true;

            public int ForwardCalls { get; private set; }

            public void ExecuteForward() => ForwardCalls++;
        }

        private sealed class FakeLink
        {
            public FakeLink(string name)
            {
                NameText = name;
            }

            public string NameText { get; }

            public int Activations { get; private set; }

            public void ExecuteLink() => Activations++;
        }

        private sealed class FakeArticle
        {
            public string TitleText { get; set; } = "Battania";

            public List<FakeLink> Links { get; } = new List<FakeLink>();
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator CreateCoordinator()
        {
            return new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
        }

        private void RegisterBarAndArticle(bool withLinks = true)
        {
            _registry.Register(typeof(FakeBar).FullName!, new ScreenDescriptor("Encyclopedia bar")
            {
                CompanionName = "EncyclopediaBar",
            });
            var descriptor = new ScreenDescriptor("Encyclopedia article")
            {
                AnnounceProperties = new[] { "TitleText" },
                RightActivatesItem = true,
                CompanionListEntries = new[]
                {
                    ("Forward", "EncyclopediaBar", "ExecuteForward", (string?)"IsForwardEnabled"),
                },
            };
            if (withLinks)
            {
                descriptor.ListPropertyName = "Links";
                descriptor.ItemTextProperty = "NameText";
                descriptor.ItemActivateMethod = "ExecuteLink";
            }

            _registry.Register(typeof(FakeArticle).FullName!, descriptor);
        }

        [Fact]
        public void CompanionEntries_PrependToThePageList()
        {
            RegisterBarAndArticle();
            var article = new FakeArticle();
            article.Links.Add(new FakeLink("Caladog"));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EncyclopediaBar", new FakeBar());
            coordinator.OnMovieLoaded("EncyclopediaFactionPage", article);

            coordinator.MoveNext();
            Assert.Equal("Forward, 1 of 2", _screenReader.Announced.Last().Text);

            coordinator.MoveNext();
            Assert.Equal("Caladog, 2 of 2", _screenReader.Announced.Last().Text);
        }

        /// <summary>A page whose own list follows its rows (ListSource.Identities) still does behind the entries.</summary>
        [Fact]
        public void CompanionEntries_KeepTheIdentitiesOfThePagesOwnRows()
        {
            RegisterBarAndArticle(withLinks: false);
            var article = new FakeArticle();
            article.Links.Add(new FakeLink("Caladog"));
            article.Links.Add(new FakeLink("Corein"));
            _registry.Resolve(typeof(FakeArticle))!.CustomListSource = (page, _) => PanelRow.ToSource(
                () => ((FakeArticle)page).Links.ConvertAll(link => new PanelRow(() => link.NameText, identity: link)));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EncyclopediaBar", new FakeBar());
            coordinator.OnMovieLoaded("EncyclopediaFactionPage", article);
            coordinator.MoveNext(); // Forward
            coordinator.MoveNext();
            Assert.Equal("Caladog, 2 of 3", _screenReader.Announced.Last().Text);

            article.Links.Reverse();
            coordinator.ReadCurrent();
            Assert.Equal("Caladog, 3 of 3", _screenReader.Announced.Last().Text);

            coordinator.FocusHeader();
            coordinator.MoveNext();
            article.Links.Reverse();
            coordinator.ReadCurrent();
            Assert.Equal("Forward, 1 of 3", _screenReader.Announced.Last().Text);
        }

        /// <summary>A row of the page's with an Enter of its own (ListSource.EnterAt, round 158) has it behind the entries too, and no entry gets it.</summary>
        [Fact]
        public void CompanionEntries_LeaveARowsOwnEnterToThatRow()
        {
            RegisterBarAndArticle(withLinks: false);
            int entered = 0;
            _registry.Resolve(typeof(FakeArticle))!.CustomListSource = (_, __) => PanelRow.ToSource(() => new List<PanelRow>
            {
                new PanelRow(() => "Denars", enter: () =>
                {
                    entered++;
                    return null;
                }),
            });
            var bar = new FakeBar();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EncyclopediaBar", bar);
            coordinator.OnMovieLoaded("EncyclopediaFactionPage", new FakeArticle());

            coordinator.MoveNext();
            Assert.Equal("Forward, 1 of 2", _screenReader.Announced.Last().Text);
            coordinator.Activate();
            Assert.Equal((1, 0), (bar.ForwardCalls, entered));

            coordinator.MoveNext();
            Assert.Equal("Denars, 2 of 2", _screenReader.Announced.Last().Text);
            coordinator.Activate();
            Assert.Equal((1, 1), (bar.ForwardCalls, entered));
        }

        [Fact]
        public void ActivatingTheEntry_InvokesTheCompanionMethod_Silently()
        {
            RegisterBarAndArticle();
            var bar = new FakeBar();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EncyclopediaBar", bar);
            coordinator.OnMovieLoaded("EncyclopediaFactionPage", new FakeArticle());
            coordinator.MoveNext(); // Forward focused
            int announcedBefore = _screenReader.Announced.Count;

            coordinator.ActivateCurrentItem();

            Assert.Equal(1, bar.ForwardCalls);
            // Silent on success: the incoming page announces itself.
            Assert.Equal(announcedBefore, _screenReader.Announced.Count);
        }

        [Fact]
        public void DisabledEntry_ReadsDisabled_AndRefusesActivation()
        {
            RegisterBarAndArticle();
            var bar = new FakeBar { IsForwardEnabled = false };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EncyclopediaBar", bar);
            coordinator.OnMovieLoaded("EncyclopediaFactionPage", new FakeArticle());

            coordinator.MoveNext();
            Assert.Equal("Forward, disabled, 1 of 1", _screenReader.Announced.Last().Text);

            coordinator.ActivateCurrentItem();
            Assert.Equal(0, bar.ForwardCalls);
            Assert.Equal("Forward, disabled", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void MissingCompanion_EntryReadsDisabled()
        {
            RegisterBarAndArticle();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EncyclopediaFactionPage", new FakeArticle());

            coordinator.MoveNext();

            Assert.Equal("Forward, disabled, 1 of 1", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void EntriesWithoutAnInnerList_AreStillBrowsable()
        {
            RegisterBarAndArticle(withLinks: false);
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EncyclopediaBar", new FakeBar());
            coordinator.OnMovieLoaded("EncyclopediaConceptPage", new FakeArticle());

            coordinator.MoveNext();

            Assert.Equal("Forward, 1 of 1", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void RightArrow_ActivatesTheFocusedItem()
        {
            RegisterBarAndArticle();
            var article = new FakeArticle();
            article.Links.Add(new FakeLink("Caladog"));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EncyclopediaBar", new FakeBar());
            coordinator.OnMovieLoaded("EncyclopediaFactionPage", article);
            coordinator.MoveNext(); // Forward
            coordinator.MoveNext(); // Caladog

            coordinator.AdjustCurrent(+1);

            Assert.Equal(1, article.Links[0].Activations);
        }

        [Fact]
        public void RightArrow_WithoutOptIn_DoesNothing()
        {
            _registry.Register(typeof(FakeArticle).FullName!, new ScreenDescriptor("Plain list")
            {
                ListPropertyName = "Links",
                ItemTextProperty = "NameText",
                ItemActivateMethod = "ExecuteLink",
            });
            var article = new FakeArticle();
            article.Links.Add(new FakeLink("Item"));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Menu", article);
            coordinator.MoveNext();

            coordinator.AdjustCurrent(+1);

            Assert.Equal(0, article.Links[0].Activations);
        }

        [Fact]
        public void UpPastTheTop_StillRereadsTheArticleText()
        {
            RegisterBarAndArticle();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EncyclopediaBar", new FakeBar());
            coordinator.OnMovieLoaded("EncyclopediaFactionPage", new FakeArticle());
            coordinator.MoveNext(); // Forward, the first item

            coordinator.MovePrevious();

            Assert.Equal("Encyclopedia article. Battania", _screenReader.Announced.Last().Text);
        }
    }
}
