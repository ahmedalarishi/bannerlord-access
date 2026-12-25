using System;
using System.Collections.Generic;
using System.Globalization;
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
    /// compiler makes for a property. A base of the fake that stands for no game type of its
    /// own is a part of the fake: its members are held to the fake's type too (round 153, where
    /// six game types have the same members and share no type of the game's). A fake that is a
    /// static class stands for a helper of the game's, and its public functions are held to that
    /// one (round 163); on any other fake a static member is the fake's own. A fake that is an enum
    /// is held by its values: the mod reads an enum of the game's as text by a value's name, or as
    /// its number (round 169).
    /// </summary>
    internal static class FakeContract
    {
        private const BindingFlags Declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        private const BindingFlags Kept = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        private const BindingFlags Statics = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;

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

            if (fake.IsEnum)
            {
                problems.AddRange(ValuesUnlikeTheGames(fake, gameType, gameTypeName));
                return problems;
            }

            bool isAHelper = fake.IsAbstract && fake.IsSealed; // a static class
            IEnumerable<MemberInfo> functions = isAHelper ? fake.GetMethods(Statics) : Enumerable.Empty<MemberInfo>();
            IEnumerable<MemberInfo> members = functions.Concat(PartsOf(fake).SelectMany(part => part.GetProperties(Declared).Cast<MemberInfo>()
                .Concat(part.GetFields(Declared))
                .Concat(part.GetFields(Kept).Where(field => field.GetCustomAttribute<CompilerGeneratedAttribute>() == null))
                .Concat(part.GetMethods(Declared).Where(method => !method.IsSpecialName))))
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

        /// <summary>Each value of the fake's enum that the game's does not have, or has under another number.</summary>
        private static IEnumerable<string> ValuesUnlikeTheGames(Type fake, Type gameType, string gameTypeName)
        {
            foreach (FieldInfo value in fake.GetFields(Statics))
            {
                FieldInfo? ofTheGame = gameType.GetField(value.Name, Statics);
                if (ofTheGame == null)
                {
                    yield return $"{fake.Name} has the value {value.Name}, which {gameTypeName} does not have.";
                }
                else if (Number(value) != Number(ofTheGame))
                {
                    yield return $"{fake.Name} numbers {value.Name} {Number(value)}, and {gameTypeName} numbers it {Number(ofTheGame)}.";
                }
            }
        }

        private static long Number(FieldInfo value) => Convert.ToInt64(value.GetRawConstantValue(), CultureInfo.InvariantCulture);

        /// <summary>
        /// The fake, and each base of it among the fakes up to the first that stands for a game
        /// type of its own, which is held to its own type.
        /// </summary>
        private static IEnumerable<Type> PartsOf(Type fake)
        {
            yield return fake;
            for (Type? part = fake.BaseType;
                part != null && part.Assembly == fake.Assembly && part.GetCustomAttribute<StandsForAttribute>() == null;
                part = part.BaseType)
            {
                yield return part;
            }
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
