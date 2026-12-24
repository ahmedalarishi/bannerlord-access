using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The party screen's two popups, one of everybody who can be upgraded and one of the
    /// prisoners who can be recruited, and the two buttons over your side that open them (round
    /// 165, the owner's answer: a row for each button). The game has no key for the buttons on a
    /// keyboard. A popup shows the screen's own rows, so a press there is the party list's
    /// (<see cref="PartyUpgrades"/>). Enter keeps the changes and Escape takes them back, by the
    /// game's own keys (PartyTroopManagerVM and its two kinds, PartyHotKeyCategory, and the prefabs
    /// PartyScreen and PartyTroopManagerPopUp, read from the game's code and files, v1.5.7).
    /// </summary>
    internal sealed class PartyPopups : ScreenRows
    {
        internal static readonly Kind Upgrade = new Kind
        {
            Popup = "UpgradePopUp",
            Open = "ExecuteOpenUpgradePopUp",
            Grey = "IsUpgradePopUpDisabled",
            Count = "UpgradableTroopCount",
            Troops = "MainPartyTroops",
            Ready = "NumOfReadyToUpgradeTroops",
            Cost = "UpgradeCostText",
            Picture = PictureWords.Denars,
        };

        internal static readonly Kind Recruit = new Kind
        {
            Popup = "RecruitPopUp",
            Open = "ExecuteOpenRecruitPopUp",
            Grey = "IsRecruitPopUpDisabled",
            Count = "RecruitableTroopCount",
            Troops = "MainPartyPrisoners",
            Ready = "NumOfRecruitablePrisoners",
            Cost = "RecruitMoraleCostText",
            Picture = PictureWords.Morale,
        };

        private readonly object _party;

        // What Left and Right said last in this popup, for the upgrade.
        private readonly HeardChoice _heard = new HeardChoice();

        private readonly PartyUpgrades _upgrades;

        /// <param name="party">The party screen's view model, which has both popups.</param>
        /// <param name="log">Where a failed read or press is told.</param>
        internal PartyPopups(object party, LogService log)
            : base(log)
        {
            _party = party;
            _upgrades = new PartyUpgrades(_heard, log, saysWhatIsNeeded: true);
        }

        /// <summary>The two buttons as rows, each with the number that it shows. Both are always there, and grey where nobody is ready.</summary>
        internal IEnumerable<PanelRow> Buttons() => new[] { Button(Upgrade), Button(Recruit) };

        private PanelRow Button(Kind kind) => new PanelRow(
            text: () => ButtonText(kind),
            activate: () => Run(_party, kind.Open),
            disabled: () => Is(_party, kind.Grey),
            disabledReason: () => ButtonHint(kind),
            item: Details(() => ButtonHint(kind)),
            identity: kind.Popup);

        /// <summary>A button's row as it stands now, for the words after its popup has closed: "Upgrade Troops, 9".</summary>
        internal string ButtonNow(Kind kind) =>
            Is(_party, kind.Grey) ? ListNavigator.DisabledRow(ButtonText(kind), ButtonHint(kind)) : ButtonText(kind);

        private string ButtonText(Kind kind) => Listed(Text(_party, kind.Popup + ".TitleText"), $"{Number(_party, kind.Count)}");

        /// <summary>What the mouse shows over a button: that somebody is ready, or why it is grey.</summary>
        private string? ButtonHint(Kind kind) => TooltipReader.ReadHint(_party, kind.Popup + ".OpenButtonHint.HintText", Log);

        /// <summary>
        /// The troops in a popup, in its order: of those to upgrade the ones who can go now come
        /// first. The prisoners end with the button for all of them, as on the screen.
        /// </summary>
        internal List<PanelRow> BuildRows(Kind kind)
        {
            List<PanelRow> rows = TroopsIn(kind).ConvertAll(troop => TroopRow(kind, troop));
            if (kind == Recruit)
            {
                rows.Add(new PanelRow(
                    text: () => Text(_party, kind.Popup + ".RecruitAllText"),
                    activateForResult: RecruitEverybody,
                    alternate: RecruitEverybody,
                    identity: "everybody"));
            }

            return rows;
        }

        /// <summary>
        /// A troop in either popup: "Imperial Recruit, 3 of 14 ready, 25 Denars, to Imperial Archer".
        /// There is one thing to do with it, so Space and U are the same. The price is red on the
        /// screen where the gold for one of them is missing.
        /// </summary>
        private PanelRow TroopRow(Kind kind, object troop)
        {
            string id = Text(troop, "StringId");
            bool isUpgraded = kind == Upgrade;
            string Press() => _upgrades.UpgradeOrRecruit(troop, () => _upgrades.HowMany(_party, kind.Troops, id));
            return new PanelRow(
                text: () => Listed(
                    Text(troop, "Name"),
                    $"{Number(troop, kind.Ready)} of {Number(troop, "Number")} ready",
                    $"{Text(troop, kind.Cost)} {Words.Say(kind.Picture)}",
                    When(isUpgraded && !Is(troop, "HasEnoughGold"), "not enough"),
                    isUpgraded && _upgrades.Targets(troop) is string targets ? $"to {targets}" : null),
                adjust: isUpgraded ? direction => _upgrades.Preview(troop, direction) : null,
                activateForResult: Press,
                alternate: Press,
                focus: _heard.Forget,
                item: Details(() => isUpgraded ? _upgrades.Costs(troop) : null, page: () => _upgrades.Page(troop)),
                identity: id);
        }

        /// <summary>
        /// "Recruit All": who came, each with their number, counted in the screen's list. The game
        /// goes through the popup from its end; they are named in the order they stood in.
        /// </summary>
        private string RecruitEverybody()
        {
            var ready = TroopsIn(Recruit).ConvertAll(prisoner => (Id: Text(prisoner, "StringId"), Name: Text(prisoner, "Name")));
            List<int> before = ready.ConvertAll(prisoner => _upgrades.HowMany(_party, Recruit.Troops, prisoner.Id));
            Run(Read(_party, Recruit.Popup), "ExecuteRecruitAll");
            List<string> came = ready
                .Select((prisoner, place) => (prisoner.Name, Count: before[place] - _upgrades.HowMany(_party, Recruit.Troops, prisoner.Id)))
                .Where(prisoner => prisoner.Count > 0)
                .Select(prisoner => MoveWords.Thing(prisoner.Count, prisoner.Name, onlyOne: false))
                .ToList();
            return MoveWords.DidWith("Recruited", came) ?? "Nobody is left to recruit.";
        }

        /// <summary>The troops in a popup, which are the screen's own rows of them.</summary>
        private List<object> TroopsIn(Kind kind) =>
            List(_party, kind.Popup + ".Troops").Select(item => Read(item, "PartyCharacter")).OfType<object>().ToList();

        /// <summary>One of the two, by the names that the party screen has for it, for its button and for its troops.</summary>
        internal sealed class Kind
        {
            /// <summary>The screen's property that holds the popup.</summary>
            public string Popup { get; set; } = string.Empty;

            /// <summary>What a click on its button runs.</summary>
            public string Open { get; set; } = string.Empty;

            /// <summary>The flag that the button is grey.</summary>
            public string Grey { get; set; } = string.Empty;

            /// <summary>The number on the button: how many could go now.</summary>
            public string Count { get; set; } = string.Empty;

            /// <summary>The list of the screen's that its troops stand in, where they are counted.</summary>
            public string Troops { get; set; } = string.Empty;

            /// <summary>How many of a troop are ready.</summary>
            public string Ready { get; set; } = string.Empty;

            /// <summary>What one of a troop costs, a number with a picture beside it.</summary>
            public string Cost { get; set; } = string.Empty;

            /// <summary>The game's word for that picture.</summary>
            public GameText Picture { get; set; } = PictureWords.Denars;
        }
    }
}
