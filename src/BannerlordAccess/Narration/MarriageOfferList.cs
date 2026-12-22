using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// An offer of marriage as a list (round 160): the one of the player's clan with every row, then
    /// the one who is offered, which is the owner's choice; then what the marriage brings, and the
    /// two buttons as they stand, "Decline" on the left and "Accept" on the right
    /// (MarriageOfferPopupVM and its prefab, read from the game's code, v1.5.7). The window has the
    /// two people side by side, and the names of four facts once between them: each fact is a row
    /// under its person here. Nothing read is kept.
    ///
    /// Neither answer can be taken back. The notice of the offer has gone by the time the window is
    /// up, and so has the offer once it was declined. So the two buttons answer, and no other row.
    /// </summary>
    internal sealed class MarriageOfferList : PersonRows
    {
        private const string OfYourClan = "OffereeClanMember";

        private const string Offered = "OffererClanMember";

        private readonly object _offer;

        public MarriageOfferList(object offer, LogService log)
            : base(log)
        {
            _offer = offer;
        }

        public List<PanelRow> BuildRows()
        {
            var rows = new List<PanelRow>();
            AddPerson(rows, OfYourClan);
            AddPerson(rows, Offered);
            rows.Add(Fact(() => Text(_offer, "ConsequencesText")).Marked(RowMarks.Heading));
            rows.AddRange(List(_offer, "ConsequencesList").ConvertAll(consequence => Fact(() => WhatItBrings(consequence))));
            rows.Add(Button("ButtonCancelLabel", "ExecuteDeclineOffer", "Offer declined.").Marked(RowMarks.SectionStart));
            rows.Add(Button("ButtonOkLabel", "ExecuteAcceptOffer", "Offer accepted."));
            return rows;
        }

        /// <summary>The two at a glance, as they stand side by side: "Aldric, Age: 23. Ira, Age: 19. Consequences: Ira will join Banu Qild."</summary>
        public string Summary() => Said(
            AtAGlance(OfYourClan),
            AtAGlance(Offered),
            LabelValue.Join(Text(_offer, "ConsequencesText"), Said(List(_offer, "ConsequencesList").Select(WhatItBrings).ToArray())));

        private string AtAGlance(string person) => Listed(Text(_offer, person + ".EncyclopediaLinkWithName"), FactOf(person, "AgeText", "AgeString"));

        private void AddPerson(List<PanelRow> rows, string person)
        {
            rows.Add(Fact(() => Text(_offer, person + ".EncyclopediaLinkWithName"), page: () => Text(_offer, person + ".Hero.EncyclopediaLink"))
                .Marked(RowMarks.Heading));
            rows.Add(Fact(() => FactOf(person, "ClanText", "ClanName"), page: () => Text(_offer, person + ".Hero.Clan.EncyclopediaLink")));
            rows.Add(Fact(() => FactOf(person, "AgeText", "AgeString")));
            rows.Add(Fact(() => FactOf(person, "OccupationText", "OccupationString")));
            rows.Add(Fact(() => LabelValue.Join(Text(_offer, "RelationText"), WithItsSign(Number(_offer, person + ".Relation")))));
            AddTraitsAndSkills(rows, Read(_offer, person));
        }

        /// <summary>One of the names between the two, with the value of the one: "Age: 23".</summary>
        private string FactOf(string person, string name, string value) =>
            LabelValue.Join(Text(_offer, name), Text(_offer, $"{person}.{value}"));

        /// <summary>The screen writes a plus before a relation above nought (RelationTextWidget, read from the game's code, v1.5.7).</summary>
        private static string WithItsSign(int relation) => relation > 0 ? $"+{relation}" : $"{relation}";

        /// <summary>The game sets each consequence behind a dash.</summary>
        private string WhatItBrings(object consequence) => Sentences.WithoutTheListsDash(Text(consequence, "Item"));

        /// <summary>
        /// One of the two buttons. The game takes the window away while the press runs, and says
        /// nothing of the answer: so the row does.
        /// </summary>
        private PanelRow Button(string label, string press, string outcome) => new PanelRow(
            () => Text(_offer, label),
            item: Details(() => null),
            activateForResult: () => Run(_offer, press) ? outcome : QuestionWords.DidNotWork);
    }
}
