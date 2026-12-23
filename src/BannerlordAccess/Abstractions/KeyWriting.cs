namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// What one key of the keyboard writes (round 164), by what is held with it: one character, or
    /// none where the key writes nothing then.
    /// </summary>
    public readonly struct KeyWriting
    {
        public KeyWriting(char? alone, bool isDead, char? withShift, char? withAltGr)
        {
            Alone = alone;
            IsDead = isDead;
            WithShift = withShift;
            WithAltGr = withAltGr;
        }

        /// <summary>What it writes with nothing held.</summary>
        public char? Alone { get; }

        /// <summary>Whether that is an accent which waits for the next letter, such as the circumflex above Tab on a German keyboard.</summary>
        public bool IsDead { get; }

        public char? WithShift { get; }

        /// <summary>With the right Alt, where the layout uses it to write a third character.</summary>
        public char? WithAltGr { get; }

        /// <summary>Whether the key writes the character at all.</summary>
        public bool Has(char character) => Alone == character || WithShift == character || WithAltGr == character;
    }
}
