namespace BannerlordAccess.Audio
{
    /// <summary>
    /// A number that is worked out from a thing's identity alone: more than nothing, at
    /// the most one. Pulses take two such numbers of everyone: the share of their first
    /// period after which they start (<see cref="PulseBeat"/>), and where their own pace
    /// lies around the calm one (<see cref="PulsePace"/>).
    ///
    /// It is worked out by a rule of the mod's own, so it is the same on every machine
    /// and a test can name it. The runtime's own number for a text differs between
    /// machines.
    ///
    /// It is the FNV-1a hash of the identity's characters with the finishing steps of
    /// MurmurHash3. Without the finish, identities that differ in their last digit get
    /// nearly the same number, and a group of people who came into a scene together
    /// would begin together; a test holds that.
    /// </summary>
    internal static class IdentityShare
    {
        /// <param name="purpose">
        /// What the number is for, where a thing needs a second one that has nothing to
        /// do with its first: the word is hashed after the identity. Two people whose
        /// plain numbers are nearly the same then have numbers for a purpose that are as
        /// far apart as any two people's; a test holds that. Left out or empty: the
        /// plain number.
        /// </param>
        public static double Of(string id, string? purpose = null)
        {
            unchecked
            {
                uint hash = 2166136261;
                hash = Mixed(hash, id);
                hash = Mixed(hash, purpose);

                hash ^= hash >> 16;
                hash *= 0x85EBCA6B;
                hash ^= hash >> 13;
                hash *= 0xC2B2AE35;
                hash ^= hash >> 16;
                return (hash + 1.0) / 4294967296.0;
            }
        }

        private static uint Mixed(uint hash, string? text)
        {
            unchecked
            {
                foreach (char character in text ?? string.Empty)
                {
                    hash ^= character;
                    hash *= 16777619;
                }

                return hash;
            }
        }
    }
}
