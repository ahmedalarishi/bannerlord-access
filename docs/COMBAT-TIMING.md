# Combat timing: what a sound for an incoming attack has to work with

This is the combat study of the sound engine's plan (step 1b, for step 5). The question:
how late may a sound be that says "an attack is coming at you", and what in the game
tells the mod that one is coming at all.

Everything here is read from the game at v1.5.7: its decompiled code and its data
files. Nothing is taken from guides or from memory. What could not be read is said so,
and the last part is how it gets measured instead.

## An attack, as the game's code names it

A character's fighting action runs on action channel 1 and has a stage
(`Agent.ActionStage`, read with `Agent.GetCurrentActionStage(1)`):

- **AttackReady** and **AttackQuickReady**: the weapon is drawn back, or held back.
  This is the wind-up.
- **AttackRelease**: the weapon is on its way. This is the swing.
- **Defend** and **DefendParry**: blocking.

With the stage comes a direction (`Agent.GetCurrentActionDirection(1)`, an
`Agent.UsageDirection`): AttackUp, AttackDown, AttackLeft, AttackRight. The names are
the attacker's own. `Agent.GetCurrentActionProgress(1)` says how far the action has
come, from 0 to 1.

When a blow meets something, every mission behavior is told through
`OnMeleeHit(attacker, victim, isCanceled, collisionData)`. The collision data names the
outcome (`CombatCollisionResult`): StrikeAgent (it landed), Blocked, Parried,
ChamberBlocked, HitWorld.

## Who is attacking the player: the game's own rule

The game already answers this question for its block assistance, the option "Control
Block Direction: Auto" that the player guide recommends. The rule is
`GetBlockDirection` in SandBox's `SandboxAutoBlockModel`; the custom battle model is the
same code, line for line.

For every human enemy whose stage is AttackReady, AttackQuickReady or AttackRelease, it
multiplies three numbers, each cut to the range from 0 to 1:

- **In front of the player.** The cosine of the angle between where the player looks and
  where the enemy stands, plus 0.8. Full from about 78 degrees off the look inward, and
  falling to nothing at about 143 degrees. An enemy straight behind counts for nothing.
- **Near.** One divided by the distance plus half a meter. Full at half a meter, half at
  one and a half meters, a quarter at three and a half. There is no cut-off distance.
- **Facing the player.** Half, minus the cosine of the angle between where the enemy
  looks and the line from the player to the enemy. Full when the enemy looks within 60
  degrees of straight at the player, nothing from 120 degrees.

The enemy with the largest product decides the direction the game blocks in.

What this gives the mod:

- A rule for "an attack aimed at the player" that is the game's own, not invented.
- The fade the user asked for in the plan (answer 4: cues follow sight, fade toward the
  edge, nothing for a foe straight behind) already has numbers in the game: the first
  factor. The game's own assistance reaches further around than the picture does, to
  about 143 degrees.
- With the block direction on Auto, the player's task is the simplest there is: hold
  the block key. The sound does not have to say from which side the blow comes for the
  block to work. It has to say that one is coming, and in time.

## What the game's files say about speed

Native's `native_parameters.xml`, under "combat related". The names and the values are
the game's. What each one does exactly is in the game's native code, which cannot be
read, so the meanings given here are what the names say and no more:

- `ready_speed_multiplier` 2.2 and `release_speed_multiplier` 1.2: wind-ups are sped
  up more than swings.
- `defend_speed_multiplier` 3.2: raising a block is sped up most of all.
- `min_anim_weight_for_defend` 0.15: a block seems to count early in its own motion.
- `minimum_defend_duration` 0.25: a block lasts a quarter of a second at least.
- `min_ready_anim_weight_for_launching_heavy_attack` 0.5 and
  `min_ready_anim_weight_for_quick_attack` 0.95: how far a wind-up must have come for
  the two kinds of swing.
- `added_animation_duration_for_blocked_attacks` 0.095 and `stun_period_bounce` 0.338:
  what a blocked attacker loses, in seconds.

In the code, `SandboxAgentStatCalculateModel` sets every human's `SwingSpeedMultiplier`
and `ThrustOrRangedReadySpeedMultiplier` to 0.93 and then applies the weapon and the
skills.

How long an enemy holds a wind-up before swinging is in `AgentStatCalculateModel`
(`SetAiRelatedProperties`): `AIHoldingReadyMaxDuration` is a quarter of a second for the
lowest melee level the model computes and falls to nothing at half the top level and
above. By its name, a skilled enemy swings as soon as the wind-up allows it.

## What the files do not say

The animations' own lengths. `action_sets.xml` maps each action to an animation by
name, and `prebaked_animations.xml` holds bone positions for some of them, but how many
seconds a wind-up or a swing lasts is inside the game's binary assets. Multipliers
without the lengths they multiply give no times.

So the times that matter are not known from reading:

- from the start of a wind-up to the start of the swing;
- from the start of the swing to the moment it lands;
- how both change with the weapon.

## How the times get measured

The mod has a measuring instrument for this, off by default. One line in
`Modules\BannerlordAccess\settings.txt` switches it on:

```
LogAttackTiming=true
```

While it is on, the mod looks at the enemies within seven meters of the player every
frame, the way the game's own rule does, and writes one line into its log for each of
their attacks. Nothing is spoken and nothing in the game changes.

- A blow that met the player:
  `Attack timing: Looter, One Handed Axe, AttackLeft: wind-up 310 ms, swing 190 ms to the hit on you, 500 ms in all, 1.6 m away.`
  The end reads "to the block", "to the parry" or "to the chamber block" when the blow
  was stopped.
- A swing into the air, or at someone else:
  `... wind-up 300 ms, swing ended after 300 ms without reaching you, 1.6 m away.`
- A wind-up that was given up:
  `... wind-up given up after 450 ms, 1.6 m away.`
- "wind-up not seen" stands where the swing was the first thing seen of an attack.
- Since round 103 each line ends with the game's own measure of whether the attack was
  meant for the player, the rule of the section above as numbers:
  `..., 1.1 m away, threat 0.30 at the wind-up and 0.61 at the swing (in front 1.00, near 0.63, facing 0.98).`
  The two values are the three factors multiplied, taken when the wind-up began and when
  the swing began; the three factors in brackets are those of the later moment. The
  measure is `Services/AttackThreat` (pure, tested against the rule's angles and
  distances).
- After the threat comes whom the attacker was after, asked of the game directly
  (`Agent.GetTargetAgent`, the target of a fighter the game steers itself):
  `..., target: you.`, `target: someone else.` or `target: nobody.`, and both when it
  changed: `target: someone else at the wind-up, you at the swing.`
- A rider is named as one: `Vlandian Light Cavalry, mounted, One Handed Polearm, ...`.

The times are the game's own clock for the scene, read once a frame, so each is exact
to about one frame. The direction and the distance are the ones at the start of the
swing. The code is `Services/AttackTimingTracker` (pure, tested) and its wiring in
`Hooks/AccessMissionBehavior`.

Where to fight for it. An arena practice gives attacks as fighters really make them. In
the training field, the first melee trainer (the one who calls out "block left") holds
each blow back by script until the tutorial lets it go, so his wind-ups are long by
design; his swings are real. The two trainers of the advanced melee part fight freely.

## The first fight: an arena practice (round 103)

One session with practice weapons against Vlandian arena fighters, most of them with
one-handed swords: 118 lines.

- 46 blows were measured.
- 39 attacks near the player reached nobody, or someone else. An arena practice is a
  fight of all against all, and the instrument listens seven meters around.
- 7 wind-ups were given up, five of them after a single frame.
- 26 lines were the instrument's own fault: after a blow landed, the rest of the same
  swing was counted as a second attack with "wind-up not seen". All 26 followed a
  blow of the same fighter. Fixed since: a blow's follow-through is not an attack.

The times, for the 46 blows. Each line gives five figures in
seconds: the shortest, the one a quarter of the blows stayed under, the one half of
them stayed under, the one a quarter went over, and the longest.

- The wind-up, as seen: 0.24, 0.42, 0.50, 0.51 and 0.60.
- The swing, to the blow: 0.16, 0.41, 0.43, 0.48 and 0.61.
- The whole attack: 0.55, 0.87, 0.92, 0.96 and 1.11.

By weapon, the swing to the blow: one-handed sword 0.36 to 0.52 seconds, half of them
under 0.43 (37 blows); two-handed polearm 0.47 to 0.56, half under 0.54 (5 blows);
one-handed polearm about 0.59 (4 blows, one of them an odd 0.16). The blows began 1.1
to 2.8 meters away, most of them under 1.6.

What the numbers say:

- **The wind-up as seen is the drawing back plus the holding.** 36 of the 85 wind-ups
  seen lasted between 0.50 and 0.55 seconds, and only 8 less than 0.35. That fits the
  game's rule that an enemy holds a drawn weapon for a quarter of a second at most, and
  less the better they fight: a drawing back of about a quarter of a second, then a
  hold of up to another quarter. Better fighters than an arena's will hold less, so
  their wind-ups will be nearer the short end.
- **A sound at the start of the wind-up leaves about nine tenths of a second**, and
  six tenths at the least in this fight. That is room for the whole chain of the next
  section.
- **A sound only at the start of the swing leaves about four tenths**, and little more
  than a third for the fastest swords. After the sound's own delay and a person's fifth
  of a second, about a sixth of a second is left for the block to rise. Possible, and
  too tight to be the only warning.
- **Almost half of the attacks nearby were not for the player.** A sound for every
  wind-up within reach would cry wolf. The game's own rule is the filter, and since
  this fight the instrument writes its value beside each attack, so that the next
  fight shows which values belong to blows that arrive.

What one fight cannot say: other weapons (axes, maces, two-handed swords, spears held
by better troops), fighters who hold their blows less, mounted attackers, and how fast
the player's own block rises.

## The second fight: the threat measure tried (round 104)

Another arena practice, with the fixed instrument: 80 lines, no warning.

- 39 blows were measured.
- 33 attacks reached nobody, or someone else. 5 wind-ups were given up.
- 3 lines read "wind-up not seen", each for a fighter exactly seven meters away: someone
  who came into the instrument's reach in the middle of a swing. No blow's follow-through
  was counted any more.

The times agree with the first fight. The wind-up as seen: half under 0.51 seconds. The
swing to the blow, by weapon: one-handed polearms 0.44 to 0.66 seconds, half under 0.56
(22 blows); one-handed swords 0.38 to 0.49, half under 0.45 (10 blows); two-handed
polearms 0.42 to 0.55, half under 0.53 (7 blows). The whole attack: half under 1.03
seconds, the shortest 0.69. Both fights together: 85 blows.

What the threat measure did:

- **It was zero for some of the blows that landed.** In each of them the "in front"
  factor was zero: the attacker stood behind the player, more than about 143 degrees
  off the player's look, faced them, and hit. The game's block assistance does not
  count such an attacker, because a block cannot stop a blow from behind.
- **It was high for blows that fell short.** A sword swing from 1.1 meters straight
  ahead that reached nobody had 0.60, as much as any blow that landed.
- So it does not sort the blows. With "0.25 or more at the wind-up" as the test, 19 of
  the 39 landed blows pass, and 8 of the 33 others.
- What did differ is the distance: the blows that landed began 1.1 to 2.8 meters away,
  half of them under 1.9; of the others, half began beyond 3.7 meters.

What follows:

- The measure answers "would the game's block assistance see this attacker". It does
  not answer "is this blow meant for me". That question is now asked of the game
  directly: the log says whom each attacker was after. The next fight shows whether
  that sorts the blows.
- The plan's rule for the warning sounds is that they follow sight: full in view, fading
  toward the edge, nothing for a foe straight behind. In this fight that rule would have
  left some of the blows that landed without a warning. A sighted player does not see
  those blows coming either. This is a fact to weigh when step 5 is designed, not a
  decision made here.

## The third fight: the attacker's target sorts the blows (round 105)

A third arena practice, with the target on each line: 66 lines, no warning.

- 39 blows were measured.
- 14 attacks reached nobody, or someone else. 12 wind-ups were given up, 7 of them
  within two frames (9 to 20 milliseconds). 1 line read "wind-up not seen", at seven
  meters.
- The times agree with the first two fights: the wind-up as seen, half under 0.51
  seconds; the swing to the blow, half under 0.46; the whole attack, half under 0.96,
  the shortest 0.65. All three fights together: 124 blows.

What the target did:

- **37 of the 39 blows measured came from an attacker whose target was the player**
  when the wind-up began. The other two were aimed at someone else and caught the
  player in their arc.
- Of the 14 attacks that reached nobody, 8 had the player as their target (a swing
  that fell short, or the player had moved) and 6 someone else.
- Of the 12 wind-ups given up, 11 had the player as their target.
- "Nobody" did not occur: the game names a target for a fighter who winds up.
- A target changed between the wind-up and the swing in one line of the 66.

As a gate for the warning sounds, "the attacker's target is the player when the wind-up
begins":

- lets through 56 attacks: 37 that landed, 8 that fell short, 11 that were given up;
- holds back 9: 6 that were for someone else, 1 given up, and the 2 that caught the
  player by accident.
- So two warnings in three are followed by a blow, and 95 percent of the blows have had
  a warning. The seven wind-ups given up within two frames would each be a false
  warning; waiting three frames (about 30 milliseconds of the 900) before the sound
  removes them.

The threat measure once more, beside it: zero at the wind-up for 10 of the 39 blows
that landed and still zero at the swing for 7 (attackers behind the player's look), and
under 0.25 at the wind-up for 22. It stays what round 104 found: the block assistance's
question, not the warning's. Blows began behind the player's look in this fight and
in the second, the two fights where it was
written down.

What follows:

- The gate for step 5 is the attacker's target, asked of the game at the wind-up
  (`Agent.GetTargetAgent()`), with a wait of a few frames before the sound. The threat
  measure's three factors stay on the line as what a sound could say about the attack:
  how near, and whether it comes from in front.
- The plan's rule that warning sounds follow sight is the user's to keep or change:
  blows can begin behind the player's look.
- Not seen yet: riders (no line said "mounted": the arena's cavalry fights on foot), a
  battle with formations, and ranged attacks, which the instrument reads as attacks
  with "no direction".

## What the numbers will be held against

A sound reaches the ear and then the hand after:

- one frame of the game, until the mod sees the stage change;
- one mixing block of the sound library, 10 milliseconds on the development machine;
- the sound card's own buffer, and a headset's own delay (wired: next to nothing);
- the time a person needs to answer a sound they were waiting for with one key. The
  figure usually given for that is around a fifth of a second; the hearing quiz of step
  1c can measure a player's own;
- the block's own rise, which the files make the fastest motion of all.

A sound at the start of the wind-up leaves the whole wind-up and the whole swing for
that chain. A sound only at the start of the swing leaves the swing alone. The first
fight's numbers are in the section above: about nine tenths of a second for the first,
about four tenths for the second. So the warning belongs at the wind-up, with the
swing's start as a second, sharper sign at most. Which attacks get a warning at all is
answered by the third fight: those whose attacker has the player as its target. Step
5's sounds themselves are still to be designed.
