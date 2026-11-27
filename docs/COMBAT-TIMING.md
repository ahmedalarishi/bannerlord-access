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

The times are the game's own clock for the scene, read once a frame, so each is exact
to about one frame. The direction and the distance are the ones at the start of the
swing. The code is `Services/AttackTimingTracker` (pure, tested) and its wiring in
`Hooks/AccessMissionBehavior`.

What is wanted: a fight or two against different weapons with the line switched on. The
training field's melee trainer is a good first source, because his attacks come one at
a time.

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
that chain. A sound only at the start of the swing leaves the swing alone. Whether the
second is enough for anything, and how much the first leaves against each kind of
weapon, is what the measured lines will say. Until then nothing about step 5's sounds
is decided.
