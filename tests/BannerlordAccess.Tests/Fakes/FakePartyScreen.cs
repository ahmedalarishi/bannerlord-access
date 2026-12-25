using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The party screen as the game keeps it (PartyVM and its parts, read from the game's code,
    /// v1.5.7): four lists, what moves, upgrades and recruits between them, and the one card
    /// that a hero's buttons act on. Shared by the tests of the list and of a hero's card.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyVM")]
    internal sealed class FakePartyScreen
    {
        private FakePartyRow? _currentCharacter;

        /// <param name="logic">
        /// What the game keeps of a party screen while a talk covers it. It makes the screen anew over
        /// the same one after the talk (GauntletPartyScreen.OnReady, read from the game's code, v1.5.7).
        /// Left out, the screen was opened for the first time.
        /// </param>
        public FakePartyScreen(FakePartyLogic? logic = null)
        {
            PartyScreenLogic = logic ?? new FakePartyLogic();
            UpgradePopUp = new FakeUpgradePopup(this);
            RecruitPopUp = new FakeRecruitPopup(this);
            CountAnew();
        }

        public FakePartyLogic PartyScreenLogic { get; }

        /// <summary>The game tells of a change on the screen, or on one of its two popups.</summary>
        [OnlyInTheFake]
        public Action<string>? Reports { get; set; }

        /// <summary>
        /// What the screen writes over the other side: the party's name, or else what the
        /// opener calls it, or else "Dismiss" (PartyVM.InitializeStaticInformation, read
        /// from the game's code, v1.5.7).
        /// </summary>
        public string OtherPartyNameLbl { get; set; } = "Dismiss";

        public string TroopsLabel { get; set; } = "Troops";

        public string PrisonersLabel { get; set; } = "Prisoners";

        /// <summary>Whether the screen shows the lists of troops now: not where only prisoners are handled.</summary>
        public bool AreMembersRelevantOnCurrentMode { get; set; } = true;

        /// <summary>Whether the screen shows the lists of prisoners now: not where only troops are handled.</summary>
        public bool ArePrisonersRelevantOnCurrentMode { get; set; } = true;

        public List<FakePartyRow> OtherPartyTroops { get; } = new List<FakePartyRow>();

        public List<FakePartyRow> OtherPartyPrisoners { get; } = new List<FakePartyRow>();

        public List<FakePartyRow> MainPartyTroops { get; } = new List<FakePartyRow>();

        public List<FakePartyRow> MainPartyPrisoners { get; } = new List<FakePartyRow>();

        /// <summary>Over each list's heading, what its limit is made of; none where no party owns the side (PartyVM.UpdateLabelHints, v1.5.7).</summary>
        public FakeBasicTooltip? OtherPartyTroopSizeLimitHint { get; set; }

        public FakeBasicTooltip? OtherPartyPrisonerSizeLimitHint { get; set; }

        public FakeBasicTooltip? MainPartyTroopSizeLimitHint { get; set; }

        public FakeBasicTooltip? MainPartyPrisonerSizeLimitHint { get; set; }

        public bool IsDoneDisabled { get; set; }

        public string DoneLbl => "Done";

        public FakeHint DoneHint { get; } = new FakeHint();

        // ---- the two popups, and the buttons over your side that open them ----

        public FakeUpgradePopup UpgradePopUp { get; }

        public FakeRecruitPopup RecruitPopUp { get; }

        public int UpgradableTroopCount { get; private set; }

        public int RecruitableTroopCount { get; private set; }

        public bool IsUpgradePopUpDisabled { get; private set; }

        public bool IsRecruitPopUpDisabled { get; private set; }

        public bool IsAnyPopUpOpen { get; private set; }

        public void ExecuteOpenUpgradePopUp() => Open(UpgradePopUp);

        public void ExecuteOpenRecruitPopUp() => Open(RecruitPopUp);

        private void Open(FakePartyPopup popup)
        {
            IsAnyPopUpOpen = true;
            Reports?.Invoke(nameof(IsAnyPopUpOpen));
            popup.OpenPopUp();
        }

        /// <summary>As the game's: after a cancel nothing is counted, since the old numbers are right again.</summary>
        [OnlyInTheFake]
        public void APopUpClosed(bool isCancelled)
        {
            if (!isCancelled)
            {
                CountAnew();
            }

            IsAnyPopUpOpen = false;
            Reports?.Invoke(nameof(IsAnyPopUpOpen));
        }

        /// <summary>
        /// As the game counts who can go, at the opening of the screen and after each change, and
        /// never while a popup is open (PartyVM.UpdateTroopManagerPopUpCounts, read from the game's
        /// code, v1.5.7). A test that fills the lists by hand calls it when it is done.
        /// </summary>
        [OnlyInTheFake]
        public void CountAnew()
        {
            if (UpgradePopUp.IsOpen || RecruitPopUp.IsOpen)
            {
                return;
            }

            UpgradableTroopCount = MainPartyTroops.Sum(row => row.NumOfUpgradeableTroops);
            RecruitableTroopCount = MainPartyPrisoners.Sum(row => row.NumOfRecruitablePrisoners);
            IsUpgradePopUpDisabled = !AreMembersRelevantOnCurrentMode || UpgradableTroopCount == 0;
            IsRecruitPopUpDisabled = !ArePrisonersRelevantOnCurrentMode || RecruitableTroopCount == 0;
            UpgradePopUp.OpenButtonHint.HintText =
                !AreMembersRelevantOnCurrentMode ? "Troops are not upgradable in this screen."
                : IsUpgradePopUpDisabled ? "You don't have any upgradable troops."
                : "Some of your troops are ready to upgrade.";
            RecruitPopUp.OpenButtonHint.HintText =
                !ArePrisonersRelevantOnCurrentMode ? "Prisoners are not recruitable in this screen."
                : IsRecruitPopUpDisabled ? "You don't have any recruitable prisoners."
                : "Some of your prisoners are recruitable.";
        }

        // ---- what the screen shows beside its lists ----

        /// <summary>What the changes do to the party's morale, a sentence of the game's with a picture for the word; empty while they do nothing.</summary>
        public string MoraleChangeText { get; set; } = string.Empty;

        public string GoldChangeText { get; set; } = string.Empty;

        public string HorseChangeText { get; set; } = string.Empty;

        /// <summary>Which horses the upgrades use, over the line that counts them.</summary>
        public FakeBasicTooltip UsedHorsesHint { get; set; } = new FakeBasicTooltip();

        public string InfluenceChangeText { get; set; } = string.Empty;

        /// <summary>The bar of a mission that wants troops; an alley of yours has it too.</summary>
        public bool ShowQuestProgress { get; set; }

        public int QuestProgressCurrentCount { get; set; }

        public int QuestProgressRequiredCount { get; set; }

        public FakePartyComposition OtherPartyComposition { get; } = new FakePartyComposition();

        public FakePartyComposition MainPartyComposition { get; } = new FakePartyComposition();

        /// <summary>How many go at one press: the game takes five while Shift is held, and all of them while Ctrl is.</summary>
        [OnlyInTheFake]
        public int AtOnce { get; set; } = 1;

        /// <summary>Some of a troop are upgraded. The popup hears of it, and then the screen counts (PartyVM.Update, v1.5.7).</summary>
        [OnlyInTheFake]
        public void Upgrade(FakePartyRow row)
        {
            row.NumOfReadyToUpgradeTroops -= TakeOut(row, Math.Min(AtOnce, row.NumOfReadyToUpgradeTroops));
            UpgradePopUp.OnTroopUpgraded();
            CountAnew();
        }

        /// <summary>Some of your prisoners are recruited, or all of a troop that are ready, whatever key is held.</summary>
        [OnlyInTheFake]
        public void Recruit(FakePartyRow row, bool all)
        {
            row.NumOfRecruitablePrisoners -= TakeOut(row, Math.Min(all ? int.MaxValue : AtOnce, row.NumOfRecruitablePrisoners));
            row.IsTroopRecruitable = row.NumOfRecruitablePrisoners > 0;
            RecruitPopUp.OnTroopRecruited(row);
            CountAnew();
        }

        /// <summary>
        /// As the game takes some out of a troop: the row has fewer then, and the last ones take
        /// it out of its list, with its old number still on it (PartyVM.UpgradeTroop and
        /// RecruitTroop, read from the game's code, v1.5.7). What they become is left out here.
        /// </summary>
        private int TakeOut(FakePartyRow row, int going)
        {
            if (going < row.Number)
            {
                row.Number -= going;
            }
            else
            {
                MainPartyTroops.Remove(row);
                MainPartyPrisoners.Remove(row);
            }

            return going;
        }

        /// <summary>
        /// As the game moves some of a troop: the other side's row gets as many more, or a new
        /// row opens at the end of that list, and a row left with none goes at once (TransferTroop
        /// and ExecuteRemoveZeroCounts of PartyVM, read from the game's code, v1.5.7).
        /// </summary>
        [OnlyInTheFake]
        public void Move(FakePartyRow row) => Move(row, AtOnce);

        private void Move(FakePartyRow row, int most)
        {
            (List<FakePartyRow> from, List<FakePartyRow> to) = new[]
            {
                (OtherPartyTroops, MainPartyTroops),
                (MainPartyTroops, OtherPartyTroops),
                (OtherPartyPrisoners, MainPartyPrisoners),
                (MainPartyPrisoners, OtherPartyPrisoners),
            }.Single(way => way.Item1.Contains(row));
            FakePartyRow? there = to.Find(other => other.StringId == row.StringId);
            if (there == null)
            {
                there = new FakePartyRow(row.Name, 0) { Screen = this };
                to.Add(there);
            }

            int going = Math.Min(most, row.Number);
            there.Number += going;
            row.Number -= going;
            from.RemoveAll(left => left.Number == 0);
        }

        // The screen's four buttons that move everybody, and Q, E, A and D.
        public void ExecuteTransferAllOtherTroops() =>
            MoveAll(OtherPartyTroops, MainPartyTroops, PartyScreenLogic.RightPartyMembersSizeLimit);

        public void ExecuteTransferAllMainTroops() =>
            MoveAll(MainPartyTroops, OtherPartyTroops, PartyScreenLogic.LeftPartyMembersSizeLimit);

        public void ExecuteTransferAllOtherPrisoners() =>
            MoveAll(OtherPartyPrisoners, MainPartyPrisoners, PartyScreenLogic.RightPartyPrisonersSizeLimit);

        public void ExecuteTransferAllMainPrisoners() =>
            MoveAll(MainPartyPrisoners, OtherPartyPrisoners, PartyScreenLogic.LeftPartyPrisonersSizeLimit);

        /// <summary>
        /// As the game moves everybody: those that may go and are not locked, as many as the
        /// other side has room for, and all of them where it has no room left or no limit
        /// (PartyScreenLogic.TransferAllTroops, read from the game's code, v1.5.7).
        /// </summary>
        private void MoveAll(List<FakePartyRow> from, List<FakePartyRow> to, int limit)
        {
            int room = limit - to.Sum(row => row.Number);
            if (room <= 0)
            {
                room = from.Sum(row => row.Number);
            }

            foreach (FakePartyRow row in from.Where(row => row.IsTroopTransferrable && !row.IsLocked).ToList())
            {
                int going = Math.Min(room, row.Number);
                Move(row, going);
                room -= going;
            }
        }

        // ---- a hero's card ----

        /// <summary>What the game calls its Talk button. No part of the screen shows the word but the button's tooltip.</summary>
        public string TalkLbl { get; set; } = "Talk";

        /// <summary>
        /// Whose card was clicked last. Both buttons of a hero's card act on this one, whichever
        /// row they stand on. The game looks anew whether you may talk to them as it changes
        /// (its setter and RefreshCurrentCharacterInformation, read from the game's code, v1.5.7).
        /// </summary>
        public FakePartyRow? CurrentCharacter
        {
            get => _currentCharacter;
            set
            {
                if (value != null && _currentCharacter != value)
                {
                    _currentCharacter = value;
                    value.UpdateTalkable();
                }
            }
        }

        /// <summary>A click on a card: it opens, and the open one closes. Either way it is the current one.</summary>
        public void ExecuteSelectCharacterTuple(FakePartyRow troop)
        {
            bool closes = troop.IsSelected;
            foreach (FakePartyRow row in OtherPartyTroops.Concat(OtherPartyPrisoners).Concat(MainPartyTroops).Concat(MainPartyPrisoners))
            {
                row.IsSelected = !closes && row == troop;
            }

            CurrentCharacter = troop;
        }

        /// <summary>
        /// False where a click on one of these cards goes to another screen: the game keeps one
        /// answer to it for all of them, and the party screen made last has it
        /// (PartyCharacterVM.SetSelected, read from the game's code, v1.5.7).
        /// </summary>
        [OnlyInTheFake]
        public bool AnswersItsCards { get; set; } = true;

        /// <summary>Whom the game opened a talk with, in order.</summary>
        [OnlyInTheFake]
        public List<FakePartyRow> TalkedTo { get; } = new List<FakePartyRow>();

        /// <summary>The game breaks a talk off with an error.</summary>
        [OnlyInTheFake]
        public bool TalksFail { get; set; }

        /// <summary>As the game's: the talk is with the current one, and nobody asks here whether the button was grey.</summary>
        public void ExecuteTalk()
        {
            if (TalksFail)
            {
                throw new InvalidOperationException("The talk could not be opened.");
            }

            TalkedTo.Add(CurrentCharacter!);
        }

        /// <summary>Whom the question before an execution names, while it is up.</summary>
        [OnlyInTheFake]
        public FakePartyRow? AskedAbout { get; set; }

        /// <summary>Who was executed, in order.</summary>
        [OnlyInTheFake]
        public List<FakePartyRow> Executed { get; } = new List<FakePartyRow>();

        /// <summary>The player says "Execute Him": the question goes, and the deed follows.</summary>
        [OnlyInTheFake]
        public void AnswerTheQuestionWithYes()
        {
            AskedAbout = null;
            ExecuteExecution();
        }

        /// <summary>
        /// As the game's: whoever is the current one is executed, whomever the question named.
        /// Their row leaves the list, and the first prisoner left is the current one then
        /// (PartyVM.ExecuteExecution and ExecuteTroop, read from the game's code, v1.5.7).
        /// </summary>
        public void ExecuteExecution()
        {
            FakePartyRow current = CurrentCharacter!;
            if (current.IsExecutable)
            {
                Executed.Add(current);
                MainPartyPrisoners.Remove(current);
                CurrentCharacter = MainPartyPrisoners.FirstOrDefault() ?? MainPartyTroops.FirstOrDefault();
            }
        }

        /// <summary>
        /// Prisoners of yours, some of them ready to be recruited. The flags are the game's: every
        /// stack of prisoners is a "recruitable" one, whoever holds it, and those on your side are
        /// "of the player" (PartyCharacterVM's constructor and UpdateRecruitable, read from the
        /// game's code, v1.5.7).
        /// </summary>
        [OnlyInTheFake]
        public FakePartyRow AddPrisoners(string name, int number, int ready = 0) =>
            AddPrisoners(MainPartyPrisoners, name, number, ready, areYours: true);

        /// <summary>
        /// Prisoners on the other side. The game counts on their row, too, how many of yours of
        /// the same troop are ready (PartyScreenLogic.GetTroopRecruitableAmount), and lets nobody
        /// recruit them there (IsPrisonerRecruitable).
        /// </summary>
        [OnlyInTheFake]
        public FakePartyRow AddTheirPrisoners(string name, int number, int readyOnYourSide = 0) =>
            AddPrisoners(OtherPartyPrisoners, name, number, readyOnYourSide, areYours: false);

        private FakePartyRow AddPrisoners(List<FakePartyRow> list, string name, int number, int ready, bool areYours)
        {
            var row = new FakePartyRow(name, number)
            {
                IsPrisoner = true,
                IsPrisonerOfPlayer = areYours,
                IsRecruitablePrisoner = true,
                IsTroopRecruitable = areYours && ready > 0,
                NumOfRecruitablePrisoners = ready,
                Screen = this,
            };
            list.Add(row);
            return row;
        }

        /// <summary>A companion of yours, in your party.</summary>
        [OnlyInTheFake]
        public FakePartyRow AddCompanion(string name) => AddHero(name, MainPartyTroops, isPrisoner: false);

        /// <summary>A lord you hold captive, on the screen opened from the map: there the game lets you execute one.</summary>
        [OnlyInTheFake]
        public FakePartyRow AddCapturedLord(string name) => AddHero(name, MainPartyPrisoners, isPrisoner: true);

        private FakePartyRow AddHero(string name, List<FakePartyRow> list, bool isPrisoner)
        {
            var hero = new FakePartyRow(name, 1)
            {
                IsHero = true,
                HeroHealthHint = FakePartyRow.HitPoints(85, 105, ("Base", "+100"), ("Well Built", "+5")),
                IsPrisoner = isPrisoner,
                IsPrisonerOfPlayer = isPrisoner,
                IsHeroPrisonerOfPlayer = isPrisoner,
                IsExecutable = isPrisoner,
                IsTalkableCharacter = true,
                Screen = this,
            };
            hero.UpdateTalkable();
            list.Add(hero);
            return hero;
        }
    }

    /// <summary>The four pictures under a side's name with their numbers, each named by its tooltip alone (PartyComposition.xml, v1.5.7).</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyCompositionVM")]
    internal sealed class FakePartyComposition
    {
        public int InfantryCount { get; set; }

        public int RangedCount { get; set; }

        public int CavalryCount { get; set; }

        public int HorseArcherCount { get; set; }

        public FakeHint InfantryHint { get; } = new FakeHint("Infantry");

        public FakeHint RangedHint { get; } = new FakeHint("Archers");

        public FakeHint CavalryHint { get; } = new FakeHint("Cavalry");

        public FakeHint HorseArcherHint { get; } = new FakeHint("Mounted Archers");
    }

    /// <summary>The room in each list; none said where it is zero. And whose the other side is.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.Party.PartyScreenLogic")]
    internal sealed class FakePartyLogic
    {
        /// <summary>The party on the other side; none where the screen was opened without one.</summary>
        public object? LeftOwnerParty { get; set; }

        /// <summary>What the opener of the screen calls the other side; empty or none where it says nothing.</summary>
        public FakeTextObject? LeftPartyName { get; set; }

        public int LeftPartyMembersSizeLimit { get; set; }

        public int LeftPartyPrisonersSizeLimit { get; set; }

        public int RightPartyMembersSizeLimit { get; set; }

        public int RightPartyPrisonersSizeLimit { get; set; }

        /// <summary>The game's word for its execute button, in the language of its texts.</summary>
        [OnlyInTheFake]
        public string ExecuteWords { get; set; } = "Execute Prisoner";

        /// <summary>The words over the execute button: what it does, or that it cannot be done now.</summary>
        public string GetExecutableReasonString(FakeCharacter character, bool isExecutable) =>
            isExecutable ? ExecuteWords : "Cannot execute hero right now";
    }

    /// <summary>
    /// A row of the party screen, as the game's PartyCharacterVM. Its transfer arrow shows
    /// only while IsTroopTransferrable is set (the PartyTroopTuple prefab, game version
    /// 1.5.7): not on the main hero's row.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyCharacterVM")]
    internal sealed class FakePartyRow
    {
        public FakePartyRow(string name, int number)
        {
            Name = name;
            Number = number;
            StringId = name.ToLowerInvariant().Replace(' ', '_');
            Character = new FakeCharacter(name);
            ExecutePrisonerHint = new FakeBasicTooltip(
                () => Screen!.PartyScreenLogic.GetExecutableReasonString(Character, IsExecutable));
        }

        public string Name { get; }

        public FakeCharacter Character { get; }

        /// <summary>The game's own id of the troop, of which a list has one row (PartyCharacterVM.StringId).</summary>
        public string StringId { get; }

        public int Number { get; set; }

        public int WoundedCount { get; set; }

        /// <summary>The lock the player has put on the row: the keys that move everybody leave it where it is.</summary>
        public bool IsLocked { get; set; }

        public bool IsHero { get; set; }

        public bool IsHeroWounded { get; set; }

        /// <summary>
        /// The tooltip over a hero's health bar. The game gives every hero one, and the rows of the
        /// other side do not show it (PartyTroopTupleLeft.xml, read from the game's files, v1.5.7).
        /// </summary>
        public FakeBasicTooltip? HeroHealthHint { get; set; }

        /// <summary>The rows of that tooltip, as the game makes them (CampaignUIHelper.GetHeroHealthTooltip, v1.5.7).</summary>
        [OnlyInTheFake]
        public static FakeBasicTooltip HitPoints(int now, int most, params (string Name, string Number)[] madeOf) =>
            new FakeBasicTooltip(() => new List<object>
            {
                new FakeTooltipRow("Hit Points", $"{now}/{most}", title: true),
                new FakeTooltipRow(string.Empty, string.Empty),
                new FakeTooltipRow("Max. Hit Points", $"{most}", title: true),
                new FakeTooltipRow(string.Empty, string.Empty),
            }.Concat(madeOf.Select(part => new FakeTooltipRow(part.Name, part.Number))).ToList());

        /// <summary>The side whose list the row is in.</summary>
        public FakePartySide Side => Screen != null && (Screen.MainPartyTroops.Contains(this) || Screen.MainPartyPrisoners.Contains(this))
            ? FakePartySide.Right
            : FakePartySide.Left;

        public bool IsPrisoner { get; set; }

        /// <summary>How many have the experience for it, whatever else is missing.</summary>
        public int NumOfReadyToUpgradeTroops { get; set; }

        /// <summary>How many of them could go now.</summary>
        public int NumOfUpgradeableTroops => Upgrades.Any(path => path.CanBeTaken) ? NumOfReadyToUpgradeTroops : 0;

        /// <summary>The price of the first path for one of them, without the coin that stands beside it.</summary>
        public string UpgradeCostText { get; set; } = "25";

        /// <summary>False where the number is red on the screen.</summary>
        public bool HasEnoughGold { get; set; } = true;

        /// <summary>What recruiting one does to the party's morale, without the picture that stands beside it.</summary>
        public string RecruitMoraleCostText { get; set; } = "-1";

        public bool IsRecruitablePrisoner { get; set; }

        public bool IsTroopRecruitable { get; set; }

        public int NumOfRecruitablePrisoners { get; set; }

        public List<FakeUpgradeTarget> Upgrades { get; } = new List<FakeUpgradeTarget>();

        public bool IsTroopTransferrable { get; set; } = true;

        [OnlyInTheFake]
        public int Recruited { get; private set; }

        [OnlyInTheFake]
        public int Transferred { get; private set; }

        /// <summary>The screen between whose lists the troop moves; without it a transfer is only counted.</summary>
        [OnlyInTheFake]
        public FakePartyScreen? Screen { get; set; }

        public void ExecuteRecruitTroop()
        {
            // Mirrors the real VM: self-guarded on the game's readiness flag.
            if (IsTroopRecruitable)
            {
                Recruited++;
                Screen?.Recruit(this, all: false);
            }
        }

        public void RecruitAll()
        {
            if (IsTroopRecruitable)
            {
                Screen!.Recruit(this, all: true);
            }
        }

        public void ExecuteTransferSingle()
        {
            Transferred++;
            Screen?.Move(this);
        }

        // ---- the card, which a click on the row opens ----

        /// <summary>The card is open.</summary>
        public bool IsSelected { get; set; }

        /// <summary>The card has a Talk button: a hero of yours or a captured one, and not you.</summary>
        public bool IsTalkableCharacter { get; set; }

        public bool CanTalk { get; set; }

        /// <summary>The word "Talk", or why not.</summary>
        public FakeHint TalkHint { get; } = new FakeHint();

        /// <summary>The card has a button that recruits a prisoner, for a hero as well: grey there, always.</summary>
        public bool IsPrisonerOfPlayer { get; set; }

        public FakeBasicTooltip RecruitPrisonerHint { get; } = new FakeBasicTooltip(() => "Cannot recruit prisoner heroes");

        /// <summary>The card has a button that executes a lord.</summary>
        public bool IsHeroPrisonerOfPlayer { get; set; }

        public bool IsExecutable { get; set; }

        public FakeBasicTooltip ExecutePrisonerHint { get; }

        /// <summary>Why the game lets you talk to nobody here now; none where it does.</summary>
        [OnlyInTheFake]
        public string? NoTalkBecause { get; set; }

        /// <summary>As the game's: looked up as the row is made, and anew as its card comes up.</summary>
        public void UpdateTalkable()
        {
            CanTalk = IsTalkableCharacter && NoTalkBecause == null;
            TalkHint.HintText = IsTalkableCharacter ? NoTalkBecause ?? Screen!.TalkLbl : string.Empty;
        }

        /// <summary>A click on the row.</summary>
        public void ExecuteSetSelected()
        {
            if (Screen!.AnswersItsCards)
            {
                Screen.ExecuteSelectCharacterTuple(this);
            }
        }

        /// <summary>As the game's: the row hands the press on, and does not say whose it is.</summary>
        public void ExecuteTalk() => Screen!.ExecuteTalk();

        /// <summary>As the game's: it executes nobody. It asks, and names this row's hero.</summary>
        public void ExecuteExecuteTroop()
        {
            if (IsExecutable)
            {
                Screen!.AskedAbout = this;
            }
        }
    }

    /// <summary>The two sides of the screen, by the game's names for them (PartyScreenLogic.PartyRosterSide, v1.5.7): the right one is yours.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.Party.PartyScreenLogic+PartyRosterSide")]
    internal enum FakePartySide
    {
        Left,
        Right,
    }

    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Party.UpgradeTargetVM")]
    internal sealed class FakeUpgradeTarget
    {
#pragma warning disable IDE0052 // read via the reflection field fallback, like the game's private field
        private readonly FakeCharacter _upgradeTarget;
#pragma warning restore IDE0052

        public FakeUpgradeTarget(string targetName)
        {
            _upgradeTarget = new FakeCharacter(targetName);
        }

        public bool IsAvailable { get; set; } = true;

        /// <summary>The gold or the horse for it is missing, though the troop has the experience.</summary>
        public bool IsInsufficient { get; set; }

        public FakeUpgradeRequirements Requirements { get; } = new FakeUpgradeRequirements();

        /// <summary>
        /// Whether anybody goes along it now. A missing perk stands in neither flag: the game's
        /// button can be pressed then, and nobody goes (PartyCharacterVM.InitializeUpgrades, v1.5.7).
        /// </summary>
        [OnlyInTheFake]
        public bool CanBeTaken => IsAvailable && !IsInsufficient && Requirements.IsPerkRequirementMet;

        public object? Hint { get; set; }

        /// <summary>The row the path belongs to, which loses those that go along it.</summary>
        [OnlyInTheFake]
        public FakePartyRow? Of { get; set; }

        [OnlyInTheFake]
        public int Upgraded { get; private set; }

        /// <summary>As the game's: where something is missing a press does nothing, and says nothing.</summary>
        public void ExecuteUpgrade()
        {
            if (CanBeTaken)
            {
                Upgraded++;
                Of?.Screen?.Upgrade(Of);
            }
        }
    }

    /// <summary>A troop as the game's CharacterObject: its name is the game's own kind of text.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.CharacterObject")]
    internal sealed class FakeCharacter
    {
        public FakeCharacter(string name)
        {
            Name = new FakeTextObject(name);
            EncyclopediaLink = "Page of " + name;
        }

        public FakeTextObject Name { get; }

        public string EncyclopediaLink { get; }
    }
}
