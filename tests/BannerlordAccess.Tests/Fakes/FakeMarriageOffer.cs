using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// An offer of marriage as the game's window keeps it (MarriageOfferPopupVM and its prefab,
    /// read from the game's code, v1.5.7): one of the player's clan and the one who is offered,
    /// the names that stand between the two, what the marriage would bring, and the two buttons.
    /// </summary>
    [StandsFor(MarriageTypes.Popup + "MarriageOfferPopupVM")]
    internal sealed class FakeMarriageOffer
    {
        /// <param name="ofYourClan">The one of the player's clan.</param>
        /// <param name="offered">The one of the other clan.</param>
        public FakeMarriageOffer(FakeOfferedPerson ofYourClan, FakeOfferedPerson offered)
        {
            OffereeClanMember = ofYourClan;
            OffererClanMember = offered;
        }

        public string TitleText { get; set; } = "Marriage offer from dey Meroc";

        public string ClanText { get; set; } = "Clan";

        public string AgeText { get; set; } = "Age";

        public string OccupationText { get; set; } = "Occupation";

        public string RelationText { get; set; } = "Relation";

        public string ConsequencesText { get; set; } = "Consequences";

        /// <summary>As the game writes them: each behind a dash, a gain in the markup of its color.</summary>
        public List<FakeConsequence> ConsequencesList { get; } = new List<FakeConsequence>
        {
            new FakeConsequence("- Ira will join Banu Qild"),
            new FakeConsequence("- You will gain <a style=\"IncreaseStyle\" ><b>+10</b></a> relation with dey Meroc"),
        };

        public string ButtonOkLabel { get; set; } = "Accept";

        public string ButtonCancelLabel { get; set; } = "Decline";

        public FakeOfferedPerson OffereeClanMember { get; }

        public FakeOfferedPerson OffererClanMember { get; }

        /// <summary>What was answered, in order. Neither answer can be taken back in the game.</summary>
        [OnlyInTheFake]
        public List<string> Answers { get; } = new List<string>();

        /// <summary>What the game does within either press: it takes the window away.</summary>
        [OnlyInTheFake]
        public Action? Closes { get; set; }

        public void ExecuteAcceptOffer()
        {
            Answers.Add("accepted");
            Closes?.Invoke();
        }

        public void ExecuteDeclineOffer()
        {
            Answers.Add("declined");
            Closes?.Invoke();
        }
    }

    /// <summary>The namespace of the window's view models. The choice of an heir borrows one of them.</summary>
    internal static class MarriageTypes
    {
        public const string Popup = "TaleWorlds.CampaignSystem.ViewModelCollection.Map.MarriageOfferPopup.";
    }

    /// <summary>One of the two people (MarriageOfferPopupHeroVM, read from the game's code, v1.5.7).</summary>
    [StandsFor(MarriageTypes.Popup + "MarriageOfferPopupHeroVM")]
    internal sealed class FakeOfferedPerson
    {
        public FakeOfferedPerson(string name, string clan, int age, int relation)
        {
            Hero = new FakeHeroOfAClan(name, clan);
            EncyclopediaLinkWithName = $"<a style=\"Link.Hero\" href=\"event:{Hero.EncyclopediaLink}\"><b>{name}</b></a>";
            AgeString = age.ToString();
            ClanName = clan;
            Relation = relation;
        }

        public FakeHeroOfAClan Hero { get; }

        /// <summary>The name with the markup of the link behind it.</summary>
        public string EncyclopediaLinkWithName { get; }

        public string AgeString { get; }

        public string OccupationString { get; set; } = "Lord";

        /// <summary>A bare number. The screen writes a plus before one above nought.</summary>
        public int Relation { get; }

        public string ClanName { get; }

        public List<FakeEncyclopediaTrait> Traits { get; } = new List<FakeEncyclopediaTrait>();

        public List<FakeAttributeWithSkills> Attributes { get; } = new List<FakeAttributeWithSkills>();

        public List<FakeEncyclopediaSkill> OtherSkills { get; } = new List<FakeEncyclopediaSkill>();

        /// <summary>The screen hides the other skills while this is down.</summary>
        public bool HasOtherSkills { get; set; }
    }

    /// <summary>
    /// An attribute with its number, one text of the game's, over the pictures of its skills
    /// (MarriageOfferPopupHeroAttributeVM, read from the game's code, v1.5.7). No hint belongs to it.
    /// </summary>
    [StandsFor(MarriageTypes.Popup + "MarriageOfferPopupHeroAttributeVM")]
    internal sealed class FakeAttributeWithSkills
    {
        public FakeAttributeWithSkills(string text, params FakeEncyclopediaSkill[] skills)
        {
            AttributeText = text;
            AttributeSkills = skills.ToList();
        }

        public string AttributeText { get; }

        public List<FakeEncyclopediaSkill> AttributeSkills { get; }
    }

    /// <summary>One line of a list of lines.</summary>
    [StandsFor("TaleWorlds.Core.ViewModelCollection.Generic.BindingListStringItem")]
    internal sealed class FakeConsequence
    {
        public FakeConsequence(string item)
        {
            Item = item;
        }

        public string Item { get; }
    }

    /// <summary>The hero behind a person on a screen: the links to the hero's page and to the clan's.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.Hero")]
    internal sealed class FakeHeroOfAClan
    {
        private readonly string _name;

        public FakeHeroOfAClan(string name, string clan)
        {
            _name = name;
            EncyclopediaLink = "Page of " + name;
            Clan = new FakeClanWithAPage(clan);
        }

        public string EncyclopediaLink { get; }

        public FakeClanWithAPage Clan { get; }

        /// <summary>By the name, as the tests' tooltips say it.</summary>
        public override string ToString() => _name;
    }

    /// <summary>The hero's clan, for its page alone.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.Clan")]
    internal sealed class FakeClanWithAPage
    {
        public FakeClanWithAPage(string name)
        {
            EncyclopediaLink = "Page of " + name;
        }

        public string EncyclopediaLink { get; }
    }
}
