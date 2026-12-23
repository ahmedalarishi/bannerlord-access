namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// What Windows answers about one layout of the keyboard (round 164): four questions, each a
    /// function of Windows as Microsoft documents it. What the answers mean is
    /// Services/KeyboardTableReader.cs, so that it can be tested for keyboards nobody here has.
    /// </summary>
    public interface IKeyboardTables
    {
        /// <summary>The code of the key at a place, and 0 where the layout has none (MapVirtualKeyEx).</summary>
        /// <param name="place">The scan code. A key that sends a second code before its own has 0xE000 added.</param>
        uint CodeAt(uint place);

        /// <summary>The character that a code stands for with nothing held, 0 for none, and the highest bit where it is an accent that waits (MapVirtualKeyEx).</summary>
        uint CharacterOf(uint code);

        /// <summary>The code of the key that writes a character, in the byte above it what has to be held, and -1 where no key writes it (VkKeyScanEx).</summary>
        short CodeThatWrites(char character);

        /// <summary>
        /// What a key writes with others held (ToUnicodeEx). An accent that the player has typed
        /// waits in the same function: it stands before the key's own character then.
        /// </summary>
        /// <returns>How many characters it writes; less than 0 for an accent that waits.</returns>
        int Written(uint code, uint place, byte[] held, char[] written);
    }
}
