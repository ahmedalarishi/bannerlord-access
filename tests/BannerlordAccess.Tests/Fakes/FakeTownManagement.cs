using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The town management screen as the game builds it (TownManagementVM and its parts,
    /// read from the game's code, v1.5.7): a town with two shops, two villages, a governor,
    /// eight numbers, the reserve, three projects of which two are queued, and two daily
    /// projects. Its queue keeps the game's rules, so the moves come out as in the game.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TownManagement.TownManagementVM")]
    internal sealed class FakeTownManagement
    {
        private bool _isSelectingGovernor;

        public FakeTownManagement()
        {
            MiddleFirstTextList = FirstNumbers(construction: 12);
            MiddleSecondTextList = new List<FakeTownStat>
            {
                new FakeTownStat("Loyalty", 22, -1, "Loyalty breakdown", FakeTownStat.Loyalty) { IsWarning = true },
                new FakeTownStat("Security", 40, 0, "Security breakdown", FakeTownStat.Security),
                new FakeTownStat("Militia", 51, 1, "Militia breakdown", FakeTownStat.Militia),
                new FakeTownStat("Garrison", 120, 0, "Garrison breakdown", FakeTownStat.Garrison),
            };

            // As the game's: gold paid into the reserve has the screen make its numbers anew
            // (TownManagementVM.OnReserveUpdated), and the boost raises the construction.
            ReserveControl.OnReserveUpdated = () => MiddleFirstTextList = FirstNumbers(construction: 42);
            GovernorSelection.AvailableGovernors.Add(new FakeGovernorChoice(this, null));
            GovernorSelection.AvailableGovernors.Add(new FakeGovernorChoice(this, "Aldric"));
            GovernorSelection.AvailableGovernors.Add(new FakeGovernorChoice(this, "Gudra"));
        }

        public string ManageText { get; set; } = "Manage";

        public string DoneText { get; set; } = "Done";

        public string GovernorText { get; set; } = "Governor";

        public string VillagesText { get; set; } = "Bound village(s)";

        public string ShopsInSettlementText { get; set; } = "Shops in Settlement";

        public bool IsTown { get; set; } = true;

        public bool IsGovernorSelectionEnabled { get; set; } = true;

        /// <summary>The game's setter tells of the change itself, as here.</summary>
        public bool IsSelectingGovernor
        {
            get => _isSelectingGovernor;
            set
            {
                if (value != _isSelectingGovernor)
                {
                    _isSelectingGovernor = value;
                    Reports?.Invoke(nameof(IsSelectingGovernor));
                }
            }
        }

        public FakeHint GovernorSelectionDisabledHint { get; set; } = new FakeHint();

        public FakeHeroVM CurrentGovernor { get; set; } = new FakeHeroVM("Aldric");

        public FakeBasicTooltip CurrentGovernorTooltip { get; set; } = new FakeBasicTooltip(() => "Aldric governs: +1 Security");

        public FakeBasicTooltip ConsumptionTooltip { get; set; } = new FakeBasicTooltip(() => new List<object>
        {
            FakeTooltipRow.Title("Consumption"),
            new FakeTooltipRow("Grain", "3"),
        });

        public List<FakeTownStat> MiddleFirstTextList { get; set; }

        public List<FakeTownStat> MiddleSecondTextList { get; set; }

        public List<FakeTownShop> Shops { get; } = new List<FakeTownShop>
        {
            new FakeTownShop("Brewery"),
            new FakeTownShop("Pottery Shop"),
        };

        public List<FakeTownVillage> Villages { get; } = new List<FakeTownVillage>
        {
            new FakeTownVillage("Ilvia"),
            new FakeTownVillage("Hertogea"),
        };

        public FakeProjectSelection ProjectSelection { get; } = new FakeProjectSelection();

        public FakeGovernorSelection GovernorSelection { get; } = new FakeGovernorSelection();

        public FakeReserveControl ReserveControl { get; } = new FakeReserveControl();

        /// <summary>How often Done was pressed.</summary>
        [OnlyInTheFake]
        public int DonePressed { get; private set; }

        /// <summary>Who hears the screen tell of a change, by the name of what changed.</summary>
        [OnlyInTheFake]
        public Action<string>? Reports { get; set; }

        public void ExecuteDone() => DonePressed++;

        /// <summary>The first column of numbers, made anew each time as the game's RefreshTownManagementStats does.</summary>
        private static List<FakeTownStat> FirstNumbers(int construction) => new List<FakeTownStat>
        {
            new FakeTownStat("Settlement Tax:", 152, 0, "Tax breakdown", FakeTownStat.Gold),
            new FakeTownStat("Construction:", construction, 0, "Construction breakdown", FakeTownStat.Production),
            new FakeTownStat("Prosperity", 4520, 2, "Prosperity breakdown", FakeTownStat.Prosperity),
            new FakeTownStat("Food", 30, -1, "Food breakdown", FakeTownStat.Food),
        };
    }

    /// <summary>One of the eight numbers: its kind, its title, its value, its daily change, its warning colour and its breakdown.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TownManagement.TownManagementDescriptionItemVM")]
    internal sealed class FakeTownStat
    {
        // The game's kinds of number, in the order of its DescriptionType (v1.5.7).
        internal const int Gold = 0;
        internal const int Production = 1;
        internal const int Militia = 2;
        internal const int Prosperity = 3;
        internal const int Food = 4;
        internal const int Loyalty = 5;
        internal const int Security = 6;
        internal const int Garrison = 7;

        public FakeTownStat(string title, int value, int valueChange, string hint, int type = Gold)
        {
            Title = title;
            Value = value;
            ValueChange = valueChange;
            Hint = new FakeBasicTooltip(() => hint);
            Type = type;
        }

        /// <summary>The kind of number, as the game's DescriptionType counts it.</summary>
        public int Type { get; set; }

        public string Title { get; set; }

        public int Value { get; set; }

        public int ValueChange { get; set; }

        public bool IsWarning { get; set; }

        public FakeBasicTooltip Hint { get; set; }
    }

    /// <summary>A workshop of the town: a picture, its name for the hover only.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TownManagement.TownManagementShopItemVM")]
    internal sealed class FakeTownShop
    {
        private readonly NamedThing _workshop;

        public FakeTownShop(string name)
        {
            ShopName = name;
            _workshop = new NamedThing("The workshop " + name);
        }

        /// <summary>No workshop stands there: the game shows no tooltip over it (TownManagementShopItemVM.ExecuteBeginHint, v1.5.7).</summary>
        public bool IsEmpty { get; set; }

        public string ShopName { get; set; }
    }

    /// <summary>A village bound to the town: a picture, its name for the hover only.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TownManagement.TownManagementVillageItemVM")]
    internal sealed class FakeTownVillage
    {
        private readonly VillageThing _village;

        public FakeTownVillage(string name)
        {
            Name = name;
            _village = new VillageThing(new NamedThing("The settlement " + name));
        }

        public string Name { get; set; }

        /// <summary>The village itself, whose settlement is what the game's tooltip is about.</summary>
        private sealed class VillageThing
        {
            public VillageThing(NamedThing settlement)
            {
                Settlement = settlement;
            }

            public NamedThing Settlement { get; }
        }
    }

    /// <summary>A thing of the campaign that a tooltip is about, by the name the tests' tooltips say.</summary>
    internal sealed class NamedThing
    {
        private readonly string _name;

        public NamedThing(string name)
        {
            _name = name;
        }

        public override string ToString() => _name;
    }

    /// <summary>
    /// The reserve and the popup that adds gold to it. As the game's, Confirm pays the amount
    /// chosen, puts it into the reserve and sets the amount back to 0.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TownManagement.TownManagementReserveControlVM")]
    internal sealed class FakeReserveControl
    {
        public string ReserveText { get; set; } = "Reserve";

        public int CurrentReserveAmount { get; set; } = 500;

        public int CurrentGivenAmount { get; set; }

        public int MaxReserveAmount { get; set; } = 5432;

        public string ReserveBonusText { get; set; } = "Boosting a project adds +30 construction and costs 60 denars / day.";

        public FakeHint AddGoldToReserveHint { get; set; } = new FakeHint("Add gold to the reserve");

        public bool IsEnabled { get; set; }

        /// <summary>The gold the player paid in.</summary>
        [OnlyInTheFake]
        public int Paid { get; private set; }

        /// <summary>What the screen does once gold was paid in: the game's _onReserveUpdated.</summary>
        [OnlyInTheFake]
        public Action? OnReserveUpdated { get; set; }

        public void ExecuteConfirm()
        {
            IsEnabled = false;
            Paid += CurrentGivenAmount;
            CurrentReserveAmount += CurrentGivenAmount;
            MaxReserveAmount -= CurrentGivenAmount;
            CurrentGivenAmount = 0;
            OnReserveUpdated?.Invoke();
        }
    }

    /// <summary>
    /// The projects, the daily defaults and the queue, with the game's queue rules
    /// (SettlementProjectSelectionVM, v1.5.7): the queue is rebuilt after every change, in
    /// the order of its places, and each card's production text is written anew.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TownManagement.SettlementProjectSelectionVM")]
    internal sealed class FakeProjectSelection
    {
        private FakeDailyProject? _currentDailyDefault;

        public FakeProjectSelection()
        {
            AvailableProjects = new List<FakeBuildingProject>
            {
                new FakeBuildingProject(Choose, "Granary", level: 1, progress: 45) { DaysToComplete = 3 },
                new FakeBuildingProject(Choose, "Walls", level: 2, progress: 10) { DaysToComplete = 9 },
                new FakeBuildingProject(Choose, "Barracks", level: 0, progress: 30) { DaysToComplete = 5 },
                new FakeBuildingProject(Choose, "Marketplace", level: 3, progress: 0),
            };
            DailyDefaultList = new List<FakeDailyProject>
            {
                new FakeDailyProject(Choose, "Training"),
                new FakeDailyProject(Choose, "Festival"),
            };
            CurrentDailyDefault = DailyDefaultList[0];
            LocalDevelopmentList.Add(AvailableProjects[0]);
            LocalDevelopmentList.Add(AvailableProjects[1]);
            RefreshDevelopmentsQueueIndex();
        }

        public string ProjectsText { get; set; } = "Projects";

        public string QueueText { get; set; } = "Queue";

        public string DailyDefaultsText { get; set; } = "Daily Defaults";

        public string DailyDefaultsExplanationText { get; set; } = "(Daily defaults become active when there are no projects under construction)";

        public List<FakeBuildingProject> AvailableProjects { get; }

        public List<FakeDailyProject> DailyDefaultList { get; }

        /// <summary>A new list after every change, as the game's.</summary>
        public List<FakeBuildingProject> CurrentDevelopmentQueue { get; private set; } = new List<FakeBuildingProject>();

        /// <summary>The game's holds the buildings; the fake, their cards.</summary>
        public List<FakeBuildingProject> LocalDevelopmentList { get; } = new List<FakeBuildingProject>();

        public FakeDailyProject? CurrentDailyDefault
        {
            get => _currentDailyDefault;
            set
            {
                if (_currentDailyDefault != null)
                {
                    _currentDailyDefault.IsDefault = false;
                }

                _currentDailyDefault = value;
                if (value != null)
                {
                    value.IsDefault = true;
                }
            }
        }

        /// <summary>The game's drop on the queue: it acts only for that tag and only on a place other than the card's own.</summary>
        public void ExecuteChangeQueueOrder(FakeBuildingProject project, int index, string targetTag)
        {
            if (index == project.DevelopmentQueueIndex || targetTag != "CurrentDevelopmentQueue")
            {
                return;
            }

            LocalDevelopmentList.Remove(project);
            LocalDevelopmentList.Insert(index > project.DevelopmentQueueIndex ? index - 1 : index, project);
            RefreshDevelopmentsQueueIndex();
        }

        /// <summary>The game's OnCurrentProjectSelection: add or remove, or put at the head; a daily one becomes the default.</summary>
        private void Choose(object card, bool setAsActive)
        {
            if (card is FakeDailyProject daily)
            {
                CurrentDailyDefault = daily;
            }
            else if (card is FakeBuildingProject project)
            {
                if (setAsActive)
                {
                    LocalDevelopmentList.Remove(project);
                    LocalDevelopmentList.Insert(0, project);
                }
                else if (!LocalDevelopmentList.Remove(project))
                {
                    LocalDevelopmentList.Add(project);
                }
            }

            RefreshDevelopmentsQueueIndex();
        }

        private void RefreshDevelopmentsQueueIndex()
        {
            var queue = new List<FakeBuildingProject>();
            foreach (FakeBuildingProject project in AvailableProjects)
            {
                project.DevelopmentQueueIndex = LocalDevelopmentList.IndexOf(project);
                project.IsInQueue = project.DevelopmentQueueIndex >= 0;
                project.IsCurrentActiveProject = project.DevelopmentQueueIndex == 0;
                if (project.IsInQueue)
                {
                    queue.Add(project);
                }

                project.RefreshProductionText();
            }

            CurrentDevelopmentQueue = queue.OrderBy(project => project.DevelopmentQueueIndex).ToList();
        }
    }

    /// <summary>
    /// A project's card (SettlementBuildingProjectVM over SettlementProjectVM, v1.5.7): what
    /// it shows, what the details panel shows of it, and its two buttons, which act only below
    /// the highest level.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TownManagement.SettlementBuildingProjectVM")]
    internal sealed class FakeBuildingProject
    {
        private readonly Action<object, bool> _onSelection;

        public FakeBuildingProject(Action<object, bool> onSelection, string name, int level, int progress)
        {
            _onSelection = onSelection;
            Name = name;
            Level = level;
            Progress = progress;
            Explanation = $"{name} explained.";
            CurrentPositiveEffectText = level == 0 ? string.Empty : $"L-I : {name} now";
            NextPositiveEffectText = level == 3 ? string.Empty : $"L-II : {name} next";
            ProductionCostText = level == 3 ? string.Empty : "Construction Cost: 2000";
        }

        public string Name { get; set; }

        public int Level { get; set; }

        public bool CanBuild => Level < 3;

        public int Progress { get; set; }

        public int DevelopmentQueueIndex { get; set; } = -1;

        public bool IsInQueue { get; set; }

        public bool IsCurrentActiveProject { get; set; }

        public string ProductionText { get; set; } = " ";

        public string Explanation { get; set; }

        public string CurrentPositiveEffectText { get; set; }

        public string NextPositiveEffectText { get; set; }

        public string ProductionCostText { get; set; }

        public string AlreadyAtMaxText { get; set; } = "Already at Max";

        public FakeHint SetAsActiveHint => new FakeHint(DevelopmentQueueIndex == 0 ? "Already active development" : "Set as active development");

        /// <summary>The days the game counts to the end of the work.</summary>
        [OnlyInTheFake]
        public int DaysToComplete { get; set; }

        public void ExecuteAddRemoveToQueue()
        {
            if (CanBuild)
            {
                _onSelection(this, false);
            }
        }

        public void ExecuteSetAsActiveDevelopment()
        {
            if (CanBuild)
            {
                _onSelection(this, true);
            }
        }

        public void RefreshProductionText()
        {
            ProductionText = DevelopmentQueueIndex == 0
                ? $"Completion: {DaysToComplete} Days ({Progress}%)"
                : DevelopmentQueueIndex > 0 ? $"In Queue: {DevelopmentQueueIndex}" : " ";
        }
    }

    /// <summary>A daily project (SettlementDailyProjectVM, v1.5.7): its name, whether it is the default, and its texts for the details panel.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TownManagement.SettlementDailyProjectVM")]
    internal sealed class FakeDailyProject
    {
        private readonly Action<object, bool> _onSelection;

        public FakeDailyProject(Action<object, bool> onSelection, string name)
        {
            _onSelection = onSelection;
            Name = name;
            Explanation = $"{name} explained.";
            CurrentPositiveEffectText = $"{name} every day";
        }

        public string Name { get; set; }

        public bool IsDefault { get; set; }

        /// <summary>"Daily" only once the card has been the one shown in the details panel.</summary>
        public string? ProductionText { get; set; }

        public string Explanation { get; set; }

        public string CurrentPositiveEffectText { get; set; }

        public string NextPositiveEffectText { get; set; } = string.Empty;

        public string ProductionCostText { get; set; } = string.Empty;

        public void ExecuteSetAsActiveDevelopment() => _onSelection(this, false);
    }

    /// <summary>The governor list: "None" first, then the clan's heroes who may govern.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TownManagement.SettlementGovernorSelectionVM")]
    internal sealed class FakeGovernorSelection
    {
        public List<FakeGovernorChoice> AvailableGovernors { get; } = new List<FakeGovernorChoice>();
    }

    /// <summary>
    /// One choice in the governor list. As the game's, a choice of the governor there is now
    /// does nothing; another asks the game's question first.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TownManagement.SettlementGovernorSelectionItemVM")]
    internal sealed class FakeGovernorChoice
    {
        [OnlyInTheFake]
        private readonly FakeTownManagement _town;

        public FakeGovernorChoice(FakeTownManagement town, string? hero)
        {
            _town = town;
            Name = hero ?? "None";
            GovernorHint = hero == null ? new FakeBasicTooltip() : new FakeBasicTooltip(() => $"{hero} would govern: +1 Security");
        }

        public string Name { get; set; }

        public FakeBasicTooltip GovernorHint { get; set; }

        /// <summary>The questions this choice made the game ask.</summary>
        [OnlyInTheFake]
        public int Questions { get; private set; }

        public void OnSelection()
        {
            string now = _town.CurrentGovernor.NameText.Length > 0 ? _town.CurrentGovernor.NameText : "None";
            if (now != Name)
            {
                Questions++;
            }
        }
    }
}
