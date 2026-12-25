using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Services;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A kind of option is added to the declaration only when two screens need it (round 169):
    /// what one screen alone needs is code of that screen's own. The options that one
    /// declaration alone sets today are listed here, each with that declaration. The list gets
    /// shorter as an option finds a second user or becomes code of its screen; an option that
    /// comes later with one user needs its reason written beside it.
    ///
    /// How it counts. It counts declarations and not screens: an option that one screen sets in
    /// two declarations of its own has two users here, and needs no reason. DigitItemActivation
    /// has its two that way: both declarations speak the name "Conversation". A declaration is one
    /// that the catalog registers, one that a screen of the mod's own makes, or one inside another:
    /// a popup, a stand-in, a search, an overlay. Each counts once, also where several others hold
    /// it. It is a user of an option where it writes that option, so that it stands otherwise than
    /// on a declaration that sets nothing (OptionsThatAreSet). What a getter works out from another
    /// option is no use. The catalog is handed everything that the root hands it, since an option
    /// can hang on one of those: the row behind a siege's menu is there only where the list of its
    /// engines is handed in. A declaration that is made only while the game runs, inside a function,
    /// is not seen.
    ///
    /// The list from before the rule is held by its length, and not by its names. A change that
    /// takes one option off it and writes a new one in would pass here without a reason.
    /// </summary>
    public class OptionsOfOneDeclarationTests
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>
        /// The options that one declaration alone set when the rule came, each with the name
        /// that declaration speaks. They need no reason: they were there before the rule.
        /// </summary>
        private static readonly (string Option, string Declaration)[] BeforeTheRule =
        {
            ("ActivateMethod", "Notice"),
            ("ActivationPopupVisibleProperty", "Character sheet"),
            ("AddedRow", "Menu"),
            ("AnnounceLead", "Board game"),
            ("CustomGridSource", "Board game"),
            ("EnterPressesMainRow", "Finished weapon"),
            ("EscapeClearsWhileProperty", "Search"),
            ("FurtherList", "Menu"),
            ("GameTimeKeys", "Menu"),
            ("GoesOnWhenItsRowGoes", "Notices"),
            ("HasItsOwnKeys", "Console"),
            ("HasMainRow", "Smithy"),
            ("ItemActivateAnnounceProperties", "Review"),
            ("ItemActivateToggleProperty", "Dialog"),
            ("ItemAlternateAction", "Inventory"),
            ("ItemDetailList", "Character creation"),
            ("ItemEncyclopediaMethod", "Manage troops"),
            ("ItemFlagSuffixes", "Encyclopedia list"),
            ("ItemIdentity", "Menu"),
            ("ItemKindWord", "Search"),
            ("ItemPictures", "Menu"),
            ("KeepsEscapeFromTheScene", "Barter"),
            ("MapTurn", "Menu"),
            ("MutedMessageTextIds", "Board game"),
            ("OnOpenMethod", "Search"),
            ("OverlayActivateMethod", "Notice"),
            ("OverlayLinesCutIn", "Edge of the area"),
            ("OverlayLinesGone", "Edge of the area"),
            ("OverlayModalProperty", "Notice"),
            ("OverlayNotSaidAgain", "Loading"),
            ("OverlayQuestion", "Notice"),
            ("OverlayQuietOnRepeat", "Hint"),
            ("OverlayReview", "Orders"),
            ("OverlayShownProperty", "Scoreboard"),
            ("PopContextOnActivate", "Notice"),
            ("PopupButton", "Governor"),
            ("PopupClosedRow", "Finished weapon"),
            ("PopupConfirmedAnnouncement", "Selection"),
            ("PopupFlagOnHost", "Governor"),
            ("PopupOpensOnChangeOf", "Finished weapon"),
            ("ReannounceRestartsScreen", "Campaign start"),
            ("RereadWithoutHint", "Search"),
            ("RowToBeginAt", "Party"),
            ("ShownProperty", "Battle deployment"),
            ("Shows", "Menu"),
            ("StandIns", "Dialog"),
            ("SuppressTabFocusCycle", "Menu"),
            ("TabShown", "Smithy"),
            ("TabSound", "Smithy"),
            ("TabbedOptions", "Options"),
            ("TextEchoObfuscatedProperty", "Dialog"),
            ("TextEchoValidationProperty", "Dialog"),
        };

        /// <summary>
        /// An option that came after the rule and that one declaration alone sets, with the
        /// reason why it is an option of every screen's and not code of that screen's own.
        /// </summary>
        private static readonly (string Option, string Declaration, string Reason)[] WithAReason =
        {
        };

        /// <summary>The screens of the mod's own, which no catalog registers: each makes its declaration itself.</summary>
        private static readonly (Type Screen, Func<ScreenDescriptor> Declaration)[] OwnScreens =
        {
            (typeof(ArmyPanelScreen), () => ArmyPanelScreen.CreateDescriptor(new FakeGameTooltips())),
            (typeof(ConsoleWindow), () => ConsoleWindow.Declaration),
            (typeof(HearingQuiz), HearingQuiz.CreateDescriptor),
            (typeof(MapNoticesScreen), MapNoticesScreen.CreateDescriptor),
            (typeof(ModOptionsScreen), ModOptionsScreen.CreateDescriptor),
            (typeof(NoticesOrArmyScreen), NoticesOrArmyScreen.CreateDescriptor),
            (typeof(SiegeEnginesScreen), SiegeEnginesScreen.CreateDescriptor),
        };

        private static IEnumerable<(string Option, string Declaration)> Listed =>
            BeforeTheRule.Concat(WithAReason.Select(one => (one.Option, one.Declaration)));

        /// <summary>A stand-in for each kind of thing that the catalog can be handed. None of them is the game.</summary>
        private static readonly Dictionary<Type, object> HandedIn = StandIns();

        private static Dictionary<Type, object> StandIns()
        {
            var noGame = new KnownScreens.NoGame();
            return new Dictionary<Type, object>
            {
                [typeof(ModSettings)] = new ModSettings(),
                [typeof(IItemPopup)] = noGame,
                [typeof(ISmithyGame)] = noGame,
                [typeof(IBoardGame)] = noGame,
                [typeof(INameDialog)] = noGame,
                [typeof(ITroopPopup)] = noGame,
                [typeof(IGameTooltips)] = noGame,
                [typeof(Func<OrderPanel>)] = (Func<OrderPanel?>)(() => null),
                [typeof(Func<AreaEdge?>)] = (Func<AreaEdge?>)(() => null),
                [typeof(Func<PlayerSiegeState>)] = (Func<PlayerSiegeState?>)(() => null),
                [typeof(Func<bool>)] = (Func<bool>)(() => true),
                [typeof(KeyBindings)] = new KeyBindings(KeyActions.All),
                [typeof(FurtherList)] = new FurtherList(() => null, () => { }),
            };
        }

        /// <summary>The catalog's registration that takes everything it can be handed: the one the root calls.</summary>
        private static MethodInfo WholeRegistration() => typeof(KnownScreens).GetMethods(Any)
            .Where(method => method.Name == nameof(KnownScreens.RegisterAll))
            .OrderByDescending(method => method.GetParameters().Length)
            .First();

        private static object Handed(ParameterInfo one, ScreenDescriptorRegistry registry) =>
            one.ParameterType == typeof(ScreenDescriptorRegistry) ? registry
            : HandedIn.TryGetValue(one.ParameterType, out object? standIn) ? standIn
            : throw new InvalidOperationException(
                $"The catalog is handed '{one.Name}', and this count has no stand-in for its kind. Add one to HandedIn, or an option that hangs on it is not counted.");

        /// <summary>The declarations that stand at the top: the catalog's, and those of the mod's own screens.</summary>
        private static List<ScreenDescriptor> AtTheTop()
        {
            var registry = new ScreenDescriptorRegistry();
            MethodInfo whole = WholeRegistration();
            whole.Invoke(null, whole.GetParameters().Select(one => Handed(one, registry)).ToArray());
            return registry.RegisteredTypeNames.Select(name => registry.Find(name)!)
                .Concat(OwnScreens.Select(own => own.Declaration()))
                .ToList();
        }

        /// <summary>Every declaration once: those given, and all that stand inside them, however deep.</summary>
        internal static List<ScreenDescriptor> WithAllInside(IEnumerable<ScreenDescriptor> declarations)
        {
            var found = new List<ScreenDescriptor>();
            var waiting = new Queue<ScreenDescriptor>(declarations);
            while (waiting.Count > 0)
            {
                ScreenDescriptor next = waiting.Dequeue();
                if (found.Any(one => ReferenceEquals(one, next)))
                {
                    continue;
                }

                found.Add(next);
                foreach (PropertyInfo member in typeof(ScreenDescriptor).GetProperties(Any).Where(member => member.GetIndexParameters().Length == 0))
                {
                    foreach (ScreenDescriptor inside in DeclarationsIn(member.GetValue(next)))
                    {
                        waiting.Enqueue(inside);
                    }
                }
            }

            return found;
        }

        /// <summary>The declarations that a value holds: itself, or inside a pair, a list, or a list of pairs.</summary>
        private static IEnumerable<ScreenDescriptor> DeclarationsIn(object? value)
        {
            switch (value)
            {
                case ScreenDescriptor declaration:
                    return new[] { declaration };
                case string _:
                    return Enumerable.Empty<ScreenDescriptor>();
                case ITuple pair:
                    return Enumerable.Range(0, pair.Length).SelectMany(index => DeclarationsIn(pair[index]));
                case IEnumerable many:
                    return many.Cast<object?>().SelectMany(DeclarationsIn);
                default:
                    return Enumerable.Empty<ScreenDescriptor>();
            }
        }

        /// <summary>
        /// The options that a declaration sets by writing them. One that its getter only works out
        /// from another option, as HasMainRow from EnterPressesMainRow, is not among them.
        /// </summary>
        internal static IEnumerable<string> WrittenBy(ScreenDescriptor declaration)
        {
            var untouched = new ScreenDescriptor(declaration.ScreenName);
            return declaration.OptionsThatAreSet()
                .Where(option => !Equals(KeptIn(option).GetValue(declaration), KeptIn(option).GetValue(untouched)));
        }

        /// <summary>The field that keeps what is written to an option: the compiler's own, or the one beside an option whose getter is written out.</summary>
        private static FieldInfo KeptIn(string option) =>
            typeof(ScreenDescriptor).GetField($"<{option}>k__BackingField", Any)
            ?? typeof(ScreenDescriptor).GetField("_" + char.ToLowerInvariant(option[0]) + option.Substring(1), Any)
            ?? throw new InvalidOperationException($"No field is known that keeps what is written to {option}, so nobody can count who writes it.");

        /// <summary>For every option that any of the declarations sets: the declarations that set it.</summary>
        internal static Dictionary<string, List<ScreenDescriptor>> WhoSets(IEnumerable<ScreenDescriptor> declarations)
        {
            var users = new Dictionary<string, List<ScreenDescriptor>>(StringComparer.Ordinal);
            foreach (ScreenDescriptor declaration in declarations)
            {
                foreach (string option in WrittenBy(declaration))
                {
                    if (!users.TryGetValue(option, out List<ScreenDescriptor> those))
                    {
                        users[option] = those = new List<ScreenDescriptor>();
                    }

                    those.Add(declaration);
                }
            }

            return users;
        }

        private static Dictionary<string, List<ScreenDescriptor>> WhoSetsToday() => WhoSets(WithAllInside(AtTheTop()));

        private static IEnumerable<string> Options() => typeof(ScreenDescriptor).GetProperties(Any)
            .Where(option => option.CanWrite)
            .Select(option => option.Name);

        [Fact]
        public void There_are_declarations_to_count_and_some_stand_inside_others()
        {
            List<ScreenDescriptor> top = AtTheTop();
            List<ScreenDescriptor> all = WithAllInside(top);

            // A search that finds few has gone wrong, and so has one that never looks inside.
            Assert.True(top.Count > 70, "Too few declarations at the top: " + top.Count);
            Assert.True(all.Count > top.Distinct().Count(), $"No declaration was found inside another: {all.Count} in all, {top.Count} at the top.");
            Assert.True(Options().Count() > 100, "Too few options were found on the declaration: " + Options().Count());
        }

        [Fact]
        public void An_option_that_one_declaration_alone_sets_is_listed_or_has_its_reason()
        {
            var listed = new HashSet<string>(Listed.Select(one => one.Option), StringComparer.Ordinal);
            List<string> unlisted = WhoSetsToday()
                .Where(option => option.Value.Count == 1 && !listed.Contains(option.Key))
                .OrderBy(option => option.Key, StringComparer.Ordinal)
                .Select(option => $"(\"{option.Key}\", \"{option.Value[0].ScreenName}\"),")
                .ToList();

            Assert.True(
                unlisted.Count == 0,
                "One declaration alone sets these options. A kind of option is added only when two screens need it: what one "
                + "screen alone needs is code of that screen's own. Where one has to be an option all the same, it stands in "
                + "WithAReason with its reason:\n" + string.Join("\n", unlisted));
        }

        [Fact]
        public void A_listed_option_is_still_set_by_that_one_declaration_alone()
        {
            Dictionary<string, List<ScreenDescriptor>> users = WhoSetsToday();
            List<string> stale = Listed
                .Select(one => (one.Option, one.Declaration, Now: users.TryGetValue(one.Option, out List<ScreenDescriptor> those)
                    ? those.Select(user => user.ScreenName).OrderBy(name => name, StringComparer.Ordinal).ToList()
                    : new List<string>()))
                .Where(one => one.Now.Count != 1 || one.Now[0] != one.Declaration)
                .Select(one => $"{one.Option}: listed for \"{one.Declaration}\", set by {(one.Now.Count == 0 ? "none" : string.Join(", ", one.Now.Select(name => "\"" + name + "\"")))}")
                .ToList();

            Assert.True(
                stale.Count == 0,
                "The list of options that one declaration alone sets only gets shorter. Take off what two set by now, or none, "
                + "and put right whose it is:\n" + string.Join("\n", stale));
        }

        [Fact]
        public void No_option_is_listed_twice_and_every_listed_one_is_an_option()
        {
            Assert.Empty(Listed.GroupBy(one => one.Option, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => group.Key));
            Assert.Empty(Listed.Select(one => one.Option).Except(Options(), StringComparer.Ordinal));
        }

        /// <summary>An option that no declaration sets is nobody's: it is dead, and goes.</summary>
        [Fact]
        public void Every_option_is_set_by_some_declaration()
        {
            Dictionary<string, List<ScreenDescriptor>> users = WhoSetsToday();
            List<string> none = Options().Where(option => !users.ContainsKey(option)).OrderBy(name => name, StringComparer.Ordinal).ToList();

            Assert.True(none.Count == 0, "No declaration sets these options. An option that nobody sets is dead and goes: " + string.Join(", ", none));
        }

        /// <summary>
        /// The list from before the rule only gets shorter: an option leaves it when a second
        /// declaration sets it, or when it becomes code of its screen's own. An option that
        /// comes after the rule and that one declaration alone sets stands in WithAReason.
        /// </summary>
        [Fact]
        public void The_list_from_before_the_rule_gets_no_longer()
        {
            Assert.True(
                BeforeTheRule.Length <= BeforeTheRuleAtMost,
                $"BeforeTheRule has {BeforeTheRule.Length} options, and it may have {BeforeTheRuleAtMost}. An option that came after the rule and that one declaration alone sets goes into WithAReason, with its reason.");
            Assert.True(
                BeforeTheRule.Length == BeforeTheRuleAtMost,
                $"BeforeTheRule has got shorter, to {BeforeTheRule.Length}. Lower BeforeTheRuleAtMost to that, so that it stays so.");
        }

        private const int BeforeTheRuleAtMost = 52;

        /// <summary>A reason says why the option is every screen's and not code of that one screen's own: a sentence, not a word.</summary>
        internal static bool IsAReason(string reason) =>
            reason.Trim().Length >= 30 && reason.TrimEnd().EndsWith(".", StringComparison.Ordinal);

        [Fact]
        public void A_reason_is_a_sentence()
        {
            Assert.False(IsAReason("Is needed."));
            Assert.False(IsAReason("The board game needs it for its squares"));
            Assert.True(IsAReason("Two screens of the next step set it, and it reads a row as they do."));
            Assert.All(WithAReason, one => Assert.True(
                IsAReason(one.Reason),
                $"The reason beside {one.Option} has to say why it is an option of every screen's, in a sentence: \"{one.Reason}\""));
        }

        /// <summary>
        /// A screen of the mod's own that makes its declaration itself has to be asked here, or
        /// the options it sets are not counted. A type of the mod's that keeps a declaration as
        /// a static member, or has a static method that makes one, is such a maker; the catalog
        /// registers its own. A type built on the game's own types cannot be looked at here.
        /// </summary>
        [Fact]
        public void Every_screen_of_the_mods_own_that_makes_a_declaration_is_asked()
        {
            const BindingFlags OfTheTypeItself = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            List<string> makers = ModTypes.Loadable(typeof(ScreenDescriptor).Assembly)
                .Where(type => type != typeof(KnownScreens) && !type.Name.Contains("<") && WithoutTheGame(() => type.DeclaringType != typeof(KnownScreens), otherwise: true))
                .Where(type => WithoutTheGame(() => type.GetMethods(OfTheTypeItself), Array.Empty<MethodInfo>())
                        .Any(method => !method.Name.Contains("<") && WithoutTheGame(() => method.ReturnType == typeof(ScreenDescriptor), otherwise: false))
                    || WithoutTheGame(() => type.GetFields(OfTheTypeItself), Array.Empty<FieldInfo>())
                        .Any(field => !field.Name.Contains("<") && WithoutTheGame(() => field.FieldType == typeof(ScreenDescriptor), otherwise: false))
                    || WithoutTheGame(() => type.GetProperties(OfTheTypeItself), Array.Empty<PropertyInfo>())
                        .Any(property => WithoutTheGame(() => property.PropertyType == typeof(ScreenDescriptor), otherwise: false)))
                .Select(type => type.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();

            Assert.True(
                makers.SequenceEqual(OwnScreens.Select(own => own.Screen.Name).OrderBy(name => name, StringComparer.Ordinal)),
                "The types of the mod's that make a declaration themselves are not those asked in OwnScreens. The makers today:\n"
                + string.Join("\n", makers));
        }

        /// <summary>
        /// What a look at a type of the mod's gives. Where the look needs a type of the game's
        /// it gives <paramref name="otherwise"/>: the game's libraries are not loaded here, so
        /// a member whose signature names one of their types cannot even name its own type,
        /// nor a nested type the type around it. No test could ask such a member for a
        /// declaration either.
        /// </summary>
        private static T WithoutTheGame<T>(Func<T> look, T otherwise)
        {
            try
            {
                return look();
            }
            catch (FileNotFoundException)
            {
                return otherwise;
            }
        }

        [Fact]
        public void A_declaration_inside_another_is_found_however_it_is_held_and_once()
        {
            var popup = new ScreenDescriptor("Popup") { ListPropertyName = "Rows" };
            var deeper = new ScreenDescriptor("Deeper") { ListPropertyName = "Rows" };
            var standIn = new ScreenDescriptor("Stand-in") { ActivationPopupDescriptor = deeper };
            var search = new ScreenDescriptor("Search");
            var overlay = new ScreenDescriptor("Overlay");
            var first = new ScreenDescriptor("First")
            {
                ActivationPopupDescriptor = popup,
                StandIns = new[] { ((Func<object, BannerlordAccess.Services.LogService, bool>)((viewModel, log) => true), standIn) },
                Search = search,
                OverlaySession = ("IsShown", overlay),
                AutoPopups = new[] { ("Popup", "IsVisible", popup) },
            };
            var second = new ScreenDescriptor("Second") { Search = search };

            List<ScreenDescriptor> all = WithAllInside(new[] { first, second });

            Assert.Equal(
                new[] { "Deeper", "First", "Overlay", "Popup", "Search", "Second", "Stand-in" },
                all.Select(one => one.ScreenName).OrderBy(name => name, StringComparer.Ordinal));
        }

        /// <summary>
        /// A window whose Enter presses its main row has one without writing so. It is no user of
        /// that option: what its getter works out needs no option at all.
        /// </summary>
        [Fact]
        public void An_option_that_is_worked_out_from_another_does_not_count()
        {
            var says = new ScreenDescriptor("Says so") { HasMainRow = true };
            var enter = new ScreenDescriptor("Enter presses it") { EnterPressesMainRow = true };
            var both = new ScreenDescriptor("Both") { HasMainRow = true, EnterPressesMainRow = true };

            Dictionary<string, List<ScreenDescriptor>> users = WhoSets(new[] { says, enter, both });

            Assert.Equal(new[] { "Says so", "Both" }, users[nameof(ScreenDescriptor.HasMainRow)].Select(one => one.ScreenName));
            Assert.Equal(new[] { "Enter presses it", "Both" }, users[nameof(ScreenDescriptor.EnterPressesMainRow)].Select(one => one.ScreenName));
        }

        /// <summary>Each option in turn, written alone: it counts, and no other does.</summary>
        [Fact]
        public void An_option_that_is_written_alone_is_the_one_that_counts()
        {
            var problems = new List<string>();
            foreach (string option in Options())
            {
                var declaration = new ScreenDescriptor("Screen");
                PropertyInfo property = typeof(ScreenDescriptor).GetProperty(option, Any)!;
                property.SetValue(declaration, ScreenDescriptorCompanionTests.SomethingElse(property.PropertyType, property.GetValue(declaration)));

                List<string> counted = WrittenBy(declaration).ToList();
                if (!counted.SequenceEqual(new[] { option }))
                {
                    problems.Add($"{option} is written, and counted {(counted.Count == 0 ? "is none" : "are " + string.Join(", ", counted))}");
                }
            }

            Assert.True(problems.Count == 0, string.Join("\n", problems));
        }

        [Fact]
        public void An_option_counts_for_each_declaration_that_sets_it_and_a_shared_one_counts_once()
        {
            var shared = new ScreenDescriptor("Search") { ListPropertyName = "Rows", ActivateMethod = "ExecuteDone" };
            var first = new ScreenDescriptor("First") { ListPropertyName = "Rows", Search = shared };
            var second = new ScreenDescriptor("Second") { Search = shared };

            Dictionary<string, List<ScreenDescriptor>> users = WhoSets(WithAllInside(new[] { first, second }));

            Assert.Equal(new[] { "First", "Search" }, users[nameof(ScreenDescriptor.ListPropertyName)].Select(one => one.ScreenName).OrderBy(name => name, StringComparer.Ordinal));
            Assert.Equal(new[] { "Search" }, users[nameof(ScreenDescriptor.ActivateMethod)].Select(one => one.ScreenName));
            Assert.Equal(new[] { "First", "Second" }, users[nameof(ScreenDescriptor.Search)].Select(one => one.ScreenName).OrderBy(name => name, StringComparer.Ordinal));
        }
    }
}
