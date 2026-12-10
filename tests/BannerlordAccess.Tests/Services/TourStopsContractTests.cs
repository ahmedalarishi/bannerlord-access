using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Narration;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Every name of the unattended tour is the game's (round 131): each screen's type, the
    /// element of the map's bar that opens it, the map screen's calls and flags, and the call
    /// each screen's Escape ends in. A name is looked up in the game's reference assemblies by
    /// the rules the mod's reflection follows when the tour runs, so a name that a game update
    /// takes away fails here and not in a tour.
    /// </summary>
    public sealed class TourStopsContractTests : IDisposable
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string ScreenBase = "TaleWorlds.ScreenSystem.ScreenBase";
        private const string BarElement = "TaleWorlds.CampaignSystem.INavigationElement";
        private const string BarHandler = "TaleWorlds.CampaignSystem.INavigationHandler";
        private const string TimeModes = "TaleWorlds.CampaignSystem.CampaignTimeControlMode";

        private readonly GameMetadata _game = new GameMetadata();

        public void Dispose() => _game.Dispose();

        private Type? GameType(string fullName) =>
            _game.Assemblies.Select(assembly => assembly.GetType(fullName)).FirstOrDefault(type => type != null);

        private Type Map => GameType(TourStops.MapScreen) ?? throw new InvalidOperationException("The game has no map screen.");

        // ---- the real declarations ----

        [Fact]
        public void Every_stop_names_what_the_game_has()
        {
            Assert.True(TourStops.All.Count >= 9, $"Only {TourStops.All.Count} stops were found.");

            Problems.AssertNone(TourStops.All.SelectMany(ProblemsOf));
        }

        [Fact]
        public void The_map_screens_flags_and_its_bar_are_the_games()
        {
            Assert.True(TourStops.MapPopups.Count >= 11, $"Only {TourStops.MapPopups.Count} popups of the map were found.");

            Problems.AssertNone(TourStops.MapPopups.Append(TourStops.MapReady).Select(flag => FlagProblem("the map", Map, flag)));
            Assert.Equal(BarHandler, ValueType(Map, TourStops.MapBar)?.FullName);
        }

        /// <summary>
        /// The map screen stays the top screen under its own views: a stop that opens on it is
        /// told by its flag. Without one, the stop would stand open whenever the map is up.
        /// </summary>
        [Fact]
        public void A_stop_that_opens_on_the_map_screen_is_told_by_a_flag_and_no_two_stops_look_alike()
        {
            Assert.All(TourStops.All.Where(stop => stop.ScreenType == TourStops.MapScreen), stop => Assert.NotNull(stop.OpenFlag));
            Assert.Equal(TourStops.All.Count, TourStops.All.Select(stop => stop.ScreenType + "|" + stop.OpenFlag).Distinct().Count());
            Assert.Equal(TourStops.All.Count, TourStops.All.Select(stop => stop.Name).Distinct().Count());
        }

        /// <summary>Only the mode named so is time standing: the course compares the game's name for it exactly.</summary>
        [Fact]
        public void The_time_that_stands_is_a_mode_of_the_games()
        {
            Type? modes = GameType(TimeModes);

            Assert.NotNull(modes);
            Assert.Contains(TourCourse.TimeStands, modes!.GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => field.Name));
        }

        // ---- the check can fail ----

        [Fact]
        public void A_close_call_the_game_lacks_is_named()
        {
            var planted = new TourStop("the planted screen", "SandBox.GauntletUI.GauntletPartyScreen", "HandleCancelInputs")
            {
                BarElement = "SandBox.View.Map.Navigation.NavigationElements.PartyNavigationElement",
            };

            string problem = Assert.Single(ProblemsOf(planted), found => found != null)!;
            Assert.Contains("HandleCancelInputs", problem);
        }

        [Fact]
        public void A_bar_element_that_is_none_and_a_flag_that_is_no_flag_are_named()
        {
            var planted = new TourStop("the planted screen", TourStops.MapScreen, "CloseEscapeMenu")
            {
                BarElement = "inventory",
                OpenFlag = TourStops.MapBar,
            };

            List<string> problems = ProblemsOf(planted).Where(found => found != null).Select(found => found!).ToList();
            Assert.Equal(2, problems.Count);
            Assert.Contains(problems, found => found.Contains("'inventory' is no element of the map's bar"));
            Assert.Contains(problems, found => found.Contains("is no flag"));
        }

        [Fact]
        public void A_path_whose_middle_the_game_lacks_is_named_at_that_part()
        {
            var planted = new TourStop("the planted screen", "SandBox.GauntletUI.GauntletQuestsScreen", "_dataSources.ExecuteClose")
            {
                BarElement = "SandBox.View.Map.Navigation.NavigationElements.QuestsNavigationElement",
            };

            string problem = Assert.Single(ProblemsOf(planted), found => found != null)!;
            Assert.Contains("no property or field '_dataSources'", problem);
        }

        [Fact]
        public void A_stop_opened_both_ways_or_neither_is_named()
        {
            var both = new TourStop("the planted screen", "SandBox.GauntletUI.GauntletPartyScreen", "HandleCancelInput")
            {
                BarElement = "SandBox.View.Map.Navigation.NavigationElements.PartyNavigationElement",
                OpenCall = "OpenEncyclopedia",
            };
            var neither = new TourStop("the planted screen", "SandBox.GauntletUI.GauntletPartyScreen", "HandleCancelInput");

            Assert.Contains(ProblemsOf(both), found => found != null && found.Contains("one of the two"));
            Assert.Contains(ProblemsOf(neither), found => found != null && found.Contains("one of the two"));
        }

        // ---- the lookup, by the rules of the mod's reflection ----

        private IEnumerable<string?> ProblemsOf(TourStop stop)
        {
            Type? screen = GameType(stop.ScreenType);
            if (screen == null)
            {
                yield return $"{stop.Name}: the game has no type {stop.ScreenType}.";
                yield break;
            }

            if (!Lineage(screen).Any(type => type.FullName == ScreenBase))
            {
                yield return $"{stop.Name}: {stop.ScreenType} is no screen.";
            }

            yield return CallProblem(stop.Name, screen, stop.CloseCall);

            if ((stop.BarElement == null) == (stop.OpenCall == null))
            {
                yield return $"{stop.Name}: a stop is opened by the map's bar or by the map screen's call, one of the two.";
            }

            if (stop.BarElement != null)
            {
                Type? element = GameType(stop.BarElement);
                if (element == null || !element.GetInterfaces().Any(type => type.FullName == BarElement))
                {
                    yield return $"{stop.Name}: '{stop.BarElement}' is no element of the map's bar.";
                }
            }

            if (stop.OpenCall != null)
            {
                yield return CallProblem(stop.Name, Map, stop.OpenCall);
            }

            if (stop.OpenFlag != null)
            {
                yield return FlagProblem(stop.Name, screen, stop.OpenFlag);
            }
        }

        /// <summary>A path of values, then a call at its end: the call is found as the mod's inherited call finds it.</summary>
        private static string? CallProblem(string owner, Type start, string path)
        {
            string[] parts = path.Split('.');
            Type? target = Walk(start, parts.Take(parts.Length - 1), out string? missing);
            if (target == null)
            {
                return $"{owner}: {missing}.";
            }

            string call = parts[parts.Length - 1];
            return Lineage(target).Any(type => type.GetMethod(call, Members | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null) != null)
                ? null
                : $"{owner}: {target.FullName} has no call '{call}' without arguments.";
        }

        /// <summary>A path of values that ends in a flag.</summary>
        private static string? FlagProblem(string owner, Type start, string path)
        {
            Type? end = Walk(start, path.Split('.'), out string? missing);
            if (end == null)
            {
                return $"{owner}: {missing}.";
            }

            return end.FullName == "System.Boolean" ? null : $"{owner}: '{path}' is no flag, it holds {end.FullName}.";
        }

        /// <summary>The type at the end of a path, each part found as the mod's property read finds it; null with the part that is missing.</summary>
        private static Type? Walk(Type start, IEnumerable<string> parts, out string? missing)
        {
            Type current = start;
            foreach (string part in parts)
            {
                Type? next = ValueType(current, part);
                if (next == null)
                {
                    missing = $"{current.FullName} has no property or field '{part}'";
                    return null;
                }

                current = next;
            }

            missing = null;
            return current;
        }

        /// <summary>A property, else a field, of the type, as the mod's property read looks for one.</summary>
        private static Type? ValueType(Type type, string name) =>
            type.GetProperty(name, Members)?.PropertyType ?? type.GetField(name, Members)?.FieldType;

        private static IEnumerable<Type> Lineage(Type type)
        {
            for (Type? current = type; current != null; current = current.BaseType)
            {
                yield return current;
            }
        }
    }
}
