using System;
using System.Collections.Generic;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// The attack timing log of a scene, the combat study's measuring instrument (round
    /// 102): with LogAttackTiming in settings.txt, a line in the log for each attack of an
    /// enemy near the player, from its wind-up to what met the player. What a line says is
    /// decided by Services/AttackTimingTracker. A part of the scene's behavior, which hands
    /// it the game's events; cut from it whole in round 135.
    /// </summary>
    internal sealed class SceneAttackTiming
    {
        private readonly Func<Mission> _mission;
        private readonly LogService _log;
        private readonly LogOnce _once;

        // The combat study's measuring instrument (round 102). Null unless settings.txt asks for it.
        private readonly AttackTimingTracker? _attackTiming;
        private readonly MBList<Agent> _nearAgents = new MBList<Agent>();
        private readonly HashSet<int> _attackersSeen = new HashSet<int>();
        private readonly Func<int, string> _describeAttacker;

        /// <param name="mission">The scene's mission, as the behavior has it at the moment of asking.</param>
        /// <param name="log">The mod's log.</param>
        /// <param name="once">The scene's failures, each written once: the behavior's own.</param>
        /// <param name="logAttackTiming">True writes the log's lines (settings.txt, LogAttackTiming); false leaves this part idle.</param>
        internal SceneAttackTiming(Func<Mission> mission, LogService log, LogOnce once, bool logAttackTiming)
        {
            _mission = mission ?? throw new ArgumentNullException(nameof(mission));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _once = once ?? throw new ArgumentNullException(nameof(once));
            _attackTiming = logAttackTiming ? new AttackTimingTracker() : null;
            _describeAttacker = DescribeAttacker;
        }

        private Mission Mission => _mission();

        /// <summary>
        /// The game reports every melee blow here, whatever it met. A blow that met the
        /// player closes that attacker's line in the timing log.
        /// </summary>
        internal void OnMeleeHit(Agent attacker, Agent victim, bool isCanceled, AttackCollisionData collisionData)
        {
            if (_attackTiming == null || attacker == null || victim == null || !victim.IsMainAgent)
            {
                return;
            }

            try
            {
                string? line = _attackTiming.OnContact(attacker.Index, ContactWord(collisionData.CollisionResult, isCanceled), Mission.CurrentTime);
                if (line != null)
                {
                    _log.Info(line);
                }
            }
            catch (Exception exception)
            {
                LogAttackTimingFailure(exception);
            }
        }

        /// <summary>
        /// The timing log's look at the enemies around the player, every frame while the
        /// log is on. An attack is read the way the game's own block assistance reads it
        /// (SandBox's auto-block model, v1.5.7): the stage and the direction of the
        /// action on channel 1.
        /// </summary>
        internal void ObserveAttacksNearby(Agent player)
        {
            if (_attackTiming == null)
            {
                return;
            }

            try
            {
                const float reachMeters = 7f;
                float now = Mission.CurrentTime;
                Vec3 here = player.Position;
                _attackersSeen.Clear();
                foreach (Agent agent in Mission.GetNearbyAgents(here.AsVec2, reachMeters, _nearAgents))
                {
                    if (!agent.IsHuman || !agent.IsActive() || agent == player || !agent.IsEnemyOf(player))
                    {
                        continue;
                    }

                    _attackersSeen.Add(agent.Index);
                    Agent.ActionStage stage = agent.GetCurrentActionStage(1);
                    AttackPhase phase = stage == Agent.ActionStage.AttackRelease
                        ? AttackPhase.Swing
                        : stage == Agent.ActionStage.AttackReady || stage == Agent.ActionStage.AttackQuickReady ? AttackPhase.WindUp : AttackPhase.None;
                    string direction = phase == AttackPhase.None ? string.Empty : DirectionWord(agent.GetCurrentActionDirection(1));

                    // The game's own measure of whether this attack is meant for the player,
                    // from the very vectors its block assistance takes.
                    AttackThreat threat = default;
                    AttackTarget target = AttackTarget.Unknown;
                    if (phase != AttackPhase.None)
                    {
                        Vec3 toEnemy = agent.Position - here, look = player.LookDirection, enemyLook = agent.LookDirection;
                        threat = AttackThreat.Measure(toEnemy.x, toEnemy.y, toEnemy.z, look.x, look.y, look.z, enemyLook.x, enemyLook.y, enemyLook.z);

                        // Whom the game's own steering of this fighter is after right now.
                        Agent? aimedAt = agent.GetTargetAgent();
                        target = aimedAt == null ? AttackTarget.Nobody : aimedAt == player ? AttackTarget.You : AttackTarget.SomeoneElse;
                    }

                    string? line = _attackTiming.Observe(agent.Index, phase, direction, agent.Position.Distance(here), now, _describeAttacker, threat, target);
                    if (line != null)
                    {
                        _log.Info(line);
                    }
                }

                _attackTiming.KeepOnly(_attackersSeen);
            }
            catch (Exception exception)
            {
                LogAttackTimingFailure(exception);
            }
        }

        /// <summary>Who an attacker is and what they hold, for the timing log. Asked once for each attack.</summary>
        private string DescribeAttacker(int index)
        {
            foreach (Agent agent in _nearAgents)
            {
                if (agent.Index == index)
                {
                    WeaponComponentData? weapon = agent.WieldedWeapon.CurrentUsageItem;
                    return agent.Name + (agent.HasMount ? ", mounted, " : ", ") + (weapon == null ? "no weapon" : CamelCase.Split(weapon.WeaponClass.ToString()));
                }
            }

            return "someone";
        }

        /// <summary>The game's own names for an attack's direction: they are the attacker's, and the log does not reinterpret them.</summary>
        private static string DirectionWord(Agent.UsageDirection direction)
        {
            switch (direction)
            {
                case Agent.UsageDirection.AttackUp:
                    return "AttackUp";
                case Agent.UsageDirection.AttackDown:
                    return "AttackDown";
                case Agent.UsageDirection.AttackLeft:
                    return "AttackLeft";
                case Agent.UsageDirection.AttackRight:
                    return "AttackRight";
                default:
                    return "no direction";
            }
        }

        private static string ContactWord(CombatCollisionResult result, bool isCanceled)
        {
            if (isCanceled)
            {
                return "canceled blow";
            }

            switch (result)
            {
                case CombatCollisionResult.StrikeAgent:
                    return "hit on you";
                case CombatCollisionResult.Blocked:
                    return "block";
                case CombatCollisionResult.Parried:
                    return "parry";
                case CombatCollisionResult.ChamberBlocked:
                    return "chamber block";
                default:
                    return "contact (" + result + ")";
            }
        }

        private void LogAttackTimingFailure(Exception exception)
        {
            // This runs every frame.
            _once.Error("The attack timing log failed (further failures suppressed).", exception);
        }
    }
}
