using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>What stands on a place of the view over a siege (MapSiegePOIVM.POIType, v1.5.7).</summary>
    [StandsFor("SandBox.ViewModelCollection.MapSiege.MapSiegePOIVM+POIType")]
    internal enum FakeSiegePlaceType
    {
        WallSection,
        DefenderSiegeMachine,
        AttackerRamSiegeMachine,
        AttackerTowerSiegeMachine,
        AttackerRangedSiegeMachine,
    }

    /// <summary>
    /// The siege as the campaign holds it, behind the view: both sides' engines on their places, and
    /// the player's in reserve (SiegeEvent.SiegeEnginesContainer, read from the game's code, v1.5.7).
    /// </summary>
    internal sealed class FakeSiegeInTheCampaign
    {
        private readonly FakeSiegeEngine?[] _close = new FakeSiegeEngine?[3];
        private readonly FakeSiegeEngine?[] _ranged = new FakeSiegeEngine?[4];
        private readonly FakeSiegeEngine?[] _defenders = new FakeSiegeEngine?[4];

        /// <summary>The player's engines on their places, in the order in which they were put there: the queue.</summary>
        private readonly List<FakeSiegeEngine> _placed = new List<FakeSiegeEngine>();

        public FakeSiegeInTheCampaign(bool playerDefends)
        {
            PlayerDefends = playerDefends;
        }

        public bool PlayerDefends { get; }

        /// <summary>Whether a click on a place opens the choice: only for the one who commands their side.</summary>
        public bool PlayerCommands { get; set; } = true;

        /// <summary>The game takes a click and does nothing with it, as no reading of its code has shown.</summary>
        public bool TakesNothing { get; set; }

        public List<FakeSiegeEngine> Reserve { get; } = new List<FakeSiegeEngine>();

        public FakeSiegeEngine? On(FakeSiegePlaceType type, int index) => type == FakeSiegePlaceType.WallSection ? null : Places(type)[index];

        /// <summary>An engine comes to a place, a new one or one from the reserve, which moves there for two hours of the game.</summary>
        public void Put(FakeSiegePlaceType type, int index, FakeSiegeEngine engine)
        {
            if (Reserve.Remove(engine))
            {
                engine.RedeploymentProgress = 0f;
            }

            Places(type)[index] = engine;
            if (IsThePlayers(type))
            {
                _placed.Add(engine);
            }

            Count();
        }

        /// <summary>The engine leaves its place, for the reserve or for good.</summary>
        public void TakeAway(FakeSiegePlaceType type, int index, bool keep)
        {
            FakeSiegeEngine engine = Places(type)[index]!;
            Places(type)[index] = null;
            _placed.Remove(engine);
            if (keep)
            {
                Reserve.Add(engine);
            }

            Count();
        }

        /// <summary>The game counts the queue anew at each tooltip: the player's engines that are not ready, in their order.</summary>
        public void Count()
        {
            List<FakeSiegeEngine> queue = _placed.Where(engine => !engine.IsActive).ToList();
            foreach (FakeSiegeEngine engine in _placed)
            {
                engine.InQueue = queue.IndexOf(engine);
            }
        }

        private bool IsThePlayers(FakeSiegePlaceType type) => (type == FakeSiegePlaceType.DefenderSiegeMachine) == PlayerDefends;

        private FakeSiegeEngine?[] Places(FakeSiegePlaceType type) =>
            type == FakeSiegePlaceType.DefenderSiegeMachine ? _defenders
            : type == FakeSiegePlaceType.AttackerRangedSiegeMachine ? _ranged
            : _close;
    }

    /// <summary>
    /// The view the map draws over the siege of the player's (movie "MapSiegeOverlay"), with the
    /// places that every settlement has: one for a ram, two for towers, four for ranged engines, four
    /// for the defenders' and two walls. The game sorts them by how far the camera is, so their
    /// order here is no order at all.
    /// </summary>
    [StandsFor("SandBox.ViewModelCollection.MapSiege.MapSiegeVM")]
    internal sealed class FakeMapSiege
    {
        public FakeMapSiege(FakeSiegeInTheCampaign siege)
        {
            ProductionController = new FakeSiegeProduction(siege);
            void Add(FakeSiegePlaceType type, params int[] indexes) => PointsOfInterest.AddRange(indexes.Select(
                index => new FakeSiegePlace(type, index, siege, OnPOISelection)));

            Add(FakeSiegePlaceType.AttackerRangedSiegeMachine, 2, 0);
            Add(FakeSiegePlaceType.WallSection, 1);
            Add(FakeSiegePlaceType.DefenderSiegeMachine, 3, 1);
            Add(FakeSiegePlaceType.AttackerTowerSiegeMachine, 2);
            Add(FakeSiegePlaceType.AttackerRamSiegeMachine, 0);
            Add(FakeSiegePlaceType.DefenderSiegeMachine, 0, 2);
            Add(FakeSiegePlaceType.WallSection, 0);
            Add(FakeSiegePlaceType.AttackerRangedSiegeMachine, 3, 1);
            Add(FakeSiegePlaceType.AttackerTowerSiegeMachine, 1);
            Siege = siege;
        }

        public List<FakeSiegePlace> PointsOfInterest { get; } = new List<FakeSiegePlace>();

        public FakeSiegeProduction ProductionController { get; }

        [OnlyInTheFake]
        public FakeSiegeInTheCampaign Siege { get; }

        /// <summary>One place of the view, by what stands on it and the game's number for it.</summary>
        [OnlyInTheFake]
        public FakeSiegePlace Place(FakeSiegePlaceType type, int index = 0) =>
            PointsOfInterest.Single(place => place.Type == type && place.MachineIndex == index);

        private void OnPOISelection(FakeSiegePlace poi)
        {
            if (ProductionController.LatestSelectedPOI != null)
            {
                ProductionController.LatestSelectedPOI.IsSelected = false;
            }

            if (Siege.PlayerCommands && !Siege.TakesNothing)
            {
                ProductionController.OnMachineSelection(poi);
            }
        }
    }

    /// <summary>One place of the view: a circle on the ground, an engine, or a wall section.</summary>
    [StandsFor("SandBox.ViewModelCollection.MapSiege.MapSiegePOIVM")]
    internal sealed class FakeSiegePlace
    {
        private readonly Action<FakeSiegePlace> _onSelection;

        [OnlyInTheFake]
        private readonly FakeSiegeInTheCampaign _siegeBehindIt;

        public FakeSiegePlace(FakeSiegePlaceType type, int machineIndex, FakeSiegeInTheCampaign siege, Action<FakeSiegePlace> onSelection)
        {
            Type = type;
            MachineIndex = machineIndex;
            _siegeBehindIt = siege;
            _onSelection = onSelection;
            bool isTheDefenders = type == FakeSiegePlaceType.DefenderSiegeMachine || type == FakeSiegePlaceType.WallSection;
            IsPlayerSidePOI = isTheDefenders == siege.PlayerDefends;
        }

        public FakeSiegePlaceType Type { get; }

        /// <summary>The place's index in the campaign's own array. The towers' go on after the ram's.</summary>
        public int MachineIndex { get; }

        /// <summary>True for the walls too, where the player defends.</summary>
        public bool IsPlayerSidePOI { get; }

        /// <summary>The engine there as of the view's last look at the siege, which it takes once a frame.</summary>
        public FakeSiegeEngine? Machine { get; private set; }

        public bool IsSelected { get; set; }

        public void ExecuteSelection()
        {
            _onSelection(this);
            IsSelected = true;
        }

        public void UpdateProperties() => Machine = _siegeBehindIt.On(Type, MachineIndex);
    }

    /// <summary>The choice for one place: a column of buttons beside it.</summary>
    [StandsFor("SandBox.ViewModelCollection.MapSiege.MapSiegeProductionVM")]
    internal sealed class FakeSiegeProduction
    {
        [OnlyInTheFake]
        private readonly FakeSiegeInTheCampaign _siegeBehindIt;

        public FakeSiegeProduction(FakeSiegeInTheCampaign siege)
        {
            _siegeBehindIt = siege;
        }

        public bool IsEnabled { get; set; }

        public FakeSiegePlace? LatestSelectedPOI { get; private set; }

        public List<FakeSiegeProductionMachine> PossibleProductionMachines { get; } = new List<FakeSiegeProductionMachine>();

        public void OnMachineSelection(FakeSiegePlace poi)
        {
            PossibleProductionMachines.Clear();
            LatestSelectedPOI = poi;
            if (poi.Machine != null)
            {
                bool isCancel = !poi.Machine.IsActive && !poi.Machine.IsBeingRedeployed;
                PossibleProductionMachines.Add(new FakeSiegeProductionMachine(OnPossibleMachineSelection, isCancel));
            }
            else if (poi.Type == FakeSiegePlaceType.WallSection)
            {
                IsEnabled = false;
                return;
            }
            else
            {
                PossibleProductionMachines.AddRange(KindsFor(poi.Type).Select(kind => new FakeSiegeProductionMachine(
                    kind, _siegeBehindIt.Reserve.Count(engine => engine.SiegeEngine == kind), OnPossibleMachineSelection)));
            }

            IsEnabled = true;
        }

        public void ExecuteDisable() => IsEnabled = false;

        /// <summary>The game's own look at it, once a frame: a choice about an engine that is gone closes.</summary>
        public void Update()
        {
            if (IsEnabled && LatestSelectedPOI!.Machine == null && PossibleProductionMachines.Any(button => button.IsReserveOption))
            {
                ExecuteDisable();
            }
        }

        private static IEnumerable<FakeSiegeEngineType> KindsFor(FakeSiegePlaceType type) =>
            type == FakeSiegePlaceType.AttackerRamSiegeMachine ? new[] { FakeSiegeEngineType.Ram }
            : type == FakeSiegePlaceType.AttackerTowerSiegeMachine ? new[] { FakeSiegeEngineType.Tower }
            : type == FakeSiegePlaceType.AttackerRangedSiegeMachine
                ? new[] { FakeSiegeEngineType.Ballista, FakeSiegeEngineType.Onager, FakeSiegeEngineType.Trebuchet }
            : new[] { FakeSiegeEngineType.Ballista, FakeSiegeEngineType.Catapult };

        private void OnPossibleMachineSelection(FakeSiegeProductionMachine machine)
        {
            FakeSiegePlace place = LatestSelectedPOI!;
            FakeSiegeEngine? there = place.Machine;
            if (!_siegeBehindIt.TakesNothing && (there == null || there.SiegeEngine != machine.Engine))
            {
                if (machine.IsReserveOption && there != null)
                {
                    _siegeBehindIt.TakeAway(place.Type, place.MachineIndex, keep: there.IsActive || there.IsBeingRedeployed);
                }
                else
                {
                    // The game goes on without a check, and without an engine it fails here.
                    FakeSiegeEngineType kind = machine.Engine ?? throw new NullReferenceException("planted: the game puts no engine on a place");
                    _siegeBehindIt.Put(
                        place.Type, place.MachineIndex,
                        _siegeBehindIt.Reserve.Find(engine => engine.SiegeEngine == kind) ?? new FakeSiegeEngine(kind));
                }
            }

            IsEnabled = false;
        }
    }

    /// <summary>One button of the choice: a kind of engine by its picture, with how many are in reserve, or the one that takes the engine there away.</summary>
    [StandsFor("SandBox.ViewModelCollection.MapSiege.MapSiegeProductionMachineVM")]
    internal sealed class FakeSiegeProductionMachine
    {
        private readonly Action<FakeSiegeProductionMachine> _onSelection;

        public FakeSiegeProductionMachine(FakeSiegeEngineType engine, int number, Action<FakeSiegeProductionMachine> onSelection)
        {
            Engine = engine;
            NumberOfMachines = number;
            _onSelection = onSelection;
        }

        public FakeSiegeProductionMachine(Action<FakeSiegeProductionMachine> onSelection, bool isCancel)
        {
            IsReserveOption = true;
            ActionText = isCancel ? "Cancel" : "Move to Reserve";
            _onSelection = onSelection;
        }

        public FakeSiegeEngineType? Engine { get; }

        public int NumberOfMachines { get; }

        public bool IsReserveOption { get; }

        public string? ActionText { get; }

        public void OnSelection() => _onSelection(this);
    }
}
