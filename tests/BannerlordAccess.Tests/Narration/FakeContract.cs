using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BannerlordAccess.Tests.Fakes;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What is wrong with a fake that stands for a game type (round 116): a game type that is
    /// not in the game, or a member of the fake that the type and its base types do not have.
    /// That is every public member, and every private field: the mod reads some of the game's
    /// private fields, such as a tooltip's content. A property or a field of the fake may be
    /// either of the two on the game's side, since the mod's reads fall back from one to the
    /// other. A member marked as only in the fake is passed over, and so is a field the
    /// compiler makes for a property.
    /// </summary>
    internal static class FakeContract
    {
        private const BindingFlags Declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        private const BindingFlags Kept = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        private const BindingFlags Every =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        public static IReadOnlyList<string> ProblemsOf(Type fake, Func<string, Type?> findGameType)
        {
            var problems = new List<string>();
            string gameTypeName = fake.GetCustomAttribute<StandsForAttribute>()!.GameType;
            Type? gameType = findGameType(gameTypeName);
            if (gameType == null)
            {
                problems.Add($"{fake.Name} stands for {gameTypeName}, which is not in the game.");
                return problems;
            }

            IEnumerable<MemberInfo> members = fake.GetProperties(Declared).Cast<MemberInfo>()
                .Concat(fake.GetFields(Declared))
                .Concat(fake.GetFields(Kept).Where(field => field.GetCustomAttribute<CompilerGeneratedAttribute>() == null))
                .Concat(fake.GetMethods(Declared).Where(method => !method.IsSpecialName))
                .Where(member => member.GetCustomAttribute<OnlyInTheFakeAttribute>() == null);

            foreach (MemberInfo member in members)
            {
                bool wantsMethod = member is MethodInfo;
                if (!Has(gameType, member.Name, wantsMethod))
                {
                    problems.Add($"{fake.Name} carries {(wantsMethod ? "the method" : "the member")} {member.Name}, which {gameTypeName} does not have.");
                }
            }

            return problems;
        }

        private static bool Has(Type gameType, string name, bool method)
        {
            for (Type? type = gameType; type != null; type = BaseOf(type))
            {
                foreach (MemberInfo found in type.GetMember(name, Every))
                {
                    bool isMethod = found.MemberType == MemberTypes.Method;
                    bool isValue = found.MemberType == MemberTypes.Property || found.MemberType == MemberTypes.Field;
                    if (method ? isMethod : isValue)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>The base type, or null where the game names an assembly it does not ship.</summary>
        private static Type? BaseOf(Type type)
        {
            try
            {
                return type.BaseType;
            }
            catch (FileNotFoundException)
            {
                return null;
            }
        }
    }
}
