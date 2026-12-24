namespace BannerlordAccess.Narration
{
    /// <summary>
    /// One check that a check start asks for (tools\smoke-start.ps1). It runs at the main menu
    /// without a key press: it opens a screen of the mod's own, writes what it finds into the
    /// log, and closes the screen again. <see cref="ChecksAtStart"/> runs the asked ones one
    /// after another.
    /// </summary>
    internal interface ICheckAtStart
    {
        /// <summary>Its name in the log, as the script's switch has it.</summary>
        string Name { get; }

        /// <summary>The variable that asks for it: the script sets it to 1 for the game it starts.</summary>
        string Variable { get; }

        /// <summary>Whether it was begun and has nothing left to do.</summary>
        bool IsOver { get; }

        /// <summary>Begins it. Its steps follow in <see cref="Tick"/>.</summary>
        void Start();

        /// <summary>One frame of it.</summary>
        void Tick();
    }
}
