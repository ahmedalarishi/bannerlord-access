using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The election popup's left panel (round 153): one of ten, chosen by the kind of the
    /// decision, each declared below as the parts it shows, in the order of its prefab
    /// (KingdomDecision.xml with the ten panels beside it, under SandBox's
    /// GUI/Prefabs/KingdomManagement/Decision, and the decision's item view models, read from the
    /// game's files and code, v1.5.7). The panel stands left of the options, so its rows come
    /// before them: its title is a heading, as on the kingdom screen's panels, and the options
    /// begin a part of their own. Several names under one title are a heading and a row for each
    /// (round 165). A number beside a picture is named by the game's own word for the picture.
    /// Period reads what the mouse shows over it, over a portrait or a picture of a place, and over
    /// the two ends of a bar (round 164). Nothing read is kept.
    /// </summary>
    public static partial class KnownScreens
    {
        // The game's words for the pictures beside a panel's numbers: the titles of the tooltips
        // over them, the same texts by the same ids (CampaignUIHelper and the game's strings,
        // read from the game's code and files, v1.5.7). They are said in the game's language.
        private static readonly GameText WallsWord = new GameText("LsZEdD2z", "Walls");
        private static readonly GameText LoyaltyWord = new GameText("YO0x7ZAo", "Loyalty");
        private static readonly GameText ProsperityWord = new GameText("IagYTD5O", "Prosperity");
        private static readonly GameText MilitiaWord = new GameText("gsVtO9A7", "Militia");
        private static readonly GameText SecurityWord = new GameText("MqCH7R4A", "Security");
        private static readonly GameText GarrisonWord = new GameText("jlgjLDo7", "Garrison");
        private static readonly GameText FoodWord = new GameText("qSi4DlT4", "Food");
        private static readonly GameText StrengthWord = new GameText("a8zwLVKj", "Strength");

        // The war icon over the other kingdom's other wars has no tooltip on this panel. The
        // kingdom screen's diplomacy panel names the same icon by its tooltip, this text of the
        // game's (KingdomDiplomacyVM.WarHint, str_kingdom_at_war, read from the game's code and
        // files, v1.5.7).
        private static readonly GameText AtWarWord = new GameText("BtnJh0j4", "At War");

        /// <summary>
        /// The panel of each kind of decision (DecisionItemBaseVM.DecisionType, set by the item
        /// view model of each kind; the panel the screen shows for it, KingdomDecision.xml, read
        /// from the game's code and files, v1.5.7). A decision of kind 0 has no panel.
        /// </summary>
        private static readonly Dictionary<int, DecisionPanelPart[]> DecisionPanels = new Dictionary<int, DecisionPanelPart[]>
        {
            // A town or a castle to give (SettlementDecisionPanel): its numbers in two columns,
            // the left one first.
            [1] = new[]
            {
                PanelTitlePart("SettlementName"),
                SubtitlePart("DetailsText"),
                PersonPart("OwnerText", "Owner"),
                NumberPart(WallsWord, "WallsText", "WallsHint"),
                NumberPart(LoyaltyWord, "LoyaltyText", "LoyaltyHint"),
                NumberPart(ProsperityWord, "ProsperityText", "ProsperityHint"),
                NumberPart(MilitiaWord, "MilitasText", "MilitasHint"),
                NumberPart(SecurityWord, "SecurityText", "SecurityHint"),
                NumberPart(GarrisonWord, "GarrisonText", "GarrisonHint"),
                NumberPart(FoodWord, "FoodText", "FoodHint"),
                NamesPart("NotableCharactersText", "NotableCharacters", Pictures.Person),
                NamesPart("BoundSettlementText", "BoundVillages", Pictures.Place),
            },

            // A clan to expel (ClanExpelDecisionPanel).
            [2] = new[]
            {
                PanelTitlePart("NameText"),
                LinePart("InformationText"),
                PersonPart("LeaderText", "Leader"),
                NumberPart(ProsperityWord, "ProsperityText", "ProsperityHint"),
                NumberPart(StrengthWord, "StrengthText", "StrengthHint"),
                NamesPart("MembersText", "Members", Pictures.Person),
                NamesPart("SettlementsText", "Fiefs", Pictures.Place),
            },

            // A policy (PolicyDecisionPanel), as the kingdom screen's Policies tab shows one.
            [3] = new DecisionPanelPart[]
            {
                (rows, decision, _, log) => AddPolicyPanel(rows, decision, "NameText", "PolicyDescriptionText", "PolicyEffectList", log),
            },

            [4] = KingdomsPanel("WarDescriptionText", "_sourceFaction"),
            [5] = KingdomsPanel("PeaceDescriptionText", "_sourceFaction"),

            // A ruler's election (KingSelectionDecisionPanel): the towns and the castles as links,
            // each kind under its title with the count glued to it, as the game writes it. The
            // policies are one text, and the screen has nothing behind their names.
            [6] = new[]
            {
                PanelTitlePart("NameText"),
                LinksPart("SettlementsText", "SettlementsListText"),
                LinksPart("CastlesText", "CastlesListText"),
                LabeledPart("TotalStrengthText", "TotalStrength", RowMarks.SectionStart),
                LabeledPart("ActivePoliciesText", "ActivePoliciesListText"),
            },

            [7] = KingdomsPanel("StartAllianceDescriptionText", "_sourceFaction"),
            [8] = KingdomsPanel("AcceptCallToWarAgreementDescriptionText", "_callingKingdom"),
            [9] = KingdomsPanel("ProposeCallToWarAgreementDescriptionText", "_calledKingdom"),
            [10] = KingdomsPanel("TradeAgreementDescriptionText", "_sourceFaction"),
        };

        /// <summary>A part of a decision's panel: the rows it shows of the decision, read anew each time the list is.</summary>
        private delegate void DecisionPanelPart(List<PanelRow> rows, object decision, Pictures pictures, LogService log);

        /// <summary>
        /// The panel of the decision on show, rows of its own before the options. A kind the mod
        /// does not know, as after a game update, leaves the panel out, and the log says so once.
        /// </summary>
        private static void AddDecisionPanel(List<PanelRow> rows, object? decision, Pictures pictures, LogService log)
        {
            int kind = ReflectionAccess.ReadProperty<int>(decision, "DecisionType", log);
            if (decision == null || kind == 0)
            {
                return;
            }

            if (!DecisionPanels.TryGetValue(kind, out DecisionPanelPart[]? parts))
            {
                log.WarnOnce($"An election's panel is of a kind the mod does not know: {kind}. It is not read.");
                return;
            }

            foreach (DecisionPanelPart part in parts)
            {
                part(rows, decision, pictures, log);
            }
        }

        /// <summary>
        /// The six panels of a decision between two kingdoms, alike but for their description and
        /// the kingdom on the left (DeclareWarDecisionPanel and the five beside it, read from the
        /// game's files, v1.5.7): the title and the description; beside the two banners the other
        /// kingdom's other wars; the leaders under the game's "Leader", the left one first; then the
        /// bars, no stop of the heading key, since two names are soon passed. The banners are
        /// pictures with no tooltip, and the bars are read by the kingdoms' names, as on the kingdom
        /// screen. The kingdom on the left is yours, or the one that calls or is called to a war,
        /// which the view model keeps under its own name; the other is its TargetFaction.
        /// </summary>
        private static DecisionPanelPart[] KingdomsPanel(string descriptionPath, string leftKingdomPath) => new DecisionPanelPart[]
        {
            PanelTitlePart("NameText"),
            LinePart(descriptionPath),
            (rows, decision, _, log) =>
            {
                if (ReflectionAccess.ReadProperty<bool>(decision, "IsTargetFactionOtherWarsVisible", log))
                {
                    rows.Add(InfoRow(
                        () => OtherFactionsText(
                            PanelText(decision, "TargetFaction.Name", log), Words.Say(AtWarWord), decision, "TargetFactionOtherWars", log),
                        identity: "TargetFactionOtherWars"));
                }
            },
            (rows, decision, pictures, log) =>
            {
                object? Leader(string path) => ReflectionAccess.ReadProperty<object>(decision, path, log);
                AddPictures(
                    rows, decision, "LeaderText", new[] { Leader("SourceFactionLeader"), Leader("TargetFactionLeader") }, Pictures.Person, pictures, log);
            },
            (rows, decision, _, log) =>
            {
                foreach ((object stat, object identity) in Placed(decision, "ComparedStats", log))
                {
                    rows.Add(ComparedStatRow(
                        stat, identity, () => PanelText(decision, leftKingdomPath + ".Name", log), () => PanelText(decision, "TargetFaction.Name", log), log));
                }
            },
        };

        /// <summary>The panel's title, in the big letters at its top: a stop for the heading key.</summary>
        private static DecisionPanelPart PanelTitlePart(string path) =>
            (rows, decision, _, log) => rows.Add(PanelTitle(() => PanelText(decision, path, log), identity: path));

        /// <summary>A title of the game's over a part of the panel, in the middle letters: a heading too.</summary>
        private static DecisionPanelPart SubtitlePart(string path) =>
            (rows, decision, _, log) => rows.Add(PanelTitle(() => PanelText(decision, path, log), identity: path));

        /// <summary>A line of the game's text, where the game gives one.</summary>
        private static DecisionPanelPart LinePart(string path) =>
            (rows, decision, _, log) => AddLine(rows, decision, path, log);

        /// <summary>A title of the game's with the text under it, as "Total Strength: 12000"; the title alone where there is none.</summary>
        /// <param name="marks">A stop of the heading key where a list of names stands before it (AddPictures).</param>
        private static DecisionPanelPart LabeledPart(string labelPath, string valuePath, RowMarks marks = RowMarks.None) =>
            (rows, decision, _, log) => rows.Add(InfoRow(
                () => LabelValue.Join(PanelText(decision, labelPath, log), PanelText(decision, valuePath, log)),
                identity: valuePath).Marked(marks));

        /// <summary>A title of the game's with one portrait under it, as "Owner: Derthert"; the title alone where nobody stands under it.</summary>
        private static DecisionPanelPart PersonPart(string labelPath, string person) =>
            (rows, decision, pictures, log) => rows.Add(InfoRow(
                () => LabelValue.Join(
                    PanelText(decision, labelPath, log), PanelText(decision, $"{person}.{Pictures.Person.Name}", log)),
                pictures.At(Pictures.Person, decision, person),
                labelPath));

        /// <summary>The names under a title of the game's: the title a heading, and a row for each name (AddPictures).</summary>
        private static DecisionPanelPart NamesPart(string labelPath, string listPath, Pictures.Kind kind) =>
            (rows, decision, pictures, log) => AddNames(rows, decision, labelPath, listPath, kind, pictures, log);

        /// <summary>
        /// The places that the game names in one text of links, under a title with their count: a
        /// row for each name here too, with the page that a click on its link opens. The mouse shows
        /// nothing over a link. The title stands over no name as well, for its count: "Castles(0)".
        /// </summary>
        private static DecisionPanelPart LinksPart(string labelPath, string textPath) =>
            (rows, decision, _, log) =>
            {
                rows.Add(NamesTitle(decision, labelPath, log));
                string text = PanelText(decision, textPath, log);
                IReadOnlyList<(string Name, string Page)> links = TextLinks.In(text);
                foreach ((string name, string page) in links)
                {
                    rows.Add(InfoRow(() => name, ScreenRows.Details(() => null, () => page), page));
                }

                if (links.Count == 0 && text.Length > 0)
                {
                    log.WarnOnce($"The names in an election's {textPath} have no links any more. They are read in one row.");
                    AddLine(rows, decision, textPath, log);
                }
            };

        /// <summary>
        /// A number beside a picture, named by the game's word for the picture, as "Loyalty: 60".
        /// Period reads the tooltip over it. Where the game leaves the number out, as "-" or
        /// nothing, the picture stands alone and there is no row.
        /// </summary>
        private static DecisionPanelPart NumberPart(GameText word, string valuePath, string tooltipPath) =>
            (rows, decision, _, log) =>
            {
                string number = PanelText(decision, valuePath, log);
                if (number.Length == 0 || number == "-")
                {
                    return;
                }

                rows.Add(InfoRow(
                    () => LabelValue.Join(Words.Say(word), PanelText(decision, valuePath, log)),
                    ScreenRows.Details(() => TooltipReader.ReadBasicTooltip(
                        ReflectionAccess.ReadProperty<object>(decision, tooltipPath, log), log)),
                    valuePath));
            };
    }
}
