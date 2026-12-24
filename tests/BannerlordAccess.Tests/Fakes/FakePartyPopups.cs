using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// What the party screen's two popups have in common, in the order in which the game does it
    /// (PartyTroopManagerVM and PartyVM, read from the game's code, v1.5.7). It tells that a popup
    /// is open before that one has filled its list, and that it is shut before the screen has
    /// counted anew and lowered its own flag.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyTroopManagerPopUp.PartyTroopManagerVM")]
    internal abstract class FakePartyPopup
    {
        [OnlyInTheFake]
        private readonly List<(FakePartyRow Row, List<FakePartyRow> List, int Number, int ToUpgrade, int ToRecruit)> _saved =
            new List<(FakePartyRow Row, List<FakePartyRow> List, int Number, int ToUpgrade, int ToRecruit)>();

        private bool _isOpen;

        protected FakePartyPopup(FakePartyScreen party, string title)
        {
            Party = party;
            TitleText = title;
        }

        public string TitleText { get; }

        /// <summary>The tooltip over the button on the screen that opens the popup.</summary>
        public FakeHint OpenButtonHint { get; } = new FakeHint();

        public List<FakePartyPopupItem> Troops { get; protected set; } = new List<FakePartyPopupItem>();

        public bool IsOpen
        {
            get => _isOpen;
            private set
            {
                if (value != _isOpen)
                {
                    _isOpen = value;
                    Party.Reports?.Invoke(nameof(IsOpen));
                }
            }
        }

        /// <summary>What the changes since the opening cost, each a number and a picture; empty while there are none.</summary>
        public string GoldChangeText { get; set; } = string.Empty;

        public string HorseChangeText { get; set; } = string.Empty;

        public string MoraleChangeText { get; set; } = string.Empty;

        public FakeBasicTooltip UsedHorsesHint { get; set; } = new FakeBasicTooltip();

        /// <summary>The game's question whether to cancel the changes is up.</summary>
        [OnlyInTheFake]
        public bool AsksWhetherToCancel { get; private set; }

        [OnlyInTheFake]
        protected FakePartyScreen Party { get; }

        [OnlyInTheFake]
        protected bool HasMadeChanges { get; set; }

        public virtual void OpenPopUp()
        {
            _saved.Clear();
            _saved.AddRange(new[] { Party.MainPartyTroops, Party.MainPartyPrisoners }.SelectMany(
                list => list.Select(row => (row, list, row.Number, row.NumOfReadyToUpgradeTroops, row.NumOfRecruitablePrisoners))));
            HasMadeChanges = false;
            IsOpen = true;
        }

        /// <summary>The game's Enter: the changes hold.</summary>
        public void ExecuteDone()
        {
            IsOpen = false;
            Party.APopUpClosed(isCancelled: false);
        }

        /// <summary>The game's Escape: it asks first, where there is something to lose.</summary>
        public void ExecuteCancel()
        {
            if (HasMadeChanges)
            {
                AsksWhetherToCancel = true;
                return;
            }

            ConfirmCancel();
        }

        /// <summary>The player answers the question with yes: everything since the opening is put back, and the popup closes.</summary>
        [OnlyInTheFake]
        public void SayYes()
        {
            AsksWhetherToCancel = false;
            ConfirmCancel();
        }

        private void ConfirmCancel()
        {
            Party.MainPartyTroops.Clear();
            Party.MainPartyPrisoners.Clear();
            foreach ((FakePartyRow row, List<FakePartyRow> list, int number, int toUpgrade, int toRecruit) in _saved)
            {
                row.Number = number;
                row.NumOfReadyToUpgradeTroops = toUpgrade;
                row.NumOfRecruitablePrisoners = toRecruit;
                row.IsTroopRecruitable = toRecruit > 0;
                list.Add(row);
            }

            IsOpen = false;
            Party.APopUpClosed(isCancelled: true);
        }
    }

    /// <summary>
    /// The popup of those who are ready to be upgraded: first those who can go now, then those for
    /// whom the gold, a horse or a perk is missing (PartyUpgradeTroopVM, read from the game's code,
    /// v1.5.7). A troop leaves it when nobody of it is ready any more, and moves behind the others
    /// when nobody of it can go any more.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyTroopManagerPopUp.PartyUpgradeTroopVM")]
    internal sealed class FakeUpgradePopup : FakePartyPopup
    {
        public FakeUpgradePopup(FakePartyScreen party)
            : base(party, "Upgrade Troops")
        {
        }

        public override void OpenPopUp()
        {
            base.OpenPopUp();
            Troops = Party.MainPartyTroops
                .Where(row => row.NumOfReadyToUpgradeTroops > 0)
                .OrderBy(row => row.NumOfUpgradeableTroops > 0 ? 0 : 1)
                .Select(row => new FakePartyPopupItem(row))
                .ToList();
        }

        public void OnTroopUpgraded()
        {
            if (IsOpen)
            {
                HasMadeChanges = true;
                Troops.RemoveAll(item => item.PartyCharacter.NumOfReadyToUpgradeTroops <= 0 || !Party.MainPartyTroops.Contains(item.PartyCharacter));
                Troops = Troops.OrderBy(item => item.PartyCharacter.NumOfUpgradeableTroops > 0 ? 0 : 1).ToList();
            }
        }
    }

    /// <summary>The popup of the prisoners who can be recruited now, with a button for all of them (PartyRecruitTroopVM, read from the game's code, v1.5.7).</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyTroopManagerPopUp.PartyRecruitTroopVM")]
    internal sealed class FakeRecruitPopup : FakePartyPopup
    {
        public FakeRecruitPopup(FakePartyScreen party)
            : base(party, "Recruit Prisoners")
        {
        }

        public string RecruitAllText => "Recruit All";

        public override void OpenPopUp()
        {
            base.OpenPopUp();
            Troops = Party.MainPartyPrisoners.Where(row => row.IsTroopRecruitable).Select(row => new FakePartyPopupItem(row)).ToList();
        }

        public void OnTroopRecruited(FakePartyRow row)
        {
            if (IsOpen)
            {
                HasMadeChanges = true;
                Troops.RemoveAll(item => item.PartyCharacter == row && !row.IsTroopRecruitable);
            }
        }

        /// <summary>As the game's: from the last one to the first, and all of each that are ready.</summary>
        public void ExecuteRecruitAll()
        {
            for (int place = Troops.Count - 1; place >= 0; place--)
            {
                Troops[place].PartyCharacter.RecruitAll();
            }
        }
    }

    /// <summary>One troop in either popup: a frame around the screen's own row of it.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyTroopManagerPopUp.PartyTroopManagerItemVM")]
    internal sealed class FakePartyPopupItem
    {
        public FakePartyPopupItem(FakePartyRow row)
        {
            PartyCharacter = row;
        }

        public FakePartyRow PartyCharacter { get; }
    }

    /// <summary>
    /// The pictures under the button of an upgrade: a horse that it uses up, and a perk that a
    /// bandit's needs, red while it is missing (UpgradeRequirementsVM, read from the game's code, v1.5.7).
    /// The names stand in private fields alone.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Party.UpgradeRequirementsVM")]
    internal sealed class FakeUpgradeRequirements
    {
#pragma warning disable IDE0052 // read via the reflection field fallback, like the game's private fields
        private FakeItemCategory? _category;
        private FakePerk? _perk;
#pragma warning restore IDE0052

        public bool HasItemRequirement => _category != null;

        public bool IsItemRequirementMet { get; private set; } = true;

        public bool HasPerkRequirement => _perk != null;

        public bool IsPerkRequirementMet { get; private set; } = true;

        [OnlyInTheFake]
        public void Horse(string name, bool isThere)
        {
            _category = new FakeItemCategory(name);
            IsItemRequirementMet = isThere;
        }

        [OnlyInTheFake]
        public void Perk(string name, bool isThere)
        {
            _perk = new FakePerk(name);
            IsPerkRequirementMet = isThere;
        }
    }

    /// <summary>A kind of item: the game gives its name through a method alone.</summary>
    [StandsFor("TaleWorlds.Core.ItemCategory")]
    internal sealed class FakeItemCategory
    {
        [OnlyInTheFake]
        private readonly string _name;

        public FakeItemCategory(string name)
        {
            _name = name;
        }

        public FakeTextObject GetName() => new FakeTextObject(_name);
    }

    [StandsFor("TaleWorlds.CampaignSystem.CharacterDevelopment.PerkObject")]
    internal sealed class FakePerk
    {
        public FakePerk(string name)
        {
            Name = new FakeTextObject(name);
        }

        public FakeTextObject Name { get; }
    }
}
