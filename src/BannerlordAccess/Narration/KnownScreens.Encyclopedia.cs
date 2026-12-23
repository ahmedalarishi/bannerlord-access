using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The encyclopedia: home, lists, detail pages as walkable lists, bookmarks, Left-goes-back, and search.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>
        /// Flattens an encyclopedia article's sections into one browsable list. Shapes:
        /// "link" (NameText, opens via ExecuteLink), "familylink" (link plus Role),
        /// "pair" (Definition: Value), "history" (time: event), "stat" (TypeString:
        /// StatText), "skill" and "trait" (the game's name and the number, SkillsAndTraits),
        /// "picture" (a small picture, by the words that the mouse shows over it; the row's Text is
        /// the picture's file), "sentence" (a link that the page names in a whole
        /// sentence of its own, which is the title then). Scalar sections hold one nested VM (a
        /// hero's faction, a settlement's owner) and read as "Title: text". The title is the one
        /// that the screen writes over the section, read from the page (round 158); the label is
        /// the mod's, for a section without a title and for a title that is missing. Everything
        /// re-reads live.
        /// </summary>
        internal static ListSource CreateEncyclopediaPageSource(
            object viewModel,
            Services.LogService log,
            (string Label, string? Title, string Path, string Shape, bool Scalar)[] sections)
        {
            // Section: the first row of a LIST section (family, members, fiefs), where
            // the heading key stops; a single labelled fact (Leader: X) is not one.
            List<(object Item, string Label, string? Title, string Shape, bool First, bool Section)> Flatten()
            {
                var flat = new List<(object, string, string?, string, bool, bool)>
                {
                    // The bar's bookmark toggle as a page row (round 68): every page VM
                    // carries IsBookmarked/BookmarkHint/ExecuteSwitchBookmarkedState
                    // (EncyclopediaPageVM, decompile-verified; the game persists it).
                    (viewModel, "Bookmark", null, "bookmark", false, false),
                };
                foreach ((string label, string? title, string path, string shape, bool scalar) in sections)
                {
                    if (shape == "upgrade" || shape == "upgradefrom")
                    {
                        // The troop tree (round 87): the active troop's own branch and
                        // the troop it grows from, read live from the page's Tree.
                        bool firstTree = true;
                        foreach (object node in TroopTreeNeighbours(viewModel, path, shape == "upgrade", log))
                        {
                            flat.Add((node, label, title, shape, firstTree, firstTree));
                            firstTree = false;
                        }

                        continue;
                    }

                    object? value = ReflectionAccess.ReadProperty<object>(viewModel, path, log);
                    if (value == null)
                    {
                        continue;
                    }

                    if (scalar)
                    {
                        flat.Add((value, label, title, shape, true, false));
                        continue;
                    }

                    if (!(value is System.Collections.IList items))
                    {
                        continue;
                    }

                    bool first = true;
                    foreach (object? item in items)
                    {
                        // A picture without words is an empty one: a troop without a tier.
                        if (item == null || (shape == "picture" && PictureWords(item, log).Length == 0))
                        {
                            continue;
                        }

                        flat.Add((item, label, title, shape, first, first));
                        first = false;
                    }
                }

                return flat;
            }

            string TextFor((object Item, string Label, string? Title, string Shape, bool First, bool Section) entry)
            {
                string? title = entry.First && entry.Title != null
                    ? ReflectionAccess.ReadProperty<string>(viewModel, entry.Title, log)
                    : null;
                bool hasTitle = !string.IsNullOrWhiteSpace(title);
                if (hasTitle && entry.Shape == "sentence")
                {
                    return title!;
                }

                string text;
                switch (entry.Shape)
                {
                    case "bookmark":
                    {
                        // The game's own live label ("Add To Bookmarks" / "Remove From
                        // Bookmarks"); the flag is the fallback wording.
                        string? hint = ReflectionAccess.ReadPropertyAsText(entry.Item, "BookmarkHint.HintText", log);
                        text = !string.IsNullOrWhiteSpace(hint)
                            ? hint!
                            : ReflectionAccess.ReadProperty<bool>(entry.Item, "IsBookmarked", log)
                                ? "Remove from bookmarks"
                                : "Add to bookmarks";
                        break;
                    }

                    case "familylink":
                    {
                        string name = ReflectionAccess.ReadProperty<string>(entry.Item, "NameText", log) ?? "Entry";
                        string? role = ReflectionAccess.ReadProperty<string>(entry.Item, "Role", log);
                        text = string.IsNullOrWhiteSpace(role) ? name : $"{name}, {role}";
                        break;
                    }

                    case "pair":
                    {
                        string definition =
                            ReflectionAccess.ReadProperty<string>(entry.Item, "Definition", log) ?? string.Empty;
                        string value = DescribeMaskedValue(
                            ReflectionAccess.ReadProperty<string>(entry.Item, "Value", log) ?? string.Empty);
                        // The game's definitions end in a colon already ("Culture:").
                        text = Services.LabelValue.Join(definition, value);
                        break;
                    }

                    case "history":
                    {
                        string time = ReflectionAccess.ReadProperty<string>(
                            entry.Item, "HistoryEventTimeText", log) ?? string.Empty;
                        string body = ReflectionAccess.ReadProperty<string>(
                            entry.Item, "HistoryEventText", log) ?? string.Empty;
                        text = Services.LabelValue.Join(time, body);
                        break;
                    }

                    case "stat":
                    {
                        string type = ReflectionAccess.ReadProperty<string>(
                            entry.Item, "TypeString", log) ?? string.Empty;
                        string stat = DescribeMaskedValue(ReflectionAccess.ReadProperty<string>(
                            entry.Item, "StatText", log) ?? string.Empty);
                        text = Services.LabelValue.Join(type, stat);
                        break;
                    }

                    case "skill":
                        text = SkillsAndTraits.Skill(entry.Item, log);
                        break;

                    case "trait":
                        text = SkillsAndTraits.Trait(entry.Item, log);
                        break;

                    case "picture":
                        text = PictureWords(entry.Item, log);
                        break;

                    case "upgrade":
                    case "upgradefrom":
                    {
                        // A troop tree node: its unit's name, plus the perk requirement
                        // the sighted tree shows as an icon with a hover sentence.
                        string name = ReflectionAccess.ReadProperty<string>(entry.Item, "Unit.NameText", log) ?? "Troop";
                        string? requirement = null;
                        if (entry.Shape == "upgrade"
                            && ReflectionAccess.ReadProperty<bool>(entry.Item, "IsAlternativeUpgrade", log))
                        {
                            object? hint = ReflectionAccess.ReadProperty<object>(entry.Item, "AlternativeUpgradeTooltip", log);
                            requirement = TooltipReader.ReadBasicTooltip(hint, log) ?? "needs a perk";
                        }

                        text = requirement == null ? name : $"{name}, {requirement}";
                        break;
                    }

                    default:
                        text = ReflectionAccess.ReadProperty<string>(entry.Item, "NameText", log) ?? "Entry";
                        break;
                }

                return entry.First ? Services.LabelValue.Join(hasTitle ? title : entry.Label, text) : text;
            }

            return new ListSource(
                count: () => Flatten().Count,
                textAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count ? TextFor(flat[index]) : Services.FallbackNames.UnnamedItem();
                },
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                marksAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count && flat[index].Section
                        ? RowMarks.SectionStart
                        : RowMarks.None;
                },
                activationRefusalAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count && IsAFact(flat[index].Shape) ? ListNavigator.NoActionHere : null;
                },
                activateAt: index =>
                {
                    var flat = Flatten();
                    if (index < 0 || index >= flat.Count)
                    {
                        return;
                    }

                    var entry = flat[index];
                    if (entry.Shape == "link" || entry.Shape == "familylink" || entry.Shape == "sentence")
                    {
                        // Opens that entity's page; the movie swap announces it.
                        ReflectionAccess.InvokeParameterlessMethod(entry.Item, "ExecuteLink", log);
                    }
                    else if (entry.Shape == "upgrade" || entry.Shape == "upgradefrom")
                    {
                        object? unit = ReflectionAccess.ReadProperty<object>(entry.Item, "Unit", log);
                        if (unit != null)
                        {
                            ReflectionAccess.InvokeParameterlessMethod(unit, "ExecuteLink", log);
                        }
                    }
                },
                itemAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count ? flat[index].Item : null;
                },
                activateForResultAt: index =>
                {
                    var flat = Flatten();
                    if (index < 0 || index >= flat.Count || flat[index].Shape != "bookmark")
                    {
                        return null; // links keep the plain path: the new page announces itself
                    }

                    if (!ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteSwitchBookmarkedState", log))
                    {
                        return "Bookmarks are unavailable here.";
                    }

                    return ReflectionAccess.ReadProperty<bool>(viewModel, "IsBookmarked", log)
                        ? "Bookmarked."
                        : "Bookmark removed.";
                });
        }

        /// <summary>Whether a row of this shape is only there to be heard: it leads to no page, and it is not the bookmark.</summary>
        private static bool IsAFact(string shape)
        {
            switch (shape)
            {
                case "bookmark":
                case "link":
                case "familylink":
                case "sentence":
                case "upgrade":
                case "upgradefrom":
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>What the mouse shows over a small picture of a page; empty where the page has none to show.</summary>
        private static string PictureWords(object picture, Services.LogService log) =>
            ReflectionAccess.ReadPropertyAsText(picture, "Hint.HintText", log) ?? string.Empty;

        /// <summary>A stat the game withholds, an unmet hero's age or an unvisited town's numbers, as the word every tooltip has for it too.</summary>
        private static string DescribeMaskedValue(string value) => Services.MaskedValue.InWords(value);

        /// <summary>
        /// The troop tree the sighted unit page draws (EncyclopediaUnitPageVM.Tree: nested
        /// EncyclopediaTroopTreeNodeVM nodes with Branch, IsActiveUnit and a linking Unit
        /// — decompile-verified v1.4.8): the active troop's direct upgrades, or the troop
        /// it upgrades from. Read live; empty when the page carries no tree.
        /// </summary>
        internal static List<object> TroopTreeNeighbours(object viewModel, string treePath, bool upgrades, Services.LogService log)
        {
            var result = new List<object>();
            object? root = ReflectionAccess.ReadProperty<object>(viewModel, treePath, log);
            if (root == null)
            {
                return result;
            }

            var pending = new Stack<(object Node, object? Parent)>();
            pending.Push((root, null));
            int visited = 0;
            while (pending.Count > 0 && visited++ < 512)
            {
                (object node, object? parent) = pending.Pop();
                if (ReflectionAccess.ReadProperty<bool>(node, "IsActiveUnit", log))
                {
                    if (upgrades)
                    {
                        result.AddRange(ReflectionAccess.ReadList(node, "Branch", log));
                    }
                    else if (parent != null)
                    {
                        result.Add(parent);
                    }

                    return result;
                }

                foreach (object child in ReflectionAccess.ReadList(node, "Branch", log))
                {
                    pending.Push((child, node));
                }
            }

            return result;
        }

        /// <summary>The game's name for a list of the encyclopedia ("Settlements"), which its home page has on the row that leads here.</summary>
        private static string EncyclopediaListName(object list, Services.LogService log)
        {
            string? name = ReflectionAccess.InvokeParameterlessFunction(list, "GetName", log) as string;
            return string.IsNullOrWhiteSpace(name) ? "List" : name!;
        }

        private static readonly (string, string, string, string?)[] EncyclopediaForwardEntry =
        {
            ("Forward", "EncyclopediaBar", "ExecuteForward", "IsForwardEnabled"),
        };

        /// <summary>
        /// The encyclopedia search session (Slash on any encyclopedia page, or the row Search at
        /// the top of its list, round 150): a synthetic context over the navigator companion.
        /// Typed characters write the game's own SearchText — whose SETTER performs the search
        /// (decompile-verified), so the mouse-only search widget is never needed. The game is
        /// told that its search was used, as its own click on the box tells it. Results say what
        /// they are in the pages' words (round 150) and open with Enter via their own Execute
        /// (GoToLink), which ends the session. Right is the box's, by the owner's word.
        /// </summary>
        public static readonly ScreenDescriptor EncyclopediaSearch = new ScreenDescriptor("Search")
        {
            AnnounceProperties = new[] { "SearchText" },
            AttachHint = "Type to search; results appear from three letters. "
                + "Up and down browse results, Enter opens one. Escape cancels.",
            ListPropertyName = "SearchResults",
            ItemTextProperty = "OrgNameText",
            ItemKindWord = ("PageType", Services.EncyclopediaKindWords.Of),
            ItemActivateMethod = "Execute",
            TextEchoProperty = "SearchText",
            SuppressBareSpaceActivation = true, // Space is a typed character here
            EscapeClearsWhileProperty = "IsSearchResultsShown",
            OnOpenMethod = "ExecuteOnSearchActivated",
            RereadWithoutHint = true,
        };

        // The parts of each page: the mod's own label, the property of the page with the title
        // that the screen writes over the part, null where it writes none; the part's property,
        // how its rows read, and whether it is one thing or a list. The pages' view models and
        // their prefabs, read from the game's code, v1.5.7.
        private static readonly (string, string?, string, string, bool)[] EncyclopediaHeroSections =
        {
            ("Stats", "InfoText", "Stats", "pair", false),
            // Both lists exist on the page VM (verified v1.4.8) and stay empty for
            // unmet heroes — the game itself withholds them (round 31).
            ("Traits", "TraitsText", "Traits", "trait", false),
            ("Skills", "SkillsText", "Skills", "skill", false),
            ("Faction", "ClanText", "Faction", "link", true),
            ("Mentor", null, "Master", "link", true),
            ("Family", "FamilyText", "Family", "familylink", false),
            ("Companions", "CompanionsText", "Companions", "link", false),
            ("Allies", "AlliesText", "Allies", "link", false),
            // Those past the thirteenth: the screen counts them, "+4", and names them on hover.
            ("More friends", null, "AdditionalAllies", "link", false),
            ("Enemies", "EnemiesText", "Enemies", "link", false),
            ("More enemies", null, "AdditionalEnemies", "link", false),
            ("Settlements", "SettlementsText", "Settlements", "link", false),
            ("History", null, "History", "history", false),
        };

        private static readonly (string, string?, string, string, bool)[] EncyclopediaClanSections =
        {
            ("Clan facts", "InfoText", "ClanInfo", "pair", false),
            ("Leader", "LeaderText", "Leader", "link", true),
            ("Kingdom", "PartOfText", "ParentKingdom", "link", true),
            ("Members", "MembersText", "Members", "link", false),
            ("Fiefs", "SettlementsText", "Settlements", "link", false),
            ("At war with", "EnemiesText", "Enemies", "link", false),
            // With the player's clan, or, on the page of that one, with every clan that has one.
            ("Blood feuds", "BloodFeudsText", "BloodFeuds", "link", false),
            ("History", null, "History", "history", false),
        };

        private static readonly (string, string?, string, string, bool)[] EncyclopediaKingdomSections =
        {
            ("Leader", "LeaderText", "Leader", "link", true),
            ("Clans", "ClansText", "Clans", "link", false),
            ("At war with", "EnemiesText", "Enemies", "link", false),
            ("Alliances", "AlliancesText", "Alliances", "link", false),
            ("Trade agreements", "TradeAgreementsText", "TradeAgreements", "link", false),
            ("Settlements", "SettlementsText", "Settlements", "link", false),
            ("History", null, "History", "history", false),
        };

        private static readonly (string, string?, string, string, bool)[] EncyclopediaUnitSections =
        {
            // The two pictures under the name: the troop's tier and its kind. The skills are what
            // the mouse shows over the troop in the tree (TooltipRefresherCollection.
            // RefreshCharacterTooltip, EncyclopediaUnitTreeNodeItem.xml): the page's own grid of
            // them is commented out. The tree's neighbours are read since round 87.
            ("Facts", null, "PropertiesList", "picture", false),
            ("Skills", null, "Skills", "skill", false),
            ("Upgrades to", null, "Tree", "upgrade", false),
            ("Upgrades from", null, "Tree", "upgradefrom", false),
        };

        private static readonly (string, string?, string, string, bool)[] EncyclopediaSettlementSections =
        {
            ("Owner", "OwnerText", "Owner", "link", true),
            ("Bound to", "BoundSettlementText", "BoundSettlement", "sentence", true),
            ("Facts", null, "LeftSideProperties", "stat", false),
            ("More facts", null, "RightSideProperties", "stat", false),
            ("Notables", "NotableCharactersText", "NotableCharacters", "link", false),
            ("Villages", "SettlementsText", "Settlements", "link", false),
            ("History", null, "History", "history", false),
        };

        /// <summary>The encyclopedia: home, lists, detail pages as walkable lists, bookmarks, Left-goes-back, and search.</summary>
        private static void RegisterEncyclopedia(ScreenDescriptorRegistry registry)
        {
            // The encyclopedia (N on the map and in settlement scenes). Every page swap is
            // a real LoadMovie/ReleaseMovie pair on its own ViewModel (decompile-verified:
            // EncyclopediaData), so each page is an ordinary context swap. No native
            // Confirm mapping exists here, so Enter activates links directly. Page
            // history lives in the navigator bar (movie 'EncyclopediaBar'), registered as
            // a silent companion: LEFT goes back a page through its ExecuteBack — the
            // field-found gap where a blind player could enter pages but never leave them.
            // It also tells whether the encyclopedia has just been opened: only then does a
            // page say "Encyclopedia" before its kind (round 149, the owner's ask).
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.EncyclopediaNavigatorVM",
                new ScreenDescriptor("Encyclopedia bar")
                {
                    CompanionName = "EncyclopediaBar",
                });

            ScreenDescriptor WithEncyclopediaBack(ScreenDescriptor descriptor)
            {
                descriptor.BackCompanionName = "EncyclopediaBar";
                descriptor.BackMethod = "ExecuteBack";
                descriptor.BackEnabledProperty = "IsBackEnabled";
                descriptor.RightActivatesItem = true; // Right opens like Enter, mirroring Left = back
                descriptor.Search = EncyclopediaSearch; // the box in the bar at the top (round 150)
                return descriptor;
            }

            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.EncyclopediaHomeVM",
                WithEncyclopediaBack(new ScreenDescriptor("Encyclopedia")
                {
                    // No announce properties: HomeTitleText is literally "Encyclopedia"
                    // and doubled our screen name (field round 63).
                    AttachHint = "Up and down browse categories, Enter or Right opens one. "
                        + "Left goes back a page, {Slash} searches, Escape closes.",
                    ListPropertyName = "Lists",
                    ItemTextProperty = "Name",
                    ItemActivateMethod = "Execute",
                }));
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.List.EncyclopediaListVM",
                WithEncyclopediaBack(new ScreenDescriptor("Encyclopedia list")
                {
                    // The path at the top of the screen names the list, "Home \ Settlements".
                    ScreenNameInside = string.Empty,
                    AnnounceBody = EncyclopediaListName,
                    AttachHint = "Up and down browse entries, Enter or Right opens one. "
                        + "Left goes back a page, {Slash} searches, Escape closes.",
                    ListPropertyName = "Items",
                    ItemTextProperty = "Name",
                    // The sort column's value for this entry (relation, age, strength...).
                    ItemTextExtraParts = new[] { (string.Empty, "ComparedValue", false) },
                    // Bookmarked entries sort first in the game's list; say why.
                    ItemFlagSuffixes = new[] { ("IsBookmarked", "bookmarked") },
                    ItemActivateMethod = "Execute",
                }));

            // Encyclopedia detail pages: the article text reads on arrival and on Up past
            // the top; Up and Down browse the page as a list — the Forward control first
            // (the user's design: bar buttons live on top of the article, the foundation
            // for page links), then the page's own linked entities and info rows with
            // section labels. Enter or Right opens the focused entity's page.
            const string PageHint = "Up and down browse this page, Enter or Right opens an entry, "
                + "Left goes back, {Slash} searches, Home reads the article text. Escape closes.";
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages.EncyclopediaConceptPageVM",
                WithEncyclopediaBack(new ScreenDescriptor("Encyclopedia article")
                {
                    ScreenNameInside = "Article",
                    AnnounceProperties = new[] { "TitleText", "DescriptionText" },
                    AttachHint = PageHint,
                    CompanionListEntries = EncyclopediaForwardEntry,
                }));
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages.EncyclopediaHeroPageVM",
                WithEncyclopediaBack(new ScreenDescriptor("Encyclopedia, hero")
                {
                    ScreenNameInside = "Hero",
                    // InfoHiddenReasonText carries "you haven't met this hero" (verified:
                    // IsHeroInformationHidden) and reads empty otherwise. DeceasedText is a
                    // PERMANENT label ("Deceased") whose visibility is the separate IsDead
                    // bool — hence the gate (field round 32: every hero sounded dead). For
                    // unmet heroes the game masks stat values with "???" (spoken "unknown").
                    // Under the name stand their rank in a kingdom, and the sign of a pregnancy.
                    AnnounceProperties = new[]
                    {
                        "NameText", "KingdomRankText", "IsPregnant?PregnantHint.HintText", "InfoHiddenReasonText",
                        "IsDead?DeceasedText", "InformationText", "LastSeenText",
                    },
                    AttachHint = PageHint,
                    CompanionListEntries = EncyclopediaForwardEntry,
                    CustomListSource = (vm, log) => CreateEncyclopediaPageSource(vm, log, EncyclopediaHeroSections),
                }));
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages.EncyclopediaClanPageVM",
                WithEncyclopediaBack(new ScreenDescriptor("Encyclopedia, clan")
                {
                    ScreenNameInside = "Clan",
                    AnnounceProperties = new[] { "NameText", "DescriptorText", "InformationText" },
                    AttachHint = PageHint,
                    CompanionListEntries = EncyclopediaForwardEntry,
                    CustomListSource = (vm, log) => CreateEncyclopediaPageSource(vm, log, EncyclopediaClanSections),
                }));
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages.EncyclopediaFactionPageVM",
                WithEncyclopediaBack(new ScreenDescriptor("Encyclopedia, kingdom")
                {
                    ScreenNameInside = "Kingdom",
                    AnnounceProperties = new[] { "NameText", "DescriptorText", "InformationText" },
                    AttachHint = PageHint,
                    CompanionListEntries = EncyclopediaForwardEntry,
                    CustomListSource = (vm, log) => CreateEncyclopediaPageSource(vm, log, EncyclopediaKingdomSections),
                }));
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages.EncyclopediaSettlementPageVM",
                WithEncyclopediaBack(new ScreenDescriptor("Encyclopedia, settlement")
                {
                    ScreenNameInside = "Settlement",
                    // Not OwnerText: it is the heading over the owner's picture, "Owner", and
                    // who the owner is stands among the rows.
                    AnnounceProperties = new[] { "NameText", "CultureText", "InformationText" },
                    AttachHint = PageHint,
                    CompanionListEntries = EncyclopediaForwardEntry,
                    CustomListSource = (vm, log) =>
                        CreateEncyclopediaPageSource(vm, log, EncyclopediaSettlementSections),
                }));
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages.EncyclopediaUnitPageVM",
                WithEncyclopediaBack(new ScreenDescriptor("Encyclopedia, troop")
                {
                    ScreenNameInside = "Troop",
                    AnnounceProperties = new[] { "NameText", "DescriptionText" },
                    AttachHint = PageHint,
                    CompanionListEntries = EncyclopediaForwardEntry,
                    CustomListSource = (vm, log) =>
                        CreateEncyclopediaPageSource(vm, log, EncyclopediaUnitSections),
                }));
        }
    }
}
