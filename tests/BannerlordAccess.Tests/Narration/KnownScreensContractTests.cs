using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The contract between the screen catalog and the game: every property, field, and
    /// method name a registration declares must exist on the real ViewModel type. The
    /// game's reference assemblies (metadata only, pinned to the mod's GameVersion, private
    /// members included) are opened through MetadataLoadContext — nothing is executed. A
    /// game update that renames a member fails here, on the build after the version bump,
    /// instead of surfacing as warnings in a field log. Names inside hand-built list
    /// sources are beyond this test; the declarative surface is what it covers.
    /// </summary>
    public sealed class KnownScreensContractTests : IDisposable
    {
        private const BindingFlags Declared =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private readonly GameMetadata _game = new GameMetadata();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly Dictionary<string, string> _companionTypeNames = new Dictionary<string, string>(StringComparer.Ordinal);

        public KnownScreensContractTests()
        {
            KnownScreens.RegisterAll(_registry);
            foreach (string typeName in _registry.RegisteredTypeNames)
            {
                string? companion = _registry.Find(typeName)?.CompanionName;
                if (companion != null)
                {
                    _companionTypeNames[companion] = typeName;
                }
            }
        }

        public void Dispose() => _game.Dispose();

        [Fact]
        public void TheCheckerCatchesAMissingMember()
        {
            var problems = new List<string>();
            Type host = FindType("TaleWorlds.MountAndBlade.ViewModelCollection.InitialMenu.InitialMenuVM")!;

            CheckDescriptor(host, new ScreenDescriptor("Probe")
            {
                AnnounceProperties = new[] { "NoSuchProperty" },
                ListPropertyName = "MenuOptions",
                ItemTextProperty = "NameText",
                ItemActivateMethod = "NoSuchMethod",
                TabChangeProperty = "NoSuchTabChange",
                ShownProperty = "NoSuchShownFlag",
                ItemKindWord = ("NoSuchKind", kind => null),
                EscapeClearsWhileProperty = "NoSuchEscapeFlag",
                OverlayShownProperty = "NoSuchPanelFlag",
                OverlayQuestion = new StoryNoticeQuestion(
                    "NoSuchTitle",
                    "NoSuchDescription",
                    "NoSuchAnswer",
                    "NoSuchPicture",
                    new StoryNoticeQuestion.Button("AnId", "NoSuchButton", "NoSuchLabel", "NoSuchNote", "NoSuchPress", "NoSuchTooltip")),
                DoneButton = new DoneButton
                {
                    EnabledProperty = "NoSuchFlag",
                    HintProperty = "NoSuchHint",
                    TextProperty = "NoSuchText",
                },

                // The game has this one, and it takes the name of what changed. A patch may sit on it, and a key cannot call it.
                ActivateMethod = "OnPropertyChanged",
                BulkMoves = new[] { "NoSuchMove", "OnPropertyChanged" }.Select(move => new BulkMove(move, (viewModel, log) => () => string.Empty)).ToList(),
                Escape = new ScreenEscape("NoSuchWayBack")
                {
                    HeardIn = new[]
                    {
                        ("No.Such.View", "HandleInput"),
                        ("SandBox.GauntletUI.Map.GauntletMarriageOfferPopupView", "NoSuchHandler"),
                        ("SandBox.GauntletUI.Map.GauntletMarriageOfferPopupView", "HandleInput"),
                        ("SandBox.GauntletUI.Map.GauntletMarriageOfferPopupView", "IsEscaped"),
                        ("TaleWorlds.MountAndBlade.ViewModelCollection.InitialMenu.InitialMenuVM", "RefreshValues"),
                    },
                },
                AutoPopups = new[]
                {
                    ("MenuOptions", "Count", new ScreenDescriptor("Probe popup") { PopupOpensOnChangeOf = "NoSuchContent" }),
                },
                StandIns = new[]
                {
                    ((Func<object, BannerlordAccess.Services.LogService, bool>)((viewModel, log) => true),
                        new ScreenDescriptor("Probe stand-in") { TextEchoProperty = "NoSuchField" }),
                },
            }, problems);

            Assert.Contains(problems, p => p.Contains("NoSuchProperty"));
            Assert.Contains(problems, p => p.Contains("NoSuchMethod"));
            Assert.Contains(problems, p => p.Contains("NoSuchTabChange"));
            Assert.Contains(problems, p => p.Contains("NoSuchContent"));
            Assert.Contains(problems, p => p.Contains("NoSuchFlag"));
            Assert.Contains(problems, p => p.Contains("NoSuchHint"));
            Assert.Contains(problems, p => p.Contains("NoSuchText"));
            Assert.Contains(problems, p => p.Contains("NoSuchMove"));
            Assert.Contains(problems, p => p.Contains("NoSuchField"));
            Assert.Contains(problems, p => p.Contains("NoSuchShownFlag"));
            Assert.Contains(problems, p => p.Contains("NoSuchPanelFlag"));
            Assert.Contains(problems, p => p.Contains("NoSuchKind"));
            Assert.Contains(problems, p => p.Contains("NoSuchEscapeFlag"));
            foreach (string name in new[] { "Title", "Description", "Answer", "Picture", "Button", "Label", "Note", "Press", "Tooltip" })
            {
                Assert.Contains(problems, p => p.Contains($"'NoSuch{name}'"));
            }

            Assert.Contains(problems, p => p.Contains("NoSuchWayBack"));
            Assert.Contains(problems, p => p.Contains("No.Such.View"));
            Assert.Contains(problems, p => p.Contains("NoSuchHandler"));
            Assert.Contains(problems, p => p.Contains("InitialMenuVM._dataSource"));
            Assert.Contains(problems, p => p.Contains("activate method 'OnPropertyChanged that takes 0'"));
            Assert.Equal(27, problems.Count);
        }

        /// <summary>
        /// A list whose entries the screen shows with the selected item (ScreenDescriptor.ItemDetailList,
        /// round 164): the list is looked for on the item, and the text on what the list holds.
        /// </summary>
        [Theory]
        [InlineData("Feats", "Description", null)]
        [InlineData("NoSuchList", "Description", "NoSuchList")]
        [InlineData("Feats", "NoSuchText", "NoSuchText")]
        public void AListOfDetailsIsLookedForOnTheItem_AndItsTextOnWhatTheListHolds(string list, string text, string? missing)
        {
            var problems = new List<string>();
            Type host = FindType("TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.CharacterCreationCultureStageVM")!;

            CheckDescriptor(host, new ScreenDescriptor("Probe")
            {
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                ItemSelectedProperty = "IsSelected",
                ItemDetailList = (list, text),
            }, problems);

            Assert.Equal(missing == null ? 0 : 1, problems.Count);
            Assert.All(problems, problem => Assert.Contains($"'{missing}'", problem));
        }

        /// <summary>
        /// A popup's flag that stands on the screen under it (ScreenDescriptor.PopupFlagOnHost,
        /// round 152) is looked for there, and not on the popup.
        /// </summary>
        [Fact]
        public void APopupsFlagOnTheScreenIsLookedForOnTheScreen()
        {
            var problems = new List<string>();
            Type host = FindType("TaleWorlds.MountAndBlade.ViewModelCollection.InitialMenu.InitialMenuVM")!;

            CheckDescriptor(host, new ScreenDescriptor("Probe")
            {
                AutoPopups = new[]
                {
                    ("MenuOptions", "IsProfileSelectionEnabled", new ScreenDescriptor("Probe popup") { PopupFlagOnHost = true }),
                    ("MenuOptions", "NoSuchHostFlag", new ScreenDescriptor("Probe popup") { PopupFlagOnHost = true }),
                },
            }, problems);

            Assert.Equal(new[] { "NoSuchHostFlag" }, problems.Select(p => p.Contains("NoSuchHostFlag") ? "NoSuchHostFlag" : p));
        }

        [Fact]
        public void EveryDeclaredMemberExistsOnTheRealViewModel()
        {
            var problems = new List<string>();
            foreach (string typeName in _registry.RegisteredTypeNames.OrderBy(n => n, StringComparer.Ordinal))
            {
                Type? host = FindType(typeName);
                if (host == null)
                {
                    problems.Add($"{typeName}: type not found in the reference assemblies.");
                    continue;
                }

                CheckDescriptor(host, _registry.Find(typeName)!, problems);
            }

            // A search runs over the back companion of the screen that declares it: the
            // encyclopedia's over its bar (round 150).
            foreach (string typeName in _registry.RegisteredTypeNames)
            {
                ScreenDescriptor declares = _registry.Find(typeName)!;
                if (declares.Search == null)
                {
                    continue;
                }

                Type? companion = declares.BackCompanionName != null && _companionTypeNames.TryGetValue(declares.BackCompanionName, out string? companionType)
                    ? FindType(companionType)
                    : null;
                if (companion == null)
                {
                    problems.Add($"{typeName}: its search has no companion to run over.");
                    continue;
                }

                CheckDescriptor(companion, declares.Search, problems);
            }

            Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
        }

        /// <summary>
        /// The event log's list is hand-built (KnownScreens.CreateEventLogSource), so its
        /// reads are not declared on a descriptor; they are listed here instead.
        /// </summary>
        [Fact]
        public void TheEventLogsHandBuiltReadsExistOnTheGamesViewModels()
        {
            var problems = new List<string>();
            void Missing(string what, string name) => problems.Add($"Event log: {what} '{name}' not found.");

            Type? chat = FindType("TaleWorlds.MountAndBlade.ViewModelCollection.Multiplayer.MPChatVM");
            Type? line = FindType("TaleWorlds.MountAndBlade.ViewModelCollection.Multiplayer.MPChatLineVM");
            Assert.NotNull(chat);
            Assert.NotNull(line);

            foreach (string property in new[] { "IsTypingText", "IncludeCombatLog", "ToggleCombatLogText", "MessageHistory" })
            {
                CheckPath(chat!, property, "property", Missing);
            }

            CheckMethod(chat!, "ToggleIncludeCombatLog", "method", Missing);
            CheckPath(line!, "ChatLine", "line text", Missing);

            Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
        }

        /// <summary>
        /// The order panel's transfer popup is hand-built too (KnownScreens.CreateOrderTransferSource,
        /// round 111): its reads and its three methods, against the game's view models.
        /// </summary>
        [Fact]
        public void TheOrderTransfersHandBuiltReadsExistOnTheGamesViewModels()
        {
            var problems = new List<string>();
            void Missing(string what, string name) => problems.Add($"Order transfer: {what} '{name}' not found.");

            const string order = "TaleWorlds.MountAndBlade.ViewModelCollection.Order.";
            Type? controller = FindType(order + "MissionOrderTroopControllerVM");
            Type? target = FindType(order + "OrderTroopItemVM");
            Type? kind = FindType(order + "OrderTroopItemFormationClassVM");
            Assert.NotNull(controller);
            Assert.NotNull(target);
            Assert.NotNull(kind);

            foreach (string property in new[]
            {
                "IsTransferActive", "IsTransferValid", "TransferTitleText", "AcceptText", "CancelText",
                "TransferValue", "TransferMaxValue", "TransferTargetList",
            })
            {
                CheckPath(controller!, property, "property", Missing);
            }

            CheckMethod(controller!, "ExecuteSelectTransferTroop", "method", Missing, takes: 1);
            foreach (string method in new[] { "ExecuteConfirmTransfer", "ExecuteCancelTransfer" })
            {
                CheckMethod(controller!, method, "method", Missing);
            }

            foreach (string property in new[] { "FormationName", "IsSelected", "IsSelectable", "ActiveFormationClasses" })
            {
                CheckPath(target!, property, "target property", Missing);
            }

            CheckPath(kind!, "FormationClassValue", "kind property", Missing);
            CheckPath(kind!, "TroopCount", "kind property", Missing);

            Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
        }

        private Type? FindType(string fullName)
        {
            foreach (Assembly assembly in _game.Assemblies)
            {
                Type? type = assembly.GetType(fullName, throwOnError: false);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        private void CheckDescriptor(Type host, ScreenDescriptor descriptor, List<string> problems)
        {
            string screen = $"{descriptor.ScreenName} ({host.Name})";
            void Missing(string what, string name) => problems.Add($"{screen}: {what} '{name}' not found.");

            // Change events routed from child ViewModels report as the host's, so a declared
            // change may name a member of the host or of any child.
            var changeHosts = new List<Type> { host };
            foreach (string childPath in descriptor.ChildViewModelProperties)
            {
                Type? child = ResolvePath(host, childPath, out bool childVerifiable);
                if (child == null && childVerifiable)
                {
                    Missing("child property", childPath);
                }
                else if (child != null)
                {
                    changeHosts.Add(child);
                }
            }

            void CheckChange(string? declared, string what)
            {
                if (declared != null && !changeHosts.Any(type => HasMember(type, declared)))
                {
                    Missing(what, declared);
                }
            }

            foreach (string declared in descriptor.ReannounceOnPropertyChange)
            {
                CheckChange(declared, "re-announce property");
            }

            CheckChange(descriptor.TabChangeProperty, "tab change property");

            foreach (string entry in descriptor.AnnounceProperties)
            {
                int gate = entry.IndexOf('?');
                if (gate > 0)
                {
                    CheckPath(host, entry.Substring(0, gate), "gate property", Missing);
                    CheckPath(host, entry.Substring(gate + 1), "announce property", Missing);
                }
                else
                {
                    CheckPath(host, entry, "announce property", Missing);
                }
            }

            foreach (string property in descriptor.ActivateAnnounceScreenProperties)
            {
                CheckPath(host, property, "screen property", Missing);
            }

            CheckPath(host, descriptor.TextEchoProperty, "echo property", Missing);
            CheckPath(host, descriptor.TextEchoObfuscatedProperty, "echo flag", Missing);
            CheckPath(host, descriptor.TextEchoValidationProperty, "echo validation", Missing);
            CheckPath(host, descriptor.OverlayModalProperty, "modal property", Missing);
            CheckPath(host, descriptor.ShownProperty, "shown flag", Missing);
            CheckPath(host, descriptor.EscapeClearsWhileProperty, "Escape's flag", Missing);
            CheckPath(host, descriptor.OverlayShownProperty, "panel's shown flag", Missing);
            CheckPath(host, descriptor.DoneButton?.EnabledProperty, "Done button's flag", Missing);
            CheckPath(host, descriptor.DoneButton?.DisabledProperty, "Done button's flag", Missing);
            CheckPath(host, descriptor.DoneButton?.ReasonPath, "Done button's reason", Missing);
            CheckPath(host, descriptor.DoneButton?.TextProperty, "Done button's text", Missing);
            if (descriptor.OverlayQuestion is { } question)
            {
                CheckPath(host, question.TitleProperty, "question's title", Missing);
                CheckPath(host, question.DescriptionProperty, "question's description", Missing);
                CheckPath(host, question.AnsweredTitleProperty, "title after the answer", Missing);
                CheckPath(host, question.PictureProperty, "question's picture", Missing);
                foreach (StoryNoticeQuestion.Button button in question.Buttons)
                {
                    CheckPath(host, button.ShownProperty, "button's flag", Missing);
                    CheckPath(host, button.LabelProperty, "button's text", Missing);
                    CheckPath(host, button.NoteProperty, "button's note", Missing);
                    CheckPath(host, button.TooltipProperty, "button's tooltip", Missing);
                    CheckMethod(host, button.Method, "button's method", Missing);
                }
            }

            CheckMethod(host, descriptor.ActivateMethod, "activate method", Missing);
            CheckMethod(host, descriptor.OverlayActivateMethod, "overlay method", Missing);
            CheckMethod(host, descriptor.TabNextMethod, "tab method", Missing);
            CheckMethod(host, descriptor.TabPreviousMethod, "tab method", Missing);
            CheckMethod(host, descriptor.OnOpenMethod, "method on opening", Missing);
            foreach (BulkMove move in descriptor.BulkMoves)
            {
                CheckMethod(host, move.Method, "bulk move", Missing, takes: null);
            }

            CheckMethod(host, descriptor.Escape?.Method, "Escape's method", Missing);
            if (descriptor.Escape is { Method: null })
            {
                CheckMethod(FindType(GameScreenTypes.Map)!, ScreenEscape.MapsMenu, "the map's menu", Missing);
            }

            foreach ((string view, string method) in descriptor.Escape?.HeardIn ?? Array.Empty<(string, string)>())
            {
                CheckWhereAKeyIsHeard(view, method, Missing);
            }

            if (descriptor.TabbedOptions != null)
            {
                TabbedOptionsDescriptor tabs = descriptor.TabbedOptions;
                CheckMethod(host, tabs.NextTabMethod, "tab method", Missing);
                CheckMethod(host, tabs.PreviousTabMethod, "tab method", Missing);
                CheckChange(tabs.TabChangeProperty, "tab change property");
                MethodInfo? active = FindMethod(host, tabs.ActiveCategoryMethod, takes: 0);
                if (active == null)
                {
                    Missing("category method", tabs.ActiveCategoryMethod);
                }
                else if (!HasMember(active.ReturnType, tabs.CategoryNameProperty))
                {
                    Missing("category name property", tabs.CategoryNameProperty);
                }
            }

            CheckCompanion(descriptor.BackCompanionName, descriptor.BackMethod, descriptor.BackEnabledProperty, Missing);
            if (descriptor.CompanionListEntries != null)
            {
                foreach ((string label, string companion, string method, string? enabled) in descriptor.CompanionListEntries)
                {
                    CheckCompanion(companion, method, enabled, Missing);
                }
            }

            if (descriptor.ActivationPopupProperty != null && descriptor.ActivationPopupDescriptor != null)
            {
                CheckPopup(host, descriptor.ActivationPopupProperty, descriptor.ActivationPopupVisibleProperty,
                    descriptor.ActivationPopupDescriptor, problems, Missing);
            }

            if (descriptor.AutoPopups != null)
            {
                foreach ((string property, string visible, ScreenDescriptor popup) in descriptor.AutoPopups)
                {
                    CheckChange(popup.PopupOpensOnChangeOf, "popup's opening change");
                    CheckPopup(host, property, visible, popup, problems, Missing);
                }
            }

            if (descriptor.StandIns != null)
            {
                foreach ((_, ScreenDescriptor standIn) in descriptor.StandIns)
                {
                    CheckDescriptor(host, standIn, problems);
                }
            }

            if (descriptor.OverlaySession != null)
            {
                // The session speaks over the overlay's own view model.
                (string visible, ScreenDescriptor session) = descriptor.OverlaySession.Value;
                CheckPath(host, visible, "session flag", Missing);
                CheckDescriptor(host, session, problems);
            }

            if (descriptor.ListPropertyName != null)
            {
                Type? list = ResolvePath(host, descriptor.ListPropertyName, out bool verifiable);
                if (list == null)
                {
                    if (verifiable)
                    {
                        Missing("list property", descriptor.ListPropertyName);
                    }

                    return;
                }

                Type? item = ElementType(list);
                if (item != null)
                {
                    CheckItem(item, descriptor, Missing);
                }
            }
        }

        private void CheckItem(Type item, ScreenDescriptor descriptor, Action<string, string> missing)
        {
            CheckPath(item, descriptor.ItemTextProperty, "item text", missing);
            CheckPath(item, descriptor.ItemDisabledProperty, "item flag", missing);
            CheckPath(item, descriptor.ItemEnabledProperty, "item flag", missing);
            CheckPath(item, descriptor.ItemHiddenProperty, "item flag", missing);
            CheckPath(item, descriptor.ItemDisabledDetailProperty, "item reason", missing);
            CheckPath(item, descriptor.ItemActivateToggleProperty, "item toggle", missing);
            CheckPath(item, descriptor.ItemSelectedProperty, "item flag", missing);
            CheckPath(item, descriptor.ItemEncyclopediaLinkProperty, "item link", missing);
            CheckMethod(item, descriptor.ItemActivateMethod, "item method", missing);
            CheckMethod(item, descriptor.ItemFocusMethod, "item focus method", missing);
            CheckMethod(item, descriptor.ItemEncyclopediaMethod, "item method", missing);
            foreach (string property in descriptor.ItemDetailProperties)
            {
                CheckPath(item, property, "item detail", missing);
            }

            if (descriptor.ItemDetailList is (string details, string text))
            {
                Type? list = ResolvePath(item, details, out bool verifiable);
                if (list == null && verifiable)
                {
                    missing("item's list of details", details);
                }

                Type? detail = list == null ? null : ElementType(list);
                if (detail != null)
                {
                    CheckPath(detail, text, "item detail", missing);
                }
            }

            foreach (string property in descriptor.ItemActivateAnnounceProperties)
            {
                CheckPath(item, property, "item detail", missing);
            }

            if (descriptor.ItemTextExtraParts != null)
            {
                foreach ((string label, string property, bool skip) in descriptor.ItemTextExtraParts)
                {
                    CheckPath(item, property, "item part", missing);
                }
            }

            if (descriptor.ItemFlagSuffixes != null)
            {
                foreach ((string property, string word) in descriptor.ItemFlagSuffixes)
                {
                    CheckPath(item, property, "item flag", missing);
                }
            }

            CheckPath(item, descriptor.ItemKindWord?.Property, "item kind", missing);
        }

        private void CheckPopup(
            Type host, string property, string visibleProperty, ScreenDescriptor popup,
            List<string> problems, Action<string, string> missing)
        {
            Type? popupType = ResolvePath(host, property, out bool verifiable);
            if (popupType == null)
            {
                if (verifiable)
                {
                    missing("popup property", property);
                }

                return;
            }

            // The flag stands on the popup, or on the screen under it where the popup says so.
            if (popup.PopupFlagOnHost ? !HasMember(host, visibleProperty) : !HasMember(popupType, visibleProperty))
            {
                missing("popup visibility", popup.PopupFlagOnHost ? visibleProperty : $"{property}.{visibleProperty}");
            }

            CheckDescriptor(popupType, popup, problems);
        }

        private void CheckCompanion(string? companion, string? method, string? enabledProperty, Action<string, string> missing)
        {
            if (companion == null)
            {
                return;
            }

            if (!_companionTypeNames.TryGetValue(companion, out string typeName))
            {
                missing("companion", companion);
                return;
            }

            Type? type = FindType(typeName);
            if (type == null)
            {
                missing("companion type", typeName);
                return;
            }

            CheckMethod(type, method, $"companion '{companion}' method", missing);
            CheckPath(type, enabledProperty, $"companion '{companion}' property", missing);
        }

        private void CheckPath(Type type, string? path, string what, Action<string, string> missing)
        {
            if (path == null)
            {
                return;
            }

            if (ResolvePath(type, path, out bool verifiable) == null && verifiable)
            {
                missing(what, path);
            }
        }

        /// <summary>A view of the game's that hears Escape itself: the patch passes its method over, which answers nothing or whether it heard, and finds the screen by the view's field.</summary>
        private void CheckWhereAKeyIsHeard(string view, string method, Action<string, string> missing)
        {
            Type? type = FindType(view);
            if (type == null)
            {
                missing("view that hears Escape", view);
                return;
            }

            string? answers = FindMethod(type, method)?.ReturnType.FullName;
            if (answers != "System.Void" && answers != "System.Boolean")
            {
                missing("method that hears Escape", $"{type.Name}.{method}");
            }

            if (!HasMember(type, ScreenEscape.ScreenOfAView))
            {
                missing("the view's screen", $"{type.Name}.{ScreenEscape.ScreenOfAView}");
            }
        }

        /// <param name="takes">How many things the mod hands the method as it calls it. Null for one that is patched and not called.</param>
        private void CheckMethod(Type type, string? name, string what, Action<string, string> missing, int? takes = 0)
        {
            if (name != null && FindMethod(type, name, takes) == null)
            {
                missing(what, FindMethod(type, name) == null ? name : $"{name} that takes {takes}");
            }
        }

        /// <summary>
        /// Walks a dotted path through property and field types. Null with verifiable=true
        /// means a segment is genuinely missing; null with verifiable=false means the walk
        /// hit a type that cannot be inspected further (object, an interface, or a type
        /// from an assembly outside the reference set).
        /// </summary>
        private Type? ResolvePath(Type type, string path, out bool verifiable)
        {
            verifiable = true;
            Type current = type;
            foreach (string segment in path.Split('.'))
            {
                if (current.FullName == "System.Object" || current.IsInterface)
                {
                    verifiable = false;
                    return null;
                }

                MemberInfo? member = FindMember(current, segment);
                if (member == null)
                {
                    return null;
                }

                try
                {
                    current = member is PropertyInfo property ? property.PropertyType : ((FieldInfo)member).FieldType;
                }
                catch (FileNotFoundException)
                {
                    verifiable = false;
                    return null;
                }
            }

            return current;
        }

        private bool HasMember(Type type, string name) => FindMember(type, name) != null;

        /// <summary>
        /// A declared type is a LOWER bound on what the game hands the mod at runtime
        /// (OptionsVM.GetActiveCategory is typed to the base category while it returns
        /// the grouped subtype that carries Name), so a member found on the type, its
        /// bases, or any subtype in the reference set counts as present.
        /// </summary>
        private MemberInfo? FindMember(Type type, string name)
        {
            return FindInHierarchy(type, current => (MemberInfo?)current.GetProperty(name, Declared) ?? current.GetField(name, Declared));
        }

        private MethodInfo? FindMethod(Type type, string name, int? takes = null)
        {
            return (MethodInfo?)FindInHierarchy(type, current => current.GetMethods(Declared)
                .FirstOrDefault(m => m.Name == name && (takes == null || m.GetParameters().Length == takes)));
        }

        private MemberInfo? FindInHierarchy(Type type, Func<Type, MemberInfo?> lookup)
        {
            for (Type? current = type; current != null; current = current.BaseType)
            {
                MemberInfo? member = lookup(current);
                if (member != null)
                {
                    return member;
                }
            }

            foreach (Type derived in DerivedTypes(type))
            {
                MemberInfo? member = lookup(derived);
                if (member != null)
                {
                    return member;
                }
            }

            return null;
        }

        private IEnumerable<Type> DerivedTypes(Type baseType)
        {
            foreach (Assembly assembly in _game.Assemblies)
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException partial)
                {
                    types = partial.Types.Where(t => t != null).ToArray()!;
                }

                foreach (Type candidate in types)
                {
                    bool derives;
                    try
                    {
                        derives = candidate != baseType && baseType.IsAssignableFrom(candidate);
                    }
                    catch (FileNotFoundException)
                    {
                        derives = false; // a base somewhere outside the reference set
                    }

                    if (derives)
                    {
                        yield return candidate;
                    }
                }
            }
        }

        /// <summary>The item type of a generic list property (MBBindingList, List, IList of T); null when not generic.</summary>
        private static Type? ElementType(Type listType)
        {
            for (Type? current = listType; current != null; current = current.BaseType)
            {
                if (current.IsGenericType)
                {
                    return current.GetGenericArguments()[0];
                }
            }

            return null;
        }
    }
}
