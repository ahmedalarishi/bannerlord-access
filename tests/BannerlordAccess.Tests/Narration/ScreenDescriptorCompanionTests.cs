using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.Serialization;
using BannerlordAccess.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A companion is a part of a screen that never speaks or navigates: other declarations
    /// reach it by its name, and that name is all it may set. Which other options are set, the
    /// class itself is asked, and no list of them is kept by hand (round 169): one that is added
    /// later is refused here without anybody thinking of it. The cases below are taken from the
    /// class in the same way: a new option is a new case.
    /// </summary>
    public class ScreenDescriptorCompanionTests
    {
        private const string Refusal = "CompanionName makes this a silent companion; every other option is dead: ";

        /// <summary>Every option but the companion's own name.</summary>
        public static IEnumerable<object[]> Options() => typeof(ScreenDescriptor)
            .GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(option => option.CanWrite && option.Name != nameof(ScreenDescriptor.CompanionName))
            .OrderBy(option => option.Name, StringComparer.Ordinal)
            .Select(option => new object[] { option.Name });

        [Fact]
        public void There_are_options_to_try()
        {
            // The class has had more than a hundred for a long time: a search that finds few has gone wrong.
            Assert.True(Options().Count() > 100, "Too few options were found on the declaration: " + Options().Count());
        }

        [Fact]
        public void A_companion_that_sets_its_name_alone_has_no_problems()
        {
            Assert.Empty(new ScreenDescriptor("Bar") { CompanionName = "Bar" }.Validate());
        }

        [Theory]
        [MemberData(nameof(Options))]
        public void A_companion_that_sets_any_other_option_is_refused_and_the_option_is_named(string option)
        {
            var companion = new ScreenDescriptor("Bar") { CompanionName = "Bar" };
            PropertyInfo property = typeof(ScreenDescriptor).GetProperty(option, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
            property.SetValue(companion, SomethingElse(property.PropertyType, property.GetValue(companion)));

            string problem = Assert.Single(companion.Validate());

            Assert.StartsWith(Refusal, problem);
            Assert.EndsWith(".", problem);

            // What a declaration only works out from its options, such as IsAuxiliary from
            // SidePanelOf, cannot be set: it is no option, and the refusal does not name it.
            Assert.Equal(NamedWhere(option), problem.Substring(Refusal.Length).TrimEnd('.').Split(new[] { ", " }, StringSplitOptions.None));
        }

        /// <summary>
        /// What a refusal names where one option is set: that one, and what the getter of another
        /// option works out from it, since the refusal asks the getters. There is one such pair. A
        /// window whose Enter presses its main row has a main row.
        /// </summary>
        private static string[] NamedWhere(string option) => option == nameof(ScreenDescriptor.EnterPressesMainRow)
            ? new[] { option, nameof(ScreenDescriptor.HasMainRow) }
            : new[] { option };

        [Fact]
        public void The_declaration_works_something_out_from_its_options_so_the_cases_above_can_tell()
        {
            // Without one such member, no case above could see that it is named by mistake.
            Assert.Contains(
                typeof(ScreenDescriptor).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic),
                member => !member.CanWrite && member.Name != nameof(ScreenDescriptor.ScreenName));
        }

        /// <summary>Two options at once are both named, in the order of their names.</summary>
        [Fact]
        public void Every_option_that_is_set_is_named()
        {
            var companion = new ScreenDescriptor("Bar")
            {
                CompanionName = "Bar",
                ListPropertyName = "Items",
                AnnounceProperties = new[] { "Title" },
            };

            Assert.Equal(new[] { Refusal + "AnnounceProperties, ListPropertyName." }, companion.Validate());
        }

        /// <summary>
        /// A list counts by what it holds. An empty one that a companion sets is what a
        /// declaration has that sets nothing, though it is another list.
        /// </summary>
        [Fact]
        public void A_list_that_holds_what_an_untouched_declaration_holds_is_not_set()
        {
            var companion = new ScreenDescriptor("Bar") { CompanionName = "Bar", AnnounceProperties = new List<string>() };

            Assert.Empty(companion.Validate());
        }

        /// <summary>A value of the option's type that is not the one a new declaration has.</summary>
        internal static object SomethingElse(Type type, object? untouched)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            if (type == typeof(string))
            {
                return "Something";
            }

            if (type == typeof(bool))
            {
                return !(bool)untouched!;
            }

            if (type == typeof(int))
            {
                return (int)untouched! + 7;
            }

            if (type == typeof(object))
            {
                return new object();
            }

            if (type.IsEnum)
            {
                return Enum.GetValues(type).Cast<object>().First(value => !value.Equals(untouched));
            }

            if (typeof(Delegate).IsAssignableFrom(type))
            {
                // A function of the option's own shape that gives back nothing.
                MethodInfo invoke = type.GetMethod("Invoke")!;
                ParameterExpression[] parameters = invoke.GetParameters().Select(parameter => Expression.Parameter(parameter.ParameterType)).ToArray();
                return Expression.Lambda(type, Expression.Default(invoke.ReturnType), parameters).Compile();
            }

            if (type.IsArray)
            {
                // One entry will do, whatever stands in it: a companion's lists are never looked into.
                return Array.CreateInstance(type.GetElementType()!, 1);
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>))
            {
                Type element = type.GetGenericArguments()[0];
                Array one = Array.CreateInstance(element, 1);
                one.SetValue(element == typeof(string) ? "Something" : FormatterServices.GetUninitializedObject(element), 0);
                return one;
            }

            // A part of a declaration, such as the rows of a tabbed screen: an empty one will do, since a companion's parts are never looked into.
            return FormatterServices.GetUninitializedObject(type);
        }
    }
}
