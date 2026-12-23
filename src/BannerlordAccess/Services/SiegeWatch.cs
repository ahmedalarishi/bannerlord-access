using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Says by itself what has become ready in the player's siege (round 158, the owner's word):
    /// the camp, and each siege engine of the player's side. The map only draws them. What was
    /// ready when the siege is first looked at, after a load or as the player joins it, is no news.
    /// With the camp the one who commands hears once if no engine is chosen (round 163): the map
    /// shows them circles that pulse, and in a siege that they began the game builds nothing by itself.
    /// </summary>
    /// <remarks>
    /// It compares, and does not listen for the game's event of a built engine. An event on the
    /// way can finish the camp without that one (CampaignIncidentEffects.SiegeProgressChange),
    /// and the engines a settlement has from the start raise it as the siege begins
    /// (Settlement.SetPrebuiltSiegeEngines), read from the game's code, v1.5.7.
    /// </remarks>
    internal sealed class SiegeWatch
    {
        /// <summary>How often it looks. The game builds as time runs on the map, not in every frame anew.</summary>
        internal const float LookEverySeconds = 0.25f;

        private readonly IPlayerSiege _siege;
        private readonly IGameLocation _location;
        private readonly IScreenReaderService _speech;
        private readonly LogService _log;

        /// <summary>The engines that were ready at a look: only to tell what is new. One that goes to the reserve and comes back is the same.</summary>
        private readonly HashSet<object> _readyEngines = new HashSet<object>();

        /// <summary>The side of the siege that is watched; null where there is none.</summary>
        private object? _side;

        /// <summary>At the last look the camp was still being built.</summary>
        private bool _campWasBeingBuilt;

        private float _sinceTheLook;

        internal SiegeWatch(IPlayerSiege siege, IGameLocation location, IScreenReaderService speech, LogService log)
        {
            _siege = siege ?? throw new ArgumentNullException(nameof(siege));
            _location = location ?? throw new ArgumentNullException(nameof(location));
            _speech = speech ?? throw new ArgumentNullException(nameof(speech));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>Every frame. It looks on the campaign map alone, where time runs.</summary>
        internal void Tick(float dt)
        {
            _sinceTheLook += dt;
            if (_sinceTheLook >= LookEverySeconds && _location.IsOnCampaignMap)
            {
                _sinceTheLook = 0f;
                Look(_siege.Read());
            }
        }

        private void Look(PlayerSiegeState? now)
        {
            bool wasWatched = now != null && ReferenceEquals(now.Side, _side);
            if (!wasWatched)
            {
                _side = now?.Side;
                _readyEngines.Clear();
                if (now != null)
                {
                    _log.Info(FirstLook(now));
                }
            }

            if (wasWatched && _campWasBeingBuilt && now!.Camp?.IsReady == true)
            {
                Say(now.PlayerCommands && !now.HasAnEngineOnAPlace ? SiegeWords.CampReadyWithoutAnEngine : SiegeWords.CampReady);
            }

            _campWasBeingBuilt = now?.Camp?.IsReady == false;
            foreach (SiegeEngineState engine in now?.ReadyEngines ?? Array.Empty<SiegeEngineState>())
            {
                if (_readyEngines.Add(engine.Engine) && wasWatched)
                {
                    Say(SiegeWords.EngineReady(engine.Name));
                }
            }
        }

        /// <summary>The log's line of what was ready before, and so is never said.</summary>
        private static string FirstLook(PlayerSiegeState siege)
        {
            string camp = siege.Camp == null ? "not the player's" : siege.Camp.Value.IsReady ? "ready" : "being built";
            string engines = string.Join(", ", siege.ReadyEngines.Select(engine => engine.Name));
            return $"The siege is watched from here on. The camp: {camp}. Engines ready before: {(engines.Length == 0 ? "none" : engines)}.";
        }

        /// <summary>It waits for what is being said, and cuts nothing off.</summary>
        private void Say(string words) => _speech.Announce(words, AnnouncementPriority.High);
    }
}
