using System;
using System.Collections.Generic;
using System.Globalization;

namespace BannerlordAccess.Services
{
    /// <summary>Where an attack stands, as the timing needs it.</summary>
    internal enum AttackPhase
    {
        /// <summary>Not attacking.</summary>
        None,

        /// <summary>The weapon is being drawn back or held back: the game's "ready" stages.</summary>
        WindUp,

        /// <summary>The weapon is on its way: the game's "release" stage.</summary>
        Swing,
    }

    /// <summary>
    /// The measuring instrument of the combat study (round 102). Pure: it is fed looks at
    /// the enemies near the player and the game's reports of blows that met the player, and
    /// gives back one line for each attack: how long the wind-up took, and how long the
    /// swing took until it landed, was blocked, or ended in the air.
    ///
    /// Why it exists: how late a sound for an incoming attack may be depends on these
    /// times. The game's code gives the stages and the game's data the speed multipliers,
    /// but the animations' own lengths are inside its binary assets. So the times are
    /// measured where they happen. It runs only when settings.txt asks for it
    /// (<see cref="ModSettings.LogAttackTiming"/>), and it only writes into the log.
    ///
    /// Since round 103, from what the first fight with it showed: the rest of a swing
    /// after its blow has landed is not counted as a second attack, and each line carries
    /// the game's own measure of whether the attack was meant for the player
    /// (<see cref="AttackThreat"/>), at the start of the wind-up and at the start of the
    /// swing. Almost half of the attacks near the player in that fight reached nobody or
    /// someone else; the measure is what will tell them apart.
    /// </summary>
    internal sealed class AttackTimingTracker
    {
        /// <summary>
        /// A blow is reported by the game in the same frame its swing ends, or the next. A
        /// swing that has ended waits this long for that report before it counts as a miss.
        /// </summary>
        internal const float ContactGraceSeconds = 0.3f;

        private readonly Dictionary<int, Attack> _attacks = new Dictionary<int, Attack>();
        private readonly List<int> _gone = new List<int>();

        /// <summary>
        /// One look at one enemy. A line comes back when an attack of theirs has ended
        /// without touching the player: a wind-up given up, or a swing into the air.
        /// </summary>
        /// <param name="describe">Who this is and what they hold. Asked once for each attack, not at every look.</param>
        /// <param name="threat">The game's measure of the attacker at this look, when it was taken.</param>
        public string? Observe(int attacker, AttackPhase phase, string direction, float meters, float now, Func<int, string> describe, AttackThreat threat = default)
        {
            if (!_attacks.TryGetValue(attacker, out Attack? attack))
            {
                if (phase == AttackPhase.None)
                {
                    return null;
                }

                attack = new Attack();
                _attacks[attacker] = attack;
            }

            // The weapon carries on through after its blow has landed: that is still the
            // same swing, already reported. (A new swing that follows it without a single
            // look at a wind-up in between would be taken for it; wind-ups last a quarter
            // of a second and more, so a look falls into every one of them.)
            if (attack.BlowLanded)
            {
                if (phase == AttackPhase.Swing)
                {
                    return null;
                }

                attack.BlowLanded = false;
            }

            string? ended = null;

            // A swing that ended a while ago and that no blow was reported for.
            if (attack.Phase == AttackPhase.None && attack.SwingEndedAt >= 0 && (phase != AttackPhase.None || now - attack.SwingEndedAt > ContactGraceSeconds))
            {
                ended = attack.EndedInTheAir();
                attack.Clear();
            }

            switch (phase)
            {
                case AttackPhase.WindUp:
                    if (attack.Phase == AttackPhase.Swing)
                    {
                        // Straight from one swing into the next wind-up.
                        attack.SwingEndedAt = now;
                        ended = attack.EndedInTheAir();
                        attack.Clear();
                    }

                    if (attack.Phase != AttackPhase.WindUp)
                    {
                        attack.Phase = AttackPhase.WindUp;
                        attack.Who = describe(attacker);
                        attack.WindUpAt = now;
                        attack.ThreatAtWindUp = threat;
                    }

                    attack.Direction = direction;
                    attack.Meters = meters;
                    break;

                case AttackPhase.Swing:
                    if (attack.Phase != AttackPhase.Swing)
                    {
                        if (attack.Phase != AttackPhase.WindUp)
                        {
                            attack.Who = describe(attacker);
                            attack.WindUpAt = -1; // the wind-up fell between two looks, or there was none
                        }

                        attack.Phase = AttackPhase.Swing;
                        attack.SwingAt = now;
                        attack.Direction = direction;
                        attack.Meters = meters;
                        attack.ThreatAtSwing = threat;
                    }

                    break;

                default:
                    if (attack.Phase == AttackPhase.WindUp)
                    {
                        ended = attack.Line($"wind-up given up after {Milliseconds(now - attack.WindUpAt)} ms");
                        attack.Clear();
                    }
                    else if (attack.Phase == AttackPhase.Swing)
                    {
                        attack.Phase = AttackPhase.None;
                        attack.SwingEndedAt = now;
                    }

                    break;
            }

            return ended;
        }

        /// <summary>
        /// The game reports that this attacker's blow met the player. The attack's line
        /// comes back, with <paramref name="outcome"/> as what it met ("hit on you",
        /// "block"). Null when no swing of theirs was being timed.
        /// </summary>
        public string? OnContact(int attacker, string outcome, float now)
        {
            if (!_attacks.TryGetValue(attacker, out Attack? attack)
                || (attack.Phase != AttackPhase.Swing && attack.SwingEndedAt < 0))
            {
                return null;
            }

            string swing = $"swing {Milliseconds(now - attack.SwingAt)} ms to the {outcome}";
            string line = attack.WindUpAt < 0
                ? attack.Line("wind-up not seen, " + swing)
                : attack.Line($"wind-up {Milliseconds(attack.SwingAt - attack.WindUpAt)} ms, {swing}, {Milliseconds(now - attack.WindUpAt)} ms in all");
            bool stillSwinging = attack.Phase == AttackPhase.Swing;
            attack.Clear();
            attack.BlowLanded = stillSwinging;
            return line;
        }

        /// <summary>Forgets every attacker that the last round of looks did not see: gone from reach, or down.</summary>
        public void KeepOnly(ICollection<int> seen)
        {
            _gone.Clear();
            foreach (int attacker in _attacks.Keys)
            {
                if (!seen.Contains(attacker))
                {
                    _gone.Add(attacker);
                }
            }

            foreach (int attacker in _gone)
            {
                _attacks.Remove(attacker);
            }
        }

        private static string Milliseconds(float seconds)
        {
            return ((int)Math.Round(seconds * 1000f)).ToString(CultureInfo.InvariantCulture);
        }

        private static string TwoPlaces(float value) => value.ToString("F2", CultureInfo.InvariantCulture);

        private sealed class Attack
        {
            public AttackPhase Phase;
            public string Who = string.Empty;
            public string Direction = string.Empty;
            public float Meters;
            public float WindUpAt = -1;
            public float SwingAt = -1;
            public float SwingEndedAt = -1;
            public AttackThreat ThreatAtWindUp;
            public AttackThreat ThreatAtSwing;

            /// <summary>The swing's blow has been reported and the swing is still going: its follow-through.</summary>
            public bool BlowLanded;

            public string Line(string what)
            {
                return $"Attack timing: {Who}, {Direction}: {what}, {Meters.ToString("F1", CultureInfo.InvariantCulture)} m away{Threat()}.";
            }

            /// <summary>The game's measure, where it was taken: its value at each stage, and its three factors at the later one.</summary>
            private string Threat()
            {
                if (!ThreatAtWindUp.IsKnown && !ThreatAtSwing.IsKnown)
                {
                    return string.Empty;
                }

                AttackThreat later = ThreatAtSwing.IsKnown ? ThreatAtSwing : ThreatAtWindUp;
                string values = ThreatAtWindUp.IsKnown && ThreatAtSwing.IsKnown
                    ? $"{TwoPlaces(ThreatAtWindUp.Value)} at the wind-up and {TwoPlaces(ThreatAtSwing.Value)} at the swing"
                    : ThreatAtSwing.IsKnown ? $"{TwoPlaces(ThreatAtSwing.Value)} at the swing" : $"{TwoPlaces(ThreatAtWindUp.Value)} at the wind-up";
                return $", threat {values} (in front {TwoPlaces(later.InFront)}, near {TwoPlaces(later.Near)}, facing {TwoPlaces(later.Facing)})";
            }

            public string EndedInTheAir()
            {
                string swing = $"swing ended after {Milliseconds(SwingEndedAt - SwingAt)} ms without reaching you";
                return WindUpAt < 0
                    ? Line("wind-up not seen, " + swing)
                    : Line($"wind-up {Milliseconds(SwingAt - WindUpAt)} ms, {swing}");
            }

            public void Clear()
            {
                Phase = AttackPhase.None;
                WindUpAt = -1;
                SwingAt = -1;
                SwingEndedAt = -1;
                ThreatAtWindUp = default;
                ThreatAtSwing = default;
                BlowLanded = false;
            }
        }
    }
}
