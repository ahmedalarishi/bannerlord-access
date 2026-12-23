using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The player's siege, as the test sets it: none until it does.</summary>
    public sealed class FakePlayerSiege : IPlayerSiege
    {
        /// <summary>The game's title of the camp's bar (str_building_siege_camp, v1.5.7).</summary>
        public const string CampTitle = "Building Siege Camp";

        private readonly List<SiegeEngineState> _readyEngines = new List<SiegeEngineState>();
        private object _side = new object();
        private SiegeCampState? _camp;
        private bool _playerCommands;
        private bool _hasAnEngineOnAPlace;
        private bool _isInTheLordsHall;

        public PlayerSiegeState? Now { get; set; }

        /// <summary>The player chooses what is built. Another lord leads the siege until a test says otherwise.</summary>
        public bool PlayerCommands
        {
            get => _playerCommands;
            set
            {
                _playerCommands = value;
                StandAsBefore();
            }
        }

        /// <summary>An engine of the player's side stands on a place, also while it is being built.</summary>
        public bool HasAnEngineOnAPlace
        {
            get => _hasAnEngineOnAPlace;
            set
            {
                _hasAnEngineOnAPlace = value;
                StandAsBefore();
            }
        }

        /// <summary>The walls are taken, and the fight goes on in the lord's hall.</summary>
        public bool IsInTheLordsHall
        {
            get => _isInTheLordsHall;
            set
            {
                _isInTheLordsHall = value;
                StandAsBefore();
            }
        }

        /// <summary>The besieged settlement, for what the mouse shows over its walls.</summary>
        internal FakeBesiegedSettlement Settlement { get; } = new FakeBesiegedSettlement();

        /// <summary>The read fails, as no adapter's may.</summary>
        public bool Fails { get; set; }

        /// <summary>How often the siege was read.</summary>
        public int Reads { get; private set; }

        public PlayerSiegeState? Read()
        {
            Reads++;
            return Fails ? throw new InvalidOperationException("planted at the siege") : Now;
        }

        /// <summary>The player besieges, and the camp is so far.</summary>
        public void CampIsAt(float progress) => Stand(new SiegeCampState(CampTitle, progress, isReady: progress >= 1f));

        /// <summary>The player is in the settlement, and the camp is none of theirs.</summary>
        public void IsBesieged() => Stand(camp: null);

        /// <summary>An engine of the player's side is finished. What is given back stands for that one engine.</summary>
        public object Finish(string name)
        {
            var engine = new object();
            Put(engine, name);
            return engine;
        }

        /// <summary>This finished engine is among those of the player's side.</summary>
        public void Put(object engine, string name)
        {
            _readyEngines.Add(new SiegeEngineState(engine, name));
            Stand(_camp);
        }

        /// <summary>This engine is there no longer.</summary>
        public void TakeAway(object engine)
        {
            _readyEngines.RemoveAll(ready => ready.Engine == engine);
            Stand(_camp);
        }

        /// <summary>The next siege begins, with a camp to build and no engine.</summary>
        public void AnotherBegins()
        {
            _side = new object();
            _readyEngines.Clear();
            CampIsAt(0f);
        }

        private void Stand(SiegeCampState? camp)
        {
            _camp = camp;
            Now = new PlayerSiegeState(
                _side, camp, _readyEngines.ToArray(), PlayerCommands, HasAnEngineOnAPlace, Settlement, IsInTheLordsHall);
        }

        private void StandAsBefore()
        {
            if (Now != null)
            {
                Stand(_camp);
            }
        }
    }
}
