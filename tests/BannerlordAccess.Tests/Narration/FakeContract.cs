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
    /// private fields, such as a tooltip's content. It also calls some of the game's private
    /// methods by a name written as text. So any other member of the fake is held where the mod
    /// writes its name as text, and where it does not the member is a helper of the fake's own
    /// (round 178). A method is held by its name and by how many things it takes: the mod calls
    /// it by name and hands it as many. A property or a field of the fake may be
    /// either of the two on the game's side, since the mod's reads fall back from one to the
    /// other. A member marked as only in the fake is passed over, and so is a field the
    /// compiler makes for a property. A base of the fake that stands for no game type of its
    /// own is a part of the fake: its members are held to the fake's type too (round 153, where
    /// six game types have the same members and share no type of the game's). A fake that is a
    /// static class stands for a helper of the game's, and its public functions are held to that
    /// one (round 163); on any other fake a static member is the fake's own. A fake that is an enum
    /// is held by its values: the mod reads an enum of the game's as text by a value's name, or as
    /// its number (round 169). A member that gives another marked fake, or a list of one, has to give
    /// that one's game type in the game as well: the next name of a joined name is read from there
    /// (round 169). What the game keeps private on a base type does not count as a member of the type:
    /// a read by name does not see it there (round 169). A part of the fake may have it where it is
    /// private too, as a fake that is built like the game's type hides it the same way.
    /// </summary>
    internal static class FakeContract
    {
        private const BindingFlags Declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        private const BindingFlags Kept = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        private const BindingFlags Statics = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private const BindingFlags Every =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        /// <param name="fake">The marked fake.</param>
        /// <param name="findGameType">A type of the game's by its full name, or null.</param>
        /// <param name="isWrittenAsText">Whether the mod writes a name as text. Left out, it writes none.</param>
        public static IReadOnlyList<string> ProblemsOf(Type fake, Func<string, Type?> findGameType, Func<string, bool>? isWrittenAsText = null)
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
                .Concat(part.GetMethods(Declared).Where(method => !method.IsSpecialName))
                .Concat(part.GetMembers(Kept).Where(hidden => hidden is MethodInfo or PropertyInfo && isWrittenAsText?.Invoke(hidden.Name) == true))))
                .Where(member => member.GetCustomAttribute<OnlyInTheFakeAttribute>() == null);

            foreach (MemberInfo member in members)
            {
                bool wantsMethod = member is MethodInfo;
                MemberInfo? ofTheGame = Find(gameType, member.Name, wantsMethod);
                if (ofTheGame == null)
                {
                    problems.Add($"{fake.Name} carries {(wantsMethod ? "the method" : "the member")} {member.Name}, which {gameTypeName} does not have. Mark it OnlyInTheFake where it is the fake's own. Where the mod asks for it, look what the game has in its place.");
                }
                else if (member is MethodInfo called && Find(gameType, member.Name, method: true, called.GetParameters().Length) == null)
                {
                    problems.Add($"{fake.Name} has a {member.Name} that takes {called.GetParameters().Length}, and no method of that name on {gameTypeName} takes as many.");
                }
                else if ((member.DeclaringType == fake || !IsPrivate(member)) && ofTheGame.DeclaringType != gameType && IsPrivate(ofTheGame))
                {
                    problems.Add($"{fake.Name} lets a read see {member.Name}, and the game keeps it private on {ofTheGame.DeclaringType!.Name}, a base of {gameTypeName}.");
                }
                else if (!wantsMethod && LeadsElsewhere(member, ofTheGame, findGameType) is { } elsewhere)
                {
                    problems.Add($"{fake.Name} leads by {member.Name} to {elsewhere}");
                }
            }

            return problems;
        }

        private static bool IsPrivate(MemberInfo member) => member switch
        {
            FieldInfo field => field.IsPrivate,
            PropertyInfo property => property.GetAccessors(nonPublic: true).All(accessor => accessor.IsPrivate),
            _ => ((MethodBase)member).IsPrivate,
        };

        /// <summary>
        /// What the fake's member and the game's lead to, in words, where the two are not the same; null
        /// where they are, and where the fake's leads to no other marked fake. The game's may be the base
        /// type or the interface that the thing goes by there, and it may be a type built on the one the
        /// fake stands for, which has all of its names.
        /// </summary>
        private static string? LeadsElsewhere(MemberInfo member, MemberInfo ofTheGame, Func<string, Type?> findGameType)
        {
            Type given = TypeOf(member);
            Type? item = given.GetCustomAttribute<StandsForAttribute>() == null ? ItemOf(given) : null;
            string? standsFor = (item ?? given).GetCustomAttribute<StandsForAttribute>()?.GameType;
            Type? expected = standsFor == null ? null : findGameType(standsFor);
            if (expected == null)
            {
                return null;
            }

            Type givenByTheGame = TypeOf(ofTheGame);
            Type? found = item == null ? givenByTheGame : ItemOf(givenByTheGame);
            return found != null && (IsOrIsBuiltOn(expected, found) || IsOrIsBuiltOn(found, expected))
                ? null
                : $"{(item == null ? string.Empty : "a list of ")}{standsFor}, and the game's to {givenByTheGame}.";
        }

        private static Type TypeOf(MemberInfo member) =>
            member is PropertyInfo property ? property.PropertyType : ((FieldInfo)member).FieldType;

        /// <summary>What a list holds, by its interface; null for a thing that is no list.</summary>
        private static Type? ItemOf(Type type) =>
            type.GetInterfaces().Concat(new[] { type })
                .Where(each => each.IsGenericType && each.GetGenericTypeDefinition().FullName == typeof(IEnumerable<>).FullName)
                .Select(list => list.GetGenericArguments()[0])
                .FirstOrDefault();

        private static bool IsOrIsBuiltOn(Type type, Type other)
        {
            for (Type? each = type; each != null; each = BaseOf(each))
            {
                if (Definition(each) == Definition(other))
                {
                    return true;
                }
            }

            return type.GetInterfaces().Any(each => Definition(each) == Definition(other));
        }

        /// <summary>A generic type without what it is made of: a fake stands for the selector, and not for one of a kind of item.</summary>
        private static Type Definition(Type type) => type.IsGenericType ? type.GetGenericTypeDefinition() : type;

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

        /// <param name="takes">How many things a method takes. Left out, any number.</param>
        private static MemberInfo? Find(Type gameType, string name, bool method, int? takes = null)
        {
            for (Type? type = gameType; type != null; type = BaseOf(type))
            {
                foreach (MemberInfo found in type.GetMember(name, Every))
                {
                    bool isMethod = found.MemberType == MemberTypes.Method && (takes == null || ((MethodInfo)found).GetParameters().Length == takes);
                    bool isValue = found.MemberType == MemberTypes.Property || found.MemberType == MemberTypes.Field;
                    if (method ? isMethod : isValue)
                    {
                        return found;
                    }
                }
            }

            return null;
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
