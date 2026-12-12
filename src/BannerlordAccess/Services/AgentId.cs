using System;
using System.Globalization;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The identity of a person or an animal of a scene among the mod's targets: the
    /// game's own number for the agent (Agent.Index), which stays with it for as long as
    /// it is in the scene. The bracket lists, the nearby list, the sweep and pulses find
    /// someone again by it.
    ///
    /// Written and read back in this one place (round 144): pulses ask for a few people
    /// by their identities many times a second, and the game is then asked by number,
    /// without a name being made for everyone in the scene.
    /// </summary>
    public static class AgentId
    {
        private const string Prefix = "agent:";

        /// <summary>The identity of the agent with this number.</summary>
        public static string Of(int index) => Prefix + index.ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// The game's number in an identity, where it is one that <see cref="Of"/> writes.
        /// False for every other text: the identity of a door, a number written in
        /// another way.
        /// </summary>
        public static bool TryIndex(string? id, out int index)
        {
            index = 0;
            if (id == null || id.Length <= Prefix.Length || !id.StartsWith(Prefix, StringComparison.Ordinal))
            {
                return false;
            }

            // Digits only, and written as Of writes them: no sign, no space, and no
            // nought before another digit.
            if (id[Prefix.Length] == '0' && id.Length > Prefix.Length + 1)
            {
                return false;
            }

            long number = 0;
            for (int at = Prefix.Length; at < id.Length; at++)
            {
                char digit = id[at];
                if (digit < '0' || digit > '9')
                {
                    return false;
                }

                number = number * 10 + (digit - '0');
                if (number > int.MaxValue)
                {
                    return false;
                }
            }

            index = (int)number;
            return true;
        }
    }
}
