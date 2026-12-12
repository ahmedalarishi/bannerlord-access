using System.Collections.Generic;
using BannerlordAccess.Services;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Riderless horses and other mounts as "Mounts" navigation targets (round 95): a
    /// horse has to be found and walked to before the nearby list can offer "Mount". A
    /// mount with a rider is not listed (the game lets nobody else take it), and neither
    /// is the player's own while they ride it. Named by the game's own name for the animal
    /// (the horse item's name). Radius-limited. Re-queries live per call.
    ///
    /// Round 97, from the field ("Reached Rouncey." at 1.8 meters, then nothing to
    /// interact with). Decompile- and data-verified, v1.5.7:
    /// Agent.CanReachAgent mounts within GetInteractionDistanceToUsable = 1.75 meters
    /// between the two positions, and a horse's position is its middle. Its body capsule
    /// (monsters.xml) reaches 1.0 + 0.4 meters forward and a person's is 0.37 wide, so a
    /// player who walks straight at its head is stopped 1.77 meters away: out of reach
    /// for good. From the side the bodies meet at 0.77. So the target is walked to at
    /// the horse's side, the nearer one; it is "reached" when the game's own test
    /// passes; and the facing key turns to the body, where the game's focus ray can hit
    /// it. A horse that is close and still out of reach is explained by the nearby list.
    /// </summary>
    public sealed class MountNavTargetSource : IMissionNavTargetSource, INavTargetCategories
    {
        /// <summary>The one category of this source's targets. A look that does not want it passes the source by.</summary>
        private const string Category = NavTargetCategories.Mounts;

        private const float MaxDistanceMeters = 75f;

        /// <summary>Room between the two bodies at the mounting spot, in meters.</summary>
        private const float StandClearMeters = 0.25f;

        /// <summary>How far to the animal's right a player must be before its right side is the nearer one.</summary>
        private const float LeanToTheLeftMeters = 0.3f;

        /// <summary>Every riderless animal is under "Mounts".</summary>
        public IReadOnlyList<string> Categories { get; } = new[] { Category };

        public void Collect(List<NavTarget> into)
        {
            Mission? mission = Mission.Current;
            Agent? player = Agent.Main;
            if (mission == null || player == null)
            {
                return;
            }

            Vec3 playerPosition = player.Position;
            bool onFoot = player.MountAgent == null;
            foreach (Agent agent in mission.Agents)
            {
                if (agent == null || !agent.IsMount || !agent.IsActive() || agent.RiderAgent != null)
                {
                    continue;
                }

                Vec3 position = agent.Position;
                float metersSquared = position.DistanceSquared(playerPosition);
                if (metersSquared > MaxDistanceMeters * MaxDistanceMeters)
                {
                    continue;
                }

                string name = string.IsNullOrWhiteSpace(agent.Name) ? "Mount" : agent.Name;
                Vec2 forward = agent.GetMovementDirection();
                Vec2 left = forward.LeftVec();

                // Beside the animal, on the player's side of it, clear of both bodies. A
                // player coming straight along its length is sent to its left, the side riders
                // mount from by custom, and stays sent there: without that lean, the spot
                // would jump from side to side with every step near the middle line.
                float aside = agent.Monster.BodyCapsuleRadius + player.Monster.BodyCapsuleRadius + StandClearMeters;
                float leftOfIt = Vec2.DotProduct(playerPosition.AsVec2 - position.AsVec2, left);
                float side = leftOfIt >= -LeanToTheLeftMeters ? aside : -aside;
                Vec2 spot = position.AsVec2 + side * left;

                // The middle of its body, as the game's own collision data places it.
                Vec3 front = agent.Monster.BodyCapsulePoint1;
                Vec3 back = agent.Monster.BodyCapsulePoint2;
                Vec2 body = position.AsVec2 + ((front.y + back.y) / 2f) * forward;
                float bodyHeight = position.z + (front.z + back.z) / 2f;

                // A rider cannot take a second mount; for them a horse is only a place.
                bool? inReach = onFoot ? player.CanReachAgent(agent) : (bool?)null;
                into.Add(new NavTarget(
                    AgentId.Of(agent.Index),
                    name,
                    spot.x, spot.y, position.z,
                    Category,
                    inReach: inReach,
                    facePoint: (body.x, body.y, bodyHeight)));
            }
        }
    }
}
