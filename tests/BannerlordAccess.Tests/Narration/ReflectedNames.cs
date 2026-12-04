using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>A member name written as text in a reflection call: the text, its line, and the parts of a dotted path.</summary>
    internal sealed class ReflectedName
    {
        public ReflectedName(string text, int line)
        {
            Text = text;
            Line = line;
        }

        public string Text { get; }

        /// <summary>1 is the first line.</summary>
        public int Line { get; }

        public IReadOnlyList<string> Parts => Text.Split('.');
    }

    /// <summary>
    /// The member names the mod reads from the game by reflection (round 115), found in its
    /// source by the calls that take a name as text: the reflection helper's, and .NET's own
    /// GetProperty, GetField, GetMethod and GetEvent. A name handed on in a variable or a
    /// constant is not found; this is a broad net, and the contract test is the exact one.
    /// </summary>
    internal static class ReflectedNames
    {
        private const BindingFlags Every =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private static readonly Regex Call = new Regex(
            @"\b(?:ReadProperty|ReadPropertyAsText|WriteProperty|ReadList|InvokeParameterlessFunction|InvokeParameterlessMethod"
            + @"|TryInvokeParameterlessMethod|InvokeMethodWithArgs|TryInvokeCompatibleMethod|InvokeCompatibleMethod"
            + @"|TryReadInheritedField|TryInvokeInheritedFunction|InvokeItemFocusMethod|GetProperty|GetField|GetMethod|GetEvent)"
            + @"(?:<[^<>()]*(?:<[^<>()]*>[^<>()]*)*>)?\(");

        private static readonly Regex Name = new Regex(@"^[A-Za-z_][A-Za-z0-9_]*(?:\.[A-Za-z_][A-Za-z0-9_]*)*$");

        public static IReadOnlyList<ReflectedName> In(string code)
        {
            var found = new List<ReflectedName>();
            string[] lines = code.Replace("\r\n", "\n").Split('\n');
            for (int index = 0; index < lines.Length; index++)
            {
                string line = lines[index];
                if (line.TrimStart().StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (Match call in Call.Matches(line))
                {
                    string? name = FirstNameAmongTheArguments(line, call.Index + call.Length);
                    if (name != null)
                    {
                        found.Add(new ReflectedName(name, index + 1));
                    }
                }
            }

            return found;
        }

        /// <summary>Every name a type or a member of the game's assemblies carries, private ones too.</summary>
        public static HashSet<string> KnownTo(IEnumerable<Assembly> assemblies)
        {
            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (Assembly assembly in assemblies)
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException exception)
                {
                    types = exception.Types.Where(type => type != null).ToArray()!;
                }

                foreach (Type type in types)
                {
                    known.Add(type.Name);
                    int tick = type.Name.IndexOf('`');
                    if (tick > 0)
                    {
                        known.Add(type.Name.Substring(0, tick));
                    }

                    try
                    {
                        foreach (MemberInfo member in type.GetMembers(Every))
                        {
                            known.Add(member.Name);
                        }
                    }
                    catch (FileNotFoundException)
                    {
                        // A type whose members name an assembly the game does not ship: its own
                        // names are left out, and a name only it carries is then reported, never hidden.
                    }
                }
            }

            return known;
        }

        /// <summary>The first plain text among a call's own arguments, not inside a call nested in them.</summary>
        private static string? FirstNameAmongTheArguments(string line, int start)
        {
            int depth = 1;
            for (int position = start; position < line.Length; position++)
            {
                char character = line[position];
                if (character == '(')
                {
                    depth++;
                }
                else if (character == ')')
                {
                    if (--depth == 0)
                    {
                        return null;
                    }
                }
                else if (character == '"')
                {
                    int end = position + 1;
                    while (end < line.Length && line[end] != '"')
                    {
                        end += line[end] == '\\' ? 2 : 1;
                    }

                    bool interpolated = position > 0 && (line[position - 1] == '$' || line[position - 1] == '@');
                    string text = line.Substring(position + 1, Math.Max(0, Math.Min(end, line.Length) - position - 1));
                    if (depth == 1 && !interpolated)
                    {
                        return Name.IsMatch(text) ? text : null;
                    }

                    position = end;
                }
            }

            return null;
        }
    }
}
