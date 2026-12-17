using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Narration;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Abstractions.Adapters
{
    /// <summary>
    /// The filter in front of the game's keyboard, held to the game it stands in (round 148).
    /// It cannot run offline: it is built on a type of the game's. So the mod's library is
    /// opened as metadata beside the game's, and its source is read.
    ///
    /// Two things would go wrong without a word. A member of the game's interface that the
    /// filter forgets is answered by the engine's class that it is built on, past whatever
    /// stood there before. And a filter written in a way that binds it to today's interface
    /// would keep the whole mod from loading after a game update that changes it.
    /// </summary>
    public sealed class KeyboardFilterTests : IDisposable
    {
        private const string InputType = "TaleWorlds.InputSystem.Input";
        private const string ManagerType = "TaleWorlds.InputSystem.IInputManager";
        private const string EngineType = "TaleWorlds.Engine.InputSystem.EngineInputManager";
        private const string Folder = "BannerlordAccess.Abstractions.Adapters";
        private const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        /// <summary>The questions about one key that the judge answers with yes or no.</summary>
        private static readonly string[] KeyQuestions = { "IsKeyPressed", "IsKeyDown", "IsKeyDownImmediate", "IsKeyReleased" };

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private readonly GameMetadata _game = new GameMetadata();

        public void Dispose() => _game.Dispose();

        private Type Filter => _game.Mod.GetType(Folder + ".FilteredInputManager", throwOnError: true)!;

        private MethodInfo[] Members => _game.Find(ManagerType).GetMethods();

        // ---- the place it stands in ----

        [Fact]
        public void The_place_is_a_static_field_of_the_games_that_can_be_written()
        {
            FieldInfo? field = _game.Find(InputType).GetField("_inputManager", BindingFlags.Static | BindingFlags.NonPublic);

            Assert.NotNull(field);
            Assert.Equal(ManagerType, field!.FieldType.FullName);
            Assert.False(field.IsInitOnly, "The field can no longer be written.");
            Assert.Contains("GetField(\"_inputManager\"", Code("GameKeyboardFilter", textsToo: true));
        }

        // ---- what it answers ----

        /// <summary>By name and by what it takes and gives, as the runtime finds the one that stands for a member of an interface.</summary>
        [Fact]
        public void The_filter_answers_for_each_member_of_the_games_interface_itself()
        {
            Assert.True(Members.Length >= 37, $"Only {Members.Length} members of the game's interface were found.");

            Problems.AssertNone(Members
                .Where(member => !Filter.GetMethods(Own).Any(own => own.IsPublic && own.Name == member.Name
                    && own.ReturnType == member.ReturnType
                    && own.GetParameters().Select(parameter => parameter.ParameterType)
                        .SequenceEqual(member.GetParameters().Select(parameter => parameter.ParameterType))))
                .Select(member => $"FilteredInputManager does not answer for {member}: hand it on to the same member beneath."));
        }

        [Fact]
        public void Each_member_hands_on_to_the_same_one_beneath()
        {
            Dictionary<string, string> bodies = Bodies();

            Problems.AssertNone(Members
                .Where(member => bodies.TryGetValue(member.Name, out string? body) && !body.Contains(HandedOn(member)))
                .Select(member => $"FilteredInputManager.{member.Name} does not ask {HandedOn(member)}."));
        }

        [Fact]
        public void Only_the_questions_about_a_key_go_through_the_judge_and_a_frame_is_marked_after_the_keys_were_read()
        {
            Dictionary<string, string> bodies = Bodies();
            foreach (MethodInfo member in Members)
            {
                string body = bodies[member.Name];
                if (KeyQuestions.Contains(member.Name))
                {
                    Assert.Equal($"Tell(key, {HandedOn(member)})", body);
                }
                else if (member.Name == "GetKeyState")
                {
                    Assert.Contains("Tell(key, ", body);
                }
                else if (member.Name == "UpdateKeyData")
                {
                    Assert.True(
                        body.IndexOf("NextFrame()", StringComparison.Ordinal) > body.IndexOf(HandedOn(member), StringComparison.Ordinal),
                        "The frame is marked before the keyboard was read.");
                }
                else
                {
                    Assert.Equal(HandedOn(member), body);
                }
            }
        }

        // ---- a game that changes ----

        /// <summary>
        /// The game lists the types of every module as it loads it, and a type that cannot be
        /// made keeps the whole module out: an interface with one member more than the filter
        /// knows would silence the mod. Built on the engine's own class, the filter has the
        /// engine's answer for it. Tried with the runtime the game uses, in round 148.
        /// </summary>
        [Fact]
        public void It_is_built_on_the_engines_own_class_so_that_a_member_the_game_adds_is_answered()
        {
            Assert.Equal(EngineType, Filter.BaseType!.FullName);
            Assert.Contains(Filter.GetInterfaces(), face => face.FullName == ManagerType);

            Type engine = _game.Find(EngineType);
            Assert.True(engine.IsPublic && !engine.IsSealed && !engine.IsAbstract, "The engine's class can no longer be built on.");
            Assert.Contains(engine.GetInterfaces(), face => face.FullName == ManagerType);
            Assert.NotNull(engine.GetConstructor(Type.EmptyTypes));
        }

        /// <summary>A member written as "IInputManager.Name" is bound to that member by name, and the type cannot be made once the game has taken it away.</summary>
        [Fact]
        public void No_member_is_bound_to_the_interface_by_name()
        {
            Assert.DoesNotContain(Filter.GetMethods(Own), own => own.Name.Contains("."));
        }

        // ---- reading the source ----

        private static string Code(string type, bool textsToo = false)
        {
            string text = File.ReadAllText(RepositoryTree.FullPath(Root, $"src/BannerlordAccess/Abstractions/Adapters/{type}.cs"));
            string inOneLine = Regex.Replace(textsToo ? text : FoldersInOrderTests.CodeOf(text), @"\s+", " ");
            return inOneLine.Replace("( ", "(");
        }

        /// <summary>What each public member of the filter does, by its name: the expression behind the arrow, or the block.</summary>
        private static Dictionary<string, string> Bodies()
        {
            var bodies = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (Match member in Regex.Matches(
                Code("FilteredInputManager"),
                @"public (?:new )?[\w.\[\]]+ (\w+)\(([^)]*)\) (?:=> (?<body>[^;]*);|\{ (?<body>(?:[^{}]|\{[^{}]*\})*) \})"))
            {
                bodies.Add(member.Groups[1].Value, member.Groups["body"].Value);
            }

            return bodies;
        }

        private static string HandedOn(MethodInfo member) =>
            $"_beneath.{member.Name}({string.Join(", ", member.GetParameters().Select(parameter => parameter.Name))})";
    }
}
