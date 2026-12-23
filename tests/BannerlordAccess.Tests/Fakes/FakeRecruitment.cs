using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The recruiting screen as the game keeps it (RecruitmentVM and its parts, read from the
    /// game's code, v1.5.7): the notables with their volunteers, those chosen, and the numbers.
    /// Shared by the tests of its list and of the root, which hands it a troop's popup.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Recruitment.RecruitmentVM")]
    internal sealed class FakeRecruitment
    {
        public List<FakeNotable> VolunteerList { get; } = new List<FakeNotable>();

        /// <summary>The troops chosen so far, which the screen shows in a column of their own.</summary>
        public List<FakeVolunteer> TroopsInCart { get; } = new List<FakeVolunteer>();

        public int TotalWealth { get; set; } = 100;

        /// <summary>Whether your gold pays for the chosen ones.</summary>
        public bool IsDoneEnabled { get; set; } = true;

        public string DoneText => "Done";

        public FakeHint DoneHint { get; } = new FakeHint();

        public string TotalCostText => $"{TroopsInCart.Sum(volunteer => volunteer.Cost)}";

        public FakeHint TotalCostHint { get; } = new FakeHint("Total Cost");

        public string PartyCapacityText => $"{47 + TroopsInCart.Count} / 60";

        /// <summary>The wages of the party, and behind them what the chosen ones add.</summary>
        public string PartyWageText => TroopsInCart.Count == 0 ? "120" : $"120 (+{2 * TroopsInCart.Count})";

        public string PartySpeedText => "4.9";

        /// <summary>What the mouse shows over the speed: what it is made of (CampaignUIHelper.GetPartySpeedTooltip, v1.5.7).</summary>
        public FakeBasicTooltip PartySpeedHint { get; } = new FakeBasicTooltip(() => new List<object>
        {
            new FakeTooltipRow("Party Speed", string.Empty, title: true),
            new FakeTooltipRow("Base", "+5"),
            new FakeTooltipRow("Overburdened", "-0.1"),
            new FakeTooltipRow("Total", "+4.9"),
        });

        public bool CanRecruitAll => Ready > 0;

        public string RecruitAllText => $"Recruit All ({Ready})";

        [OnlyInTheFake]
        private int Ready => VolunteerList.SelectMany(notable => notable.Troops).Count(volunteer => volunteer.CanBeRecruited);

        public void ExecuteRecruitAll()
        {
            foreach (FakeVolunteer volunteer in VolunteerList.SelectMany(notable => notable.Troops).ToList())
            {
                volunteer.ExecuteRecruit();
            }
        }
    }

    /// <summary>One notable with the volunteers who stand with them.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Recruitment.RecruitVolunteerVM")]
    internal sealed class FakeNotable
    {
        public FakeNotable(FakeRecruitment screen, string name, params string[] volunteers)
        {
            Owner = new FakeNotablesCard(name);
            foreach (string volunteer in volunteers)
            {
                Troops.Add(new FakeVolunteer(screen, this, volunteer, Troops.Count));
            }
        }

        public FakeNotablesCard Owner { get; }

        public List<FakeVolunteer> Troops { get; } = new List<FakeVolunteer>();
    }

    /// <summary>
    /// The notable's portrait with the name under it. The game keeps their trade too, shows it
    /// nowhere on this screen, and has none for a headman or an artisan (round 149).
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Recruitment.RecruitVolunteerOwnerVM")]
    internal sealed class FakeNotablesCard
    {
        public FakeNotablesCard(string name)
        {
            NameText = name;
        }

        public string NameText { get; }

        public string? TitleText => null;
    }

    /// <summary>
    /// A volunteer's card. The game takes a chosen one out of its place, leaves an empty
    /// card there, and puts the card itself among the chosen troops; given back, it stands
    /// in its old place again (RecruitVolunteerVM and RecruitmentVM, read from the game's
    /// code, v1.5.7).
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Recruitment.RecruitVolunteerTroopVM")]
    internal sealed class FakeVolunteer
    {
        [OnlyInTheFake]
        private readonly FakeRecruitment _screen;

        [OnlyInTheFake]
        private readonly FakeNotable _notable;

        // What the notable thinks of the player, and what it takes for this volunteer. The game
        // keeps both to itself, for the popup.
#pragma warning disable CS0414 // read by name, as the mod does
        private int _currentRelation = 12;
        private int _requiredRelation = 5;
#pragma warning restore CS0414

        public FakeVolunteer(FakeRecruitment screen, FakeNotable notable, string? name, int index)
        {
            _screen = screen;
            _notable = notable;
            NameText = name;
            Character = name == null ? null : new FakeCharacter(name);
            Index = index;
            IsTroopEmpty = name == null;
            CanBeRecruited = name != null;
        }

        [OnlyInTheFake]
        public int Index { get; }

        public string? NameText { get; }

        public FakeCharacter? Character { get; }

        /// <summary>The picture of the kind of troop in the card's corner.</summary>
        public FakeStringItemWithHint TypeIconData { get; } = new FakeStringItemWithHint("icon_troop_type_infantry", "Infantry");

        public string Level => "Level: 6";

        public int Cost => 20;

        public bool IsTroopEmpty { get; }

        public bool CanBeRecruited { get; private set; }

        public bool IsInCart { get; private set; }

        public bool PlayerHasEnoughRelation { get; private set; } = true;

        /// <summary>The notable likes you too little to let this one go: there is a relation of 5, and it takes 20.</summary>
        [OnlyInTheFake]
        public void Refuse()
        {
            PlayerHasEnoughRelation = false;
            CanBeRecruited = false;
            _currentRelation = 5;
            _requiredRelation = 20;
        }

        public void ExecuteRecruit()
        {
            if (CanBeRecruited)
            {
                _notable.Troops[Index] = new FakeVolunteer(_screen, _notable, null, Index);
                CanBeRecruited = false;
                IsInCart = true;
                _screen.TroopsInCart.Add(this);
            }
        }

        public void ExecuteRemoveFromCart()
        {
            _notable.Troops[Index] = this;
            CanBeRecruited = true;
            IsInCart = false;
            _screen.TroopsInCart.Remove(this);
        }
    }
}
