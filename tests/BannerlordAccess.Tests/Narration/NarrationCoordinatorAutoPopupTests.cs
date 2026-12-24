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

        private sealed class FakeDialog
        {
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
                ChildViewModelProperties = new[] { "Decision" },
                AutoPopups = new[] { ("Decision", "IsActive", DecisionPopupDescriptor()) },
            });
            return new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
        }

        /// <summary>
        /// A popup has said all of itself when it opened. Back from a dialog over it, it says
        /// its name (found by the review of round 122: after the smithy's name dialog the
        /// whole window with the finished weapon was read again).
        /// </summary>
        [Fact]
        public void ADialogOverThePopup_LeavesThePopupsNameBehind()
        {
            var coordinator = CreateCoordinator();
            _registry.Register(typeof(FakeDialog).FullName!, new ScreenDescriptor("Dialog"));
            var dialog = new FakeDialog();
            var screen = new FakeKingdomScreen();
            screen.Decision.IsActive = true;
            coordinator.OnMovieLoaded("KingdomManagement", screen);
            coordinator.OnMovieLoaded("SingleQueryPopup", dialog);
            int before = _screenReader.Announced.Count;

            coordinator.OnMovieReleased(dialog);
            coordinator.Tick();
            coordinator.Tick();

            Assert.Equal(new[] { "Decision" }, _screenReader.Announced.Skip(before).Select(said => said.Text));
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

        /// <summary>
        /// Round 122: a choice in one of the smithy's popups changes the weapon of the screen
        /// under it, and the popup's own view model does not know that screen.
        /// </summary>
        [Fact]
        public void APopupsListCanBeBuiltWithTheScreenUnderIt()
        {
            _registry.Register(typeof(FakeKingdomScreen).FullName!, new ScreenDescriptor("Kingdom")
            {
                ChildViewModelProperties = new[] { "Decision" },
                AutoPopups = new[]
                {
                    ("Decision", "IsActive", new ScreenDescriptor("Decision")
                    {
                        PopupListSource = (popup, screen, log) => new ListSource(
                            count: () => 1,
                            textAt: _ => $"{((FakeDecisionHost)popup).CurrentDecision.TitleText}, {((FakeKingdomScreen)screen).Rows[0].Name}",
                            isDisabledAt: _ => false,
                            isHiddenAt: _ => false,
                            activateAt: _ => { }),
                    }),
                },
            });
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
            var kingdom = new FakeKingdomScreen();
            kingdom.Decision.IsActive = true;

            coordinator.OnMovieLoaded("KingdomManagement", kingdom);
            coordinator.MoveNext();

            Assert.Equal("New policy: Citizenship, Clan of the Wolf, 1 of 1", _screenReader.Announced.Last().Text);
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
                ChildViewModelProperties = new[] { "Vote" },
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

        private sealed class FakeResult
        {
            public FakeResult(string weapon)
            {
                Weapon = weapon;
            }

            public string Weapon { get; }
        }

        private sealed class FakeDesign
        {
            public bool IsInFinalCraftingStage { get; set; }

            public FakeResult? CraftingResultPopup { get; set; }
        }

        private sealed class FakeSmithy
        {
            public FakeDesign WeaponDesign { get; } = new FakeDesign();
        }

        /// <summary>
        /// The smithy's flag for the finished weapon goes up before the weapon's own view
        /// model exists, and the second time it still holds the weapon before (round 122).
        /// Such a popup opens on the change that brings its content, and not on its flag.
        /// </summary>
        [Fact]
        public void APopupWhoseContentComesAfterItsFlag_OpensOnTheContent()
        {
            _registry.Register(typeof(FakeSmithy).FullName!, new ScreenDescriptor("Smithy")
            {
                ChildViewModelProperties = new[] { "WeaponDesign" },
                AutoPopups = new[]
                {
                    ("WeaponDesign", "IsInFinalCraftingStage", new ScreenDescriptor("Weapon crafted")
                    {
                        AnnounceProperties = new[] { "CraftingResultPopup.Weapon" },
                        PopupOpensOnChangeOf = "CraftingResultPopup",
                    }),
                },
            });
            var coordinator = CreateCoordinator();
            var smithy = new FakeSmithy();
            coordinator.OnMovieLoaded("Crafting", smithy);

            foreach (string weapon in new[] { "Falchion", "Seax" })
            {
                int before = _screenReader.Announced.Count;
                smithy.WeaponDesign.IsInFinalCraftingStage = true;
                coordinator.OnViewModelPropertyChanged(smithy, "IsInFinalCraftingStage");
                Assert.Equal(before, _screenReader.Announced.Count);

                smithy.WeaponDesign.CraftingResultPopup = new FakeResult(weapon);
                coordinator.OnViewModelPropertyChanged(smithy, "CraftingResultPopup");
                Assert.Equal("Weapon crafted. " + weapon, _screenReader.Announced.Last().Text);
                Assert.True(coordinator.IsOnTop(smithy.WeaponDesign));

                smithy.WeaponDesign.IsInFinalCraftingStage = false;
                coordinator.OnViewModelPropertyChanged(smithy, "IsInFinalCraftingStage");
                Assert.True(coordinator.IsOnTop(smithy));
            }
        }

        private sealed class FakeSmiths
        {
            public bool IsVisible { get; set; }

            public string Current { get; set; } = "Ira";
        }

        private sealed class FakeSmithsHost
        {
            public FakeSmiths Smiths { get; } = new FakeSmiths();
        }

        /// <summary>
        /// Space on a smith chooses them and closes the popup in one step (round 122). The
        /// close arrives as a change event in the middle of the activation, and what the
        /// row has to say about the choice must still be heard.
        /// </summary>
        [Fact]
        public void AChoiceThatClosesItsOwnPopup_StillSaysWhatItDid()
        {
            NarrationCoordinator? coordinator = null;
            var host = new FakeSmithsHost();
            _registry.Register(typeof(FakeSmithsHost).FullName!, new ScreenDescriptor("Smithy")
            {
                ChildViewModelProperties = new[] { "Smiths" },
                AutoPopups = new[]
                {
                    ("Smiths", "IsVisible", new ScreenDescriptor("Smiths")
                    {
                        CustomListSource = (_, __) => PanelRow.ToSource(() => new List<PanelRow>
                        {
                            new PanelRow(() => "Gudra", activateForResult: () =>
                            {
                                host.Smiths.Current = "Gudra";
                                host.Smiths.IsVisible = false;
                                coordinator!.OnViewModelPropertyChanged(host, "IsVisible");
                                return "Smith: " + host.Smiths.Current;
                            }),
                        }),
                    }),
                },
            });
            coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Crafting", host);
            host.Smiths.IsVisible = true;
            coordinator.OnViewModelPropertyChanged(host, "IsVisible");
            coordinator.MoveNext();
            int before = _screenReader.Announced.Count;

            coordinator.ActivateCurrentItem();

            Assert.Equal(new[] { "Smith: Gudra" }, _screenReader.Announced.Skip(before).Select(one => one.Text));
            Assert.True(coordinator.IsOnTop(host));
        }

        /// <summary>
        /// The smithy's result closes on the game's Escape as well as on Enter, and both mean
        /// Done (round 122): what stands on the anvil now is said once it has closed, behind
        /// what the game itself said about the finished weapon.
        /// </summary>
        [Fact]
        public void APopupCanSayWhatItsCloseLeft_WhicheverKeyClosedIt()
        {
            _registry.Register(typeof(FakeSmithsHost).FullName!, new ScreenDescriptor("Smithy")
            {
                ChildViewModelProperties = new[] { "Smiths" },
                AutoPopups = new[]
                {
                    ("Smiths", "IsVisible", new ScreenDescriptor("Smiths")
                    {
                        AnnounceProperties = new[] { "Current" },
                        PopupClosedText = (host, _) => "Smith: " + ((FakeSmithsHost)host).Smiths.Current,
                    }),
                },
            });
            var coordinator = CreateCoordinator();
            var host = new FakeSmithsHost();
            coordinator.OnMovieLoaded("Crafting", host);
            host.Smiths.IsVisible = true;
            coordinator.OnViewModelPropertyChanged(host, "IsVisible");
            int before = _screenReader.Announced.Count;

            coordinator.NoteEscapePressed();
            host.Smiths.Current = "Gudra";
            host.Smiths.IsVisible = false;
            coordinator.Tick();
            coordinator.Tick();

            Assert.Equal(new[] { ("Smith: Gudra", AnnouncementPriority.High) }, _screenReader.Announced.Skip(before));
        }

        /// <summary>
        /// The game tells that a popup is shut in the middle of its own close, and does the rest
        /// after it: the party screen counts anew how many can be upgraded once its popup is down
        /// (PartyUpgradeTroopVM.ExecuteDone, read from the game's code, v1.5.7). What the close left
        /// is read when the game has done with it (round 165). And where a question stood over the
        /// popup, the screen says its name first, and then what the close left.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void WhatACloseLeft_IsReadOnceTheGameHasDoneWithIt(bool underAQuestion)
        {
            _registry.Register(typeof(FakeDialog).FullName!, new ScreenDescriptor("Dialog"));
            RegisterTheSmithy();
            var coordinator = CreateCoordinator();
            var host = new FakeSmithsHost();
            var dialog = new FakeDialog();
            coordinator.OnMovieLoaded("Crafting", host);
            host.Smiths.IsVisible = true;
            coordinator.OnViewModelPropertyChanged(host, "IsVisible");
            if (underAQuestion)
            {
                coordinator.OnMovieLoaded("SingleQueryPopup", dialog);
            }

            int before = _screenReader.Announced.Count;
            coordinator.NoteEscapePressed();
            host.Smiths.IsVisible = false;
            coordinator.OnViewModelPropertyChanged(host, "IsVisible");
            host.Smiths.Current = "Gudra";
            if (underAQuestion)
            {
                coordinator.OnMovieReleased(dialog);
            }

            coordinator.Tick();
            coordinator.Tick();

            string[] said = underAQuestion ? new[] { "Smithy", "Smith: Gudra" } : new[] { "Smith: Gudra" };
            Assert.Equal(said, _screenReader.Announced.Skip(before).Select(one => one.Text));
        }

        /// <summary>
        /// The screen can go in the frame in which its popup closed, with its layer or by the release
        /// of its movie alone. What the close left is of no use to anybody then.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void WhatACloseLeft_IsNotSaidOfAScreenThatWentRightAfterIt(bool withItsLayer)
        {
            RegisterTheSmithy();
            var coordinator = CreateCoordinator();
            var host = new FakeSmithsHost();
            bool alive = true;
            coordinator.OnMovieLoaded("Crafting", host, isAlive: () => alive);
            host.Smiths.IsVisible = true;
            coordinator.OnViewModelPropertyChanged(host, "IsVisible");
            int before = _screenReader.Announced.Count;

            coordinator.NoteEscapePressed();
            host.Smiths.IsVisible = false;
            coordinator.OnViewModelPropertyChanged(host, "IsVisible");
            if (withItsLayer)
            {
                alive = false;
            }
            else
            {
                coordinator.OnMovieReleased(host);
            }

            coordinator.Tick();
            coordinator.Tick();

            Assert.Empty(_screenReader.Announced.Skip(before));
        }

        private void RegisterTheSmithy()
        {
            _registry.Register(typeof(FakeSmithsHost).FullName!, new ScreenDescriptor("Smithy")
            {
                ChildViewModelProperties = new[] { "Smiths" },
                AutoPopups = new[]
                {
                    ("Smiths", "IsVisible", new ScreenDescriptor("Smiths")
                    {
                        PopupClosedText = (host, _) => "Smith: " + ((FakeSmithsHost)host).Smiths.Current,
                    }),
                },
            });
        }

        private sealed class FakeChooser
        {
            public List<FakeOption> Options { get; } = new List<FakeOption>
            {
                new FakeOption("None"),
                new FakeOption("Gudra"),
            };
        }

        private sealed class FakeChooserHost
        {
            public bool IsChoosing { get; set; }

            public FakeChooser Chooser { get; } = new FakeChooser();
        }

        private void RegisterTheChooser(string? button = null)
        {
            _registry.Register(typeof(FakeChooserHost).FullName!, new ScreenDescriptor("Town")
            {
                AutoPopups = new[]
                {
                    ("Chooser", "IsChoosing", new ScreenDescriptor("Chooser")
                    {
                        PopupFlagOnHost = true,
                        PopupButton = button,
                        ListPropertyName = "Options",
                        ItemTextProperty = "Name",
                    }),
                },
            });
        }

        private static void Open(NarrationCoordinator coordinator, FakeChooserHost host)
        {
            host.IsChoosing = true;
            coordinator.OnViewModelPropertyChanged(host, "IsChoosing");
        }

        private static void Shut(NarrationCoordinator coordinator, FakeChooserHost host)
        {
            host.IsChoosing = false;
            coordinator.Tick();
        }

        /// <summary>
        /// Round 152: the town's governor list shows while a flag of the screen under it is up
        /// (TownManagementVM.IsSelectingGovernor, v1.5.7); the list's own view model has none.
        /// </summary>
        [Fact]
        public void APopupWhoseFlagStandsOnTheScreen_OpensAndClosesWithThatFlag()
        {
            var sink = new FakeLogSink();
            RegisterTheChooser();
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(sink));
            var host = new FakeChooserHost();
            coordinator.OnMovieLoaded("TownManagement", host);

            host.IsChoosing = true;
            coordinator.OnViewModelPropertyChanged(host, "IsChoosing");
            Assert.True(coordinator.IsOnTop(host.Chooser));
            coordinator.MoveNext();
            Assert.Equal("None, 1 of 2", _screenReader.Announced.Last().Text);

            host.IsChoosing = false;
            coordinator.Tick();
            Assert.True(coordinator.IsOnTop(host));
            Assert.DoesNotContain(sink.Entries, entry => entry.Level >= LogLevel.Warning);
            Assert.Contains((LogLevel.Info, "Popup closed by its flag: 'Chooser'."), sink.Entries);
            Assert.DoesNotContain(sink.Entries, entry => entry.Message.Contains("owning layer finalized"));
        }

        /// <summary>
        /// Round 154, the owner's choice: a popup the game closes unless the last click was on
        /// its own button (AutoClosePopupWidget, v1.5.7) names that button, and as it opens the
        /// screen under it leaves the game's record of a click there, as a real click does.
        /// </summary>
        [Fact]
        public void APopupThatNamesItsButton_HasTheRecordOfAClickLeftThere_AsItOpens()
        {
            var sink = new FakeLogSink();
            RegisterTheChooser(button: "ChooserButton");
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(sink));
            var host = new FakeChooserHost();
            var buttons = new FakeMovieButtons();
            coordinator.OnMovieLoaded("TownManagement", host, buttons: buttons);

            Open(coordinator, host);

            Assert.Equal(new[] { "ChooserButton" }, buttons.ClicksLeftOn);
            Assert.True(coordinator.IsOnTop(host.Chooser));
            Assert.DoesNotContain(sink.Entries, entry => entry.Level >= LogLevel.Warning);
        }

        private sealed class FakeInner
        {
            public bool IsVisible { get; set; }
        }

        private sealed class FakeOpener
        {
            private readonly FakeInner _inner;

            public FakeOpener(FakeInner inner)
            {
                _inner = inner;
            }

            public string Name => "More";

            public void ExecuteOpen() => _inner.IsVisible = true;
        }

        private sealed class FakeNestingChooser
        {
            public FakeNestingChooser()
            {
                Options = new List<FakeOpener> { new FakeOpener(Inner) };
            }

            public FakeInner Inner { get; } = new FakeInner();

            public List<FakeOpener> Options { get; }
        }

        private sealed class FakeNestingHost
        {
            public bool IsChoosing { get; set; } = true;

            public FakeNestingChooser Chooser { get; } = new FakeNestingChooser();
        }

        /// <summary>A popup that opens from a popup is in the same movie: the record of a click on its button is left through the screen's way to its widgets.</summary>
        [Fact]
        public void APopupThatOpensFromAPopup_HasTheRecordOfAClickLeftOnItsButtonToo()
        {
            _registry.Register(typeof(FakeNestingHost).FullName!, new ScreenDescriptor("Town")
            {
                AutoPopups = new[]
                {
                    ("Chooser", "IsChoosing", new ScreenDescriptor("Chooser")
                    {
                        PopupFlagOnHost = true,
                        ListPropertyName = "Options",
                        ItemTextProperty = "Name",
                        ItemActivateMethod = "ExecuteOpen",
                        ActivationPopupProperty = "Inner",
                        ActivationPopupDescriptor = new ScreenDescriptor("Inner") { PopupButton = "InnerButton" },
                    }),
                },
            });
            var sink = new FakeLogSink();
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(sink));
            var host = new FakeNestingHost();
            var buttons = new FakeMovieButtons();
            coordinator.OnMovieLoaded("TownManagement", host, buttons: buttons);
            coordinator.MoveNext();

            coordinator.ActivateCurrentItem();

            Assert.True(coordinator.IsOnTop(host.Chooser.Inner));
            Assert.Equal(new[] { "InnerButton" }, buttons.ClicksLeftOn);
            Assert.DoesNotContain(sink.Entries, entry => entry.Level >= LogLevel.Warning);
        }

        [Fact]
        public void APopupThatNamesNoButton_LeavesNoRecord()
        {
            RegisterTheChooser();
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
            var host = new FakeChooserHost();
            var buttons = new FakeMovieButtons();
            coordinator.OnMovieLoaded("TownManagement", host, buttons: buttons);

            Open(coordinator, host);

            Assert.Empty(buttons.ClicksLeftOn);
        }

        /// <summary>A screen that came without a way to its widgets says so once in the log; the popup still opens.</summary>
        [Fact]
        public void APopupThatNamesItsButton_OverAScreenWithoutAWayToItsWidgets_WarnsOnce()
        {
            var sink = new FakeLogSink();
            RegisterTheChooser(button: "ChooserButton");
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(sink));
            var host = new FakeChooserHost();
            coordinator.OnMovieLoaded("TownManagement", host);

            Open(coordinator, host);
            coordinator.MoveNext();
            Shut(coordinator, host);
            Open(coordinator, host);

            Assert.True(coordinator.IsOnTop(host.Chooser));
            (LogLevel _, string warning) = Assert.Single(sink.Entries, entry => entry.Level == LogLevel.Warning);
            Assert.Contains("'ChooserButton'", warning);
            Assert.Contains("'Town'", warning);
        }

        /// <summary>
        /// Round 154: the town's governor list opened and the game shut it in the same frame,
        /// and the player heard nothing of the close. A popup the game shuts before any key
        /// reached it says that it closed, and the log warns.
        /// </summary>
        [Fact]
        public void APopupTheGameShutsBeforeAnyKey_SaysItClosed_AndTheLogWarns()
        {
            var sink = new FakeLogSink();
            RegisterTheChooser();
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(sink));
            var host = new FakeChooserHost();
            coordinator.OnMovieLoaded("TownManagement", host);
            Open(coordinator, host);
            int before = _screenReader.Announced.Count;

            Shut(coordinator, host);

            Assert.Equal(new[] { ("Chooser closed.", AnnouncementPriority.Interrupt) }, _screenReader.Announced.Skip(before));
            Assert.True(coordinator.IsOnTop(host));
            Assert.Contains((LogLevel.Info, "Popup closed by its flag before any key: 'Chooser'."), sink.Entries);
            (LogLevel _, string warning) = Assert.Single(sink.Entries, entry => entry.Level == LogLevel.Warning);
            Assert.Contains("'Chooser'", warning);
        }

        /// <summary>Escape and Enter are keys too, though the game acts on them: a popup they close is no popup the game shut by itself.</summary>
        [Theory]
        [InlineData("Escape")]
        [InlineData("Enter")]
        public void APopupClosedOnTheGamesKey_IsNoPopupTheGameShutByItself(string key)
        {
            var sink = new FakeLogSink();
            RegisterTheChooser();
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(sink));
            var host = new FakeChooserHost();
            coordinator.OnMovieLoaded("TownManagement", host);
            Open(coordinator, host);
            int before = _screenReader.Announced.Count;

            if (key == "Escape")
            {
                coordinator.NoteEscapePressed();
            }
            else
            {
                coordinator.NoteEnterPressed();
            }

            Shut(coordinator, host);

            Assert.DoesNotContain(_screenReader.Announced.Skip(before), said => said.Text == "Chooser closed.");
            Assert.DoesNotContain(sink.Entries, entry => entry.Level >= LogLevel.Warning);
            Assert.Contains((LogLevel.Info, "Popup closed by its flag: 'Chooser'."), sink.Entries);
        }

        /// <summary>A popup that goes with the screen under it is gone with a layer the game tore down, and says nothing of itself.</summary>
        [Fact]
        public void APopupGoneWithItsScreen_IsPurgedAsALayerTornDown()
        {
            var sink = new FakeLogSink();
            RegisterTheChooser();
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(sink));
            var host = new FakeChooserHost();
            bool alive = true;
            coordinator.OnMovieLoaded("TownManagement", host, isAlive: () => alive);
            Open(coordinator, host);
            int before = _screenReader.Announced.Count;

            alive = false;
            coordinator.Tick();

            Assert.Empty(_screenReader.Announced.Skip(before));
            Assert.Contains((LogLevel.Info, "Context purged (owning layer finalized without release): 'Chooser'."), sink.Entries);
            Assert.Contains((LogLevel.Info, "Context purged (owning layer finalized without release): 'Town'."), sink.Entries);
            Assert.DoesNotContain(sink.Entries, entry => entry.Message.StartsWith("Popup closed", System.StringComparison.Ordinal));
            Assert.DoesNotContain(sink.Entries, entry => entry.Level >= LogLevel.Warning);
        }

        [Fact]
        public void APopupWhoseFlagStandsOnTheScreen_IsOpenWhenTheScreenOpensWithItUp()
        {
            RegisterTheChooser();
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
            var host = new FakeChooserHost { IsChoosing = true };

            coordinator.OnMovieLoaded("TownManagement", host);

            Assert.True(coordinator.IsOnTop(host.Chooser));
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

            // The screen's name and the game's title on it are one word, said once (round 129).
            Assert.Equal("Army management", _screenReader.Announced.Last().Text);
        }
    }
}
