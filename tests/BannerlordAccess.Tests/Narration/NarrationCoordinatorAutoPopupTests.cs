using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Auto popups: embedded popups that appear WITHOUT our own item activation — the
    /// kingdom screen's election popup arrives from the game's decision queue (and can
    /// even be showing already when the screen opens from a map notification), and its
    /// gift-fief popup opens from a flow the game drives. The host descriptor declares
    /// them; visibility is checked at attach and on every routed property change of the
    /// host ViewModel, pushing the same synthetic context the activation-popup mechanic
    /// uses. Liveness rides the visibility probe, so a native close purges it.
    /// </summary>
    public class NarrationCoordinatorAutoPopupTests
    {
        private sealed class FakeOption
        {
            public FakeOption(string name)
            {
                Name = name;
            }

            public string Name { get; }

            public bool IsSelected { get; private set; }

            public void ExecuteSelection() => IsSelected = true;
        }

        private sealed class FakeDecision
        {
            public string TitleText { get; set; } = "New policy: Citizenship";

            public List<FakeOption> Options { get; } = new List<FakeOption>
            {
                new FakeOption("Support"),
                new FakeOption("Object"),
            };
        }

        private sealed class FakeDecisionHost
        {
            public bool IsActive { get; set; }

            public FakeDecision CurrentDecision { get; set; } = new FakeDecision();
        }

        private sealed class FakeKingdomRow
        {
            public FakeKingdomRow(string name)
            {
                Name = name;
            }

            public string Name { get; }
        }

        private sealed class FakeKingdomScreen
        {
            public FakeDecisionHost Decision { get; } = new FakeDecisionHost();

            public List<FakeKingdomRow> Rows { get; } = new List<FakeKingdomRow>
            {
                new FakeKingdomRow("Clan of the Wolf"),
            };
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private static ScreenDescriptor DecisionPopupDescriptor()
        {
            return new ScreenDescriptor("Decision")
            {
                AnnounceProperties = new[] { "CurrentDecision.TitleText" },
                AttachHint = "Space votes, Enter confirms.",
                ListPropertyName = "CurrentDecision.Options",
                ItemTextProperty = "Name",
                ItemSelectedProperty = "IsSelected",
                ItemActivateMethod = "ExecuteSelection",
                ReannounceOnPropertyChange = new[] { "CurrentDecision" },
                SuppressEnterActivation = true,
            };
        }

        private NarrationCoordinator CreateCoordinator()
        {
            _registry.Register(typeof(FakeKingdomScreen).FullName!, new ScreenDescriptor("Kingdom")
            {
                ListPropertyName = "Rows",
                ItemTextProperty = "Name",
                AutoPopups = new[] { ("Decision", "IsActive", DecisionPopupDescriptor()) },
            });
            return new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
        }

        [Fact]
        public void PopupAlreadyShowingAtAttach_PushesItsContextAfterTheScreenAnnouncement()
        {
            var coordinator = CreateCoordinator();
            var screen = new FakeKingdomScreen();
            screen.Decision.IsActive = true; // a map notification opened the screen on a decision

            coordinator.OnMovieLoaded("KingdomManagement", screen);

            Assert.Equal(
                "Decision. New policy: Citizenship. Space votes, Enter confirms.",
                _screenReader.Announced.Last().Text);

            coordinator.MoveNext();
            Assert.Equal("Support, 1 of 2", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void PopupTurningVisibleOnAHostChange_PushesAndAnnouncesIt()
        {
            var coordinator = CreateCoordinator();
            var screen = new FakeKingdomScreen();
            coordinator.OnMovieLoaded("KingdomManagement", screen);
            coordinator.MoveNext();
            Assert.Equal("Clan of the Wolf, 1 of 1", _screenReader.Announced.Last().Text);

            screen.Decision.IsActive = true; // the game queued an election
            coordinator.OnViewModelPropertyChanged(screen, "IsActive");

            Assert.Equal(
                "Decision. New policy: Citizenship. Space votes, Enter confirms.",
                _screenReader.Announced.Last().Text);

            coordinator.MoveNext();
            coordinator.ActivateCurrentItem();
            Assert.True(screen.Decision.CurrentDecision.Options[0].IsSelected);
        }

        [Fact]
        public void RepeatedHostChanges_DoNotDuplicateAnOpenPopup()
        {
            var coordinator = CreateCoordinator();
            var screen = new FakeKingdomScreen();
            coordinator.OnMovieLoaded("KingdomManagement", screen);

            screen.Decision.IsActive = true;
            coordinator.OnViewModelPropertyChanged(screen, "IsActive");
            int announcedAfterPush = _screenReader.Announced.Count;

            coordinator.OnViewModelPropertyChanged(screen, "IsActive");
            coordinator.OnViewModelPropertyChanged(screen, "SomethingElse");

            Assert.Equal(announcedAfterPush, _screenReader.Announced.Count);
        }

        [Fact]
        public void PopupHiddenByTheGame_PurgesOnTheNextAction_AndKeysReturnToTheScreen()
        {
            var coordinator = CreateCoordinator();
            var screen = new FakeKingdomScreen();
            screen.Decision.IsActive = true;
            coordinator.OnMovieLoaded("KingdomManagement", screen);

            screen.Decision.IsActive = false; // the decision concluded

            coordinator.MoveNext();
            Assert.Equal("Clan of the Wolf, 1 of 1", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void DeclaredHostChangeWhileThePopupIsOnTop_ReannouncesThePopupContent()
        {
            var coordinator = CreateCoordinator();
            var screen = new FakeKingdomScreen();
            screen.Decision.IsActive = true;
            coordinator.OnMovieLoaded("KingdomManagement", screen);

            // A follow-up decision swapped in: same popup VM, new content. The change
            // event fires on the host (child routing reports children as the host).
            screen.Decision.CurrentDecision = new FakeDecision { TitleText = "Choose the new king" };
            coordinator.OnViewModelPropertyChanged(screen, "CurrentDecision");

            Assert.Equal("Decision. Choose the new king", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void AutoPopupsAlone_MakeTheDescriptorWantPropertyChanges()
        {
            var coordinator = CreateCoordinator();

            Assert.True(coordinator.WantsPropertyChanges(new FakeKingdomScreen()));
        }

        private sealed class FakeVote
        {
            public bool IsActive { get; set; }

            public int Strength { get; set; } = 1;
        }

        private sealed class FakeVoteHost
        {
            public FakeVote Vote { get; } = new FakeVote();
        }

        /// <summary>
        /// An election's option takes its strength of support from Left and Right, inside
        /// the popup. Until round 122 the two keys did nothing in any embedded popup: only
        /// a screen that loaded by itself was given its rows' Left and Right.
        /// </summary>
        [Fact]
        public void LeftAndRight_ChangeAValueInsideThePopup()
        {
            var host = new FakeVoteHost();
            _registry.Register(typeof(FakeVoteHost).FullName!, new ScreenDescriptor("Kingdom")
            {
                AutoPopups = new[]
                {
                    ("Vote", "IsActive", new ScreenDescriptor("Decision")
                    {
                        CustomListSource = (_, __) => PanelRow.ToSource(() => new List<PanelRow>
                        {
                            new PanelRow(
                                () => "Support",
                                adjust: direction => $"Support, strength {host.Vote.Strength += direction}"),
                        }),
                    }),
                },
            });
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("KingdomManagement", host);
            host.Vote.IsActive = true;
            coordinator.OnViewModelPropertyChanged(host, "IsActive");
            coordinator.MoveNext();

            coordinator.AdjustCurrent(+1);

            Assert.Equal(2, host.Vote.Strength);
            Assert.Equal("Support, strength 2", _screenReader.Announced.Last().Text);
        }

        private sealed class FakeManageRow
        {
            private readonly System.Action _open;

            public FakeManageRow(string name, System.Action open)
            {
                Name = name;
                _open = open;
            }

            public string Name { get; }

            public void ExecuteOpen() => _open();
        }

        private sealed class FakeManageHost
        {
            public List<FakeManageRow> Rows { get; } = new List<FakeManageRow>();
        }

        private sealed class FakeArmyManagement
        {
            public string TitleText { get; } = "Army management";
        }

        [Fact]
        public void ActivationThatOpensANewScreen_DoesNotRereadTheRowOverIt()
        {
            // "Manage army" on the kingdom screen loads the ArmyManagement movie DURING
            // the activation call. The after-activate row re-read (Interrupt priority)
            // must yield: the new screen announced itself and owns speech now.
            _registry.Register(typeof(FakeManageHost).FullName!, new ScreenDescriptor("Kingdom")
            {
                ListPropertyName = "Rows",
                ItemTextProperty = "Name",
                ItemActivateMethod = "ExecuteOpen",
                AnnounceCurrentAfterActivate = true,
            });
            _registry.Register(typeof(FakeArmyManagement).FullName!, new ScreenDescriptor("Army management")
            {
                AnnounceProperties = new[] { "TitleText" },
            });
            var coordinator = CreateCoordinator();
            var host = new FakeManageHost();
            coordinator.OnMovieLoaded("KingdomManagement", host);
            host.Rows.Add(new FakeManageRow(
                "Manage army", () => coordinator.OnMovieLoaded("ArmyManagement", new FakeArmyManagement())));
            coordinator.MoveNext();

            coordinator.ActivateCurrentItem();

            Assert.Equal("Army management. Army management", _screenReader.Announced.Last().Text);
        }
    }
}
