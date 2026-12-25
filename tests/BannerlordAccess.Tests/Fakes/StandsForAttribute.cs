using System;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The game type a fake stands for (round 116). The fakes of view models carry the game's
    /// own member names, so a screen's builder runs over them with its real reflection code.
    /// The contract test holds every public member of a marked fake, and every private field,
    /// to that game type: a fake can only carry names the type has, so a builder whose tests
    /// pass reads the game's own names, and a game update that takes one away fails there. A
    /// marked enum is held by its values, their names and their numbers.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Enum, Inherited = false)]
    internal sealed class StandsForAttribute : Attribute
    {
        public StandsForAttribute(string gameType)
        {
            GameType = gameType;
        }

        /// <summary>The game type's full name, a generic one with its arity: "SelectorVM`1".</summary>
        public string GameType { get; }
    }

    /// <summary>A member of a fake that the game's type does not have: something a test counts or sets.</summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Method | AttributeTargets.Field, Inherited = false)]
    internal sealed class OnlyInTheFakeAttribute : Attribute
    {
    }
}
