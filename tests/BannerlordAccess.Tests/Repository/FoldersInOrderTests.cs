using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The mod's folders stand in one order (round 132, step 7 of the plan), and each uses only
    /// the folders before it: the seams in Abstractions; Services; Audio; Narration, the
    /// screens; the game's adapters beside the key tables, which do not use each other; Hooks;
    /// and last the start, SubModule and ModRoot. So no two folders use each other, and no pure
    /// folder reaches the code that needs the running game; nor does ModRoot, which the tests
    /// run. A use is a type declared in another folder that a file names where it can reach it:
    /// through a using line, through a parent of its own namespace, or by a qualified name.
    /// Comments, strings and characters are left out; the code in an interpolated string's
    /// braces is read. A pattern, not a proof: a member that bears a type's name counts as that
    /// type.
    /// </summary>
    public class FoldersInOrderTests
    {
        private const string Mod = "BannerlordAccess";
        private const string Source = RepositoryTree.ModSource;

        private static readonly string Root = RepositoryTree.Root;

        /// <summary>Each folder's place in the order: a folder uses only those with a lower number.</summary>
        internal static readonly IReadOnlyDictionary<string, int> Place = new Dictionary<string, int>
        {
            ["Abstractions"] = 0,
            ["Services"] = 1,
            ["Audio"] = 2,
            ["Narration"] = 3,
            ["Adapters"] = 4,
            ["Input"] = 4,
            ["Hooks"] = 5,
            ["Start"] = 6,
        };

        /// <summary>
        /// The uses that still go against the order, each as "file uses folder", with its reason.
        /// A use that is gone has to leave the list. Empty since round 142, when the board game,
        /// the last screen that called one of the game's reads past any seam, went behind one.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, string> NotYet = new Dictionary<string, string>();

        private static readonly Regex Namespace = new Regex(@"^\s*namespace\s+([\w.]+)", RegexOptions.Multiline);
        private static readonly Regex Declaration = new Regex(
            @"\b(?:class|struct|interface|enum|record)\s+([A-Z]\w*)|\bdelegate\s+[\w<>\[\],.?\s]+?\s([A-Z]\w*)\s*[<(]", RegexOptions.Compiled);
        private static readonly Regex Using = new Regex(
            @"^\s*using\s+(static\s+)?(\w+\s*=\s*)?(BannerlordAccess(?:\.\w+)*)\s*;", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex Word = new Regex(@"(?<![\w.])[A-Z]\w*", RegexOptions.Compiled);
        private static readonly Regex Chain = new Regex(@"(?<![\w.])(?:global::)?([A-Z]\w*(?:\s*\.\s*[A-Z]\w*)+)", RegexOptions.Compiled);

        [Fact]
        public void Every_folder_uses_only_the_folders_before_it()
        {
            List<string> files = RepositoryTree.ModSourceFiles(Root);

            Dictionary<string, string> code = files.ToDictionary(
                name => name, name => CodeOf(RepositoryTree.Text(name)));
            IReadOnlyDictionary<string, HashSet<string>> types = TypesByNamespace(code.Values);

            var problems = new List<string>();
            var stillThere = new HashSet<string>();
            int uses = 0;
            foreach (KeyValuePair<string, string> file in code)
            {
                Match declared = Namespace.Match(file.Value);
                if (!declared.Success)
                {
                    problems.Add($"{file.Key}: no namespace was found in it.");
                    continue;
                }

                string own = declared.Groups[1].Value;
                string folder = Path.GetDirectoryName(file.Key.Substring(Source.Length))!.Replace('\\', '.');
                string expected = folder.Length == 0 ? Mod : Mod + "." + folder;
                if (own != expected)
                {
                    problems.Add($"{file.Key}: its namespace is {own}, and its folder says {expected}.");
                }

                string ownFolder = FolderOf(own);
                if (!Place.ContainsKey(ownFolder))
                {
                    problems.Add($"{file.Key}: its folder, {ownFolder}, has no place in the order.");
                    continue;
                }

                foreach (IGrouping<string, (string Folder, string Type)> used in UsesIn(file.Value, types).GroupBy(use => use.Folder))
                {
                    uses++;
                    string entry = $"{file.Key} uses {used.Key}";
                    if (!Place.TryGetValue(used.Key, out int place))
                    {
                        problems.Add($"{entry}, a folder with no place in the order.");
                    }
                    else if (place >= Place[ownFolder])
                    {
                        if (NotYet.ContainsKey(entry))
                        {
                            stillThere.Add(entry);
                        }
                        else
                        {
                            string named = string.Join(", ", used.Select(use => use.Type).Distinct().OrderBy(type => type, StringComparer.Ordinal));
                            problems.Add($"{entry}, which does not come before {ownFolder} in the order: {named}.");
                        }
                    }
                }
            }

            // 192 were counted when round 132 had moved the types, 189 before.
            Assert.True(uses >= 150, $"Only {uses} uses of one folder by a file of another were found.");
            problems.AddRange(NotYet.Keys.Where(entry => !stillThere.Contains(entry))
                .Select(entry => $"{entry}: listed as not yet in order, and it is in order now. Take it off the list."));
            Problems.AssertNone(problems);
        }

        /// <summary>
        /// What the root, ModRoot, uses of the code that needs the running game: the adapters, the
        /// hooks, and the start itself, SubModule. The start hands it the game's side behind seams,
        /// so that the tests can run it; and since the two share the last place, the order alone
        /// would let the root reach there too.
        /// </summary>
        internal static IEnumerable<string> GamesSideIn(string name, string code, IReadOnlyDictionary<string, HashSet<string>> types) =>
            UsesIn(code, types).Where(use => use.Folder == "Adapters" || use.Folder == "Hooks").Select(use => $"{use.Type} of {use.Folder}")
                .Concat(Regex.Matches(code, @"\bSubModule\b").Cast<Match>().Select(start => start.Value).Distinct())
                .Select(used => $"{name} uses {used}, which needs the running game. Have SubModule hand in what is needed of it, behind a seam.");

        /// <summary>The files beside the start, in the folder that has the last place in the order: ModRoot, and whatever else comes to lie there.</summary>
        internal static IEnumerable<string> BesideTheStart(IEnumerable<string> files) =>
            files.Where(name => name.StartsWith(Source, StringComparison.Ordinal) && name.IndexOf('/', Source.Length) < 0 && !RepositoryTree.NeedsTheGame(name));

        [Fact]
        public void The_root_uses_nothing_of_the_code_that_needs_the_running_game()
        {
            string CodeIn(string name) => CodeOf(RepositoryTree.Text(name));
            List<string> files = RepositoryTree.ModSourceFiles(Root);
            IReadOnlyDictionary<string, HashSet<string>> types = TypesByNamespace(files.Where(RepositoryTree.NeedsTheGame).Select(CodeIn));
            List<string> beside = BesideTheStart(files).ToList();

            Assert.Contains("BannerlordAccess.Abstractions.Adapters", types.Keys);
            Assert.Contains("BannerlordAccess.Hooks", types.Keys);
            Assert.Contains(Source + "ModRoot.cs", beside);
            Problems.AssertNone(beside.SelectMany(name => GamesSideIn(name, CodeIn(name), types)));
        }

        /// <summary>The folder a namespace of the mod's stands for: the adapters apart from the seams, all of Hooks as one, the mod's own namespace as the start.</summary>
        internal static string FolderOf(string ns)
        {
            if (ns == Mod)
            {
                return "Start";
            }

            string rest = ns.Substring(Mod.Length + 1);
            if (rest == "Abstractions.Adapters" || rest.StartsWith("Abstractions.Adapters.", StringComparison.Ordinal))
            {
                return "Adapters";
            }

            int dot = rest.IndexOf('.');
            return dot < 0 ? rest : rest.Substring(0, dot);
        }

        /// <summary>Every namespace's types, as the files' code declares them.</summary>
        internal static IReadOnlyDictionary<string, HashSet<string>> TypesByNamespace(IEnumerable<string> codes)
        {
            var types = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (string code in codes)
            {
                Match declared = Namespace.Match(code);
                if (!declared.Success)
                {
                    continue;
                }

                if (!types.TryGetValue(declared.Groups[1].Value, out HashSet<string>? names))
                {
                    names = new HashSet<string>(StringComparer.Ordinal);
                    types[declared.Groups[1].Value] = names;
                }

                names.UnionWith(TypesDeclaredIn(code));
            }

            return types;
        }

        /// <summary>The types a file's code declares at its namespace's own level, and not those nested in a type.</summary>
        internal static IEnumerable<string> TypesDeclaredIn(string code)
        {
            var depth = new int[code.Length];
            int level = 0;
            for (int index = 0; index < code.Length; index++)
            {
                depth[index] = level;
                level += code[index] == '{' ? 1 : code[index] == '}' ? -1 : 0;
            }

            return Declaration.Matches(code).Cast<Match>()
                .Where(match => depth[match.Index] == 1)
                .Select(match => match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value);
        }

        /// <summary>The uses a file's code makes of types that another folder declares, each as the folder and the type.</summary>
        internal static IEnumerable<(string Folder, string Type)> UsesIn(string code, IReadOnlyDictionary<string, HashSet<string>> types)
        {
            var found = new HashSet<(string Folder, string Type)>();
            Match declared = Namespace.Match(code);
            if (!declared.Success)
            {
                return found;
            }

            string own = declared.Groups[1].Value;
            string ownFolder = FolderOf(own);
            HashSet<string> ownTypes = types.TryGetValue(own, out HashSet<string>? mine) ? mine : new HashSet<string>();

            var reached = new List<string>();
            for (int dot = own.LastIndexOf('.'); dot > 0; dot = own.LastIndexOf('.', dot - 1))
            {
                reached.Add(own.Substring(0, dot));
            }

            foreach (Match line in Using.Matches(code))
            {
                string target = line.Groups[3].Value;
                if (line.Groups[1].Success || line.Groups[2].Success)
                {
                    AddNamed(found, types, target.Split('.'), "", ownFolder);
                    if (types.ContainsKey(target) && FolderOf(target) != ownFolder)
                    {
                        found.Add((FolderOf(target), "the namespace " + target));
                    }
                }
                else
                {
                    reached.Add(target);
                }
            }

            var words = new HashSet<string>(Word.Matches(code).Cast<Match>().Select(match => match.Value), StringComparer.Ordinal);
            foreach (string ns in reached.Distinct())
            {
                if (types.TryGetValue(ns, out HashSet<string>? names) && FolderOf(ns) != ownFolder)
                {
                    foreach (string type in names.Where(name => words.Contains(name) && !ownTypes.Contains(name)))
                    {
                        found.Add((FolderOf(ns), type));
                    }
                }
            }

            foreach (Match chain in Chain.Matches(code))
            {
                AddNamed(found, types, Regex.Split(chain.Groups[1].Value, @"\s*\.\s*"), own, ownFolder);
            }

            return found;
        }

        /// <summary>
        /// Adds the type a dotted name ends in, or goes on to, where its first parts name a
        /// namespace that the namespace <paramref name="from"/> reaches: from there outward,
        /// as the compiler looks.
        /// </summary>
        private static void AddNamed(HashSet<(string Folder, string Type)> found, IReadOnlyDictionary<string, HashSet<string>> types, string[] parts, string from, string ownFolder)
        {
            for (int split = parts.Length - 1; split >= 1; split--)
            {
                string prefix = string.Join(".", parts, 0, split);
                string? ns = Locate(prefix, from, types);
                if (ns != null && types[ns].Contains(parts[split]))
                {
                    if (FolderOf(ns) != ownFolder)
                    {
                        found.Add((FolderOf(ns), parts[split]));
                    }

                    return;
                }
            }
        }

        /// <summary>The namespace a dotted prefix names, looked for inside <paramref name="from"/> and then each of its parents, and last as a full name.</summary>
        private static string? Locate(string prefix, string from, IReadOnlyDictionary<string, HashSet<string>> types)
        {
            for (string scope = from; scope.Length > 0; scope = scope.Contains(".") ? scope.Substring(0, scope.LastIndexOf('.')) : "")
            {
                if (types.ContainsKey(scope + "." + prefix))
                {
                    return scope + "." + prefix;
                }
            }

            return types.ContainsKey(prefix) ? prefix : null;
        }

        private static readonly ConditionalWeakTable<string, string> Codes = new ConditionalWeakTable<string, string>();

        /// <summary>
        /// A file's code without its comments and without the text of its strings and characters; the
        /// code in an interpolated string's braces stays. A line that begins with #, such as a region's
        /// name, is no code either: an apostrophe in it begins no character. Five guards ask for the
        /// code of the same files, so it is kept for as long as the text itself is (RepositoryTree.Text).
        /// </summary>
        internal static string CodeOf(string text) => Codes.GetValue(text, WorkedOut);

        private static string WorkedOut(string text)
        {
            var code = new StringBuilder(text.Length);
            int index = 0;
            ReadCode(text, ref index, code, inHole: false);
            return code.ToString();
        }

        private static void ReadCode(string text, ref int index, StringBuilder code, bool inHole)
        {
            int braces = 0;
            while (index < text.Length)
            {
                char c = text[index];
                char next = index + 1 < text.Length ? text[index + 1] : '\0';
                char after = index + 2 < text.Length ? text[index + 2] : '\0';
                if ((c == '/' && next == '/') || (c == '#' && !inHole))
                {
                    while (index < text.Length && text[index] != '\n')
                    {
                        index++;
                    }
                }
                else if (c == '/' && next == '*')
                {
                    int end = text.IndexOf("*/", index + 2, StringComparison.Ordinal);
                    index = end < 0 ? text.Length : end + 2;
                    code.Append(' ');
                }
                else if (c == '\'')
                {
                    index++;
                    while (index < text.Length && text[index] != '\'')
                    {
                        index += text[index] == '\\' ? 2 : 1;
                    }

                    index++;
                    code.Append("' '");
                }
                else if (c == '"' || ((c == '$' || c == '@') && (next == '"' || ((next == '$' || next == '@') && after == '"'))))
                {
                    ReadString(text, ref index, code);
                }
                else if (inHole && c == '}' && braces == 0)
                {
                    index++;
                    return;
                }
                else
                {
                    braces += inHole && c == '{' ? 1 : inHole && c == '}' ? -1 : 0;
                    code.Append(c);
                    index++;
                }
            }
        }

        private static void ReadString(string text, ref int index, StringBuilder code)
        {
            bool verbatim = false;
            bool holes = false;
            while (text[index] != '"')
            {
                verbatim |= text[index] == '@';
                holes |= text[index] == '$';
                index++;
            }

            index++;
            code.Append('"');
            while (index < text.Length)
            {
                char c = text[index];
                char next = index + 1 < text.Length ? text[index + 1] : '\0';
                if (verbatim && c == '"' && next == '"')
                {
                    index += 2;
                }
                else if (!verbatim && c == '\\')
                {
                    index += 2;
                }
                else if (c == '"' || (!verbatim && c == '\n'))
                {
                    index++;
                    break;
                }
                else if (holes && c == '{' && next == '{')
                {
                    index += 2;
                }
                else if (holes && c == '{')
                {
                    index++;
                    code.Append(' ');
                    ReadCode(text, ref index, code, inHole: true);
                    code.Append(' ');
                }
                else
                {
                    index++;
                }
            }

            code.Append('"');
        }

        // ---- the pattern finds one ----

        private static readonly IReadOnlyDictionary<string, HashSet<string>> Planted = new Dictionary<string, HashSet<string>>
        {
            ["BannerlordAccess"] = new HashSet<string> { "ModRoot" },
            ["BannerlordAccess.Abstractions"] = new HashSet<string> { "IClock" },
            ["BannerlordAccess.Abstractions.Adapters"] = new HashSet<string> { "GameLocation" },
            ["BannerlordAccess.Services"] = new HashSet<string> { "LogService" },
            ["BannerlordAccess.Audio"] = new HashSet<string> { "PathBeacon" },
            ["BannerlordAccess.Narration"] = new HashSet<string> { "ScreenDescriptor" },
            ["BannerlordAccess.Hooks"] = new HashSet<string> { "RiderSteering" },
        };

        private static string InFile(string usings, string ns, string body) =>
            usings + "\n\nnamespace " + ns + "\n{\n    internal sealed class Planted\n    {\n        " + body + "\n    }\n}\n";

        [Theory]
        [InlineData("using BannerlordAccess.Narration;", "BannerlordAccess.Services", "private ScreenDescriptor _descriptor;", "Narration ScreenDescriptor")]
        [InlineData("", "BannerlordAccess.Services", "private string Name => Narration.ScreenDescriptor.Name;", "Narration ScreenDescriptor")]
        [InlineData("", "BannerlordAccess.Narration", "private object Map => BannerlordAccess.Abstractions.Adapters.GameLocation.Map;", "Adapters GameLocation")]
        [InlineData("", "BannerlordAccess.Narration", "private object Map => Abstractions.Adapters.GameLocation.Map;", "Adapters GameLocation")]
        [InlineData("", "BannerlordAccess.Narration", "private object Map => BannerlordAccess.Abstractions\n            .Adapters\n            .GameLocation.Map;", "Adapters GameLocation")]
        [InlineData("", "BannerlordAccess.Abstractions.Adapters", "private IClock _clock;", "Abstractions IClock")]
        [InlineData("", "BannerlordAccess.Services", "private string Line => $\"{Narration.ScreenDescriptor.Name} here\";", "Narration ScreenDescriptor")]
        [InlineData("", "BannerlordAccess.Services", "private string Line => $@\"{Audio.PathBeacon.BehindCue}\";", "Audio PathBeacon")]
        [InlineData("using static BannerlordAccess.Audio.PathBeacon;", "BannerlordAccess.Narration", "", "Audio PathBeacon")]
        [InlineData("using Beacon = BannerlordAccess.Audio.PathBeacon;", "BannerlordAccess.Narration", "", "Audio PathBeacon")]
        [InlineData("", "BannerlordAccess.Services", "private ModRoot _root;", "Start ModRoot")]
        [InlineData("", "BannerlordAccess.Services", "private string Cue => global::BannerlordAccess.Audio.PathBeacon.BehindCue;", "Audio PathBeacon")]
        [InlineData("using BannerlordAccess.Narration;", "BannerlordAccess.Services", "\n#region the player's own\n        private ScreenDescriptor _descriptor;\n#endregion", "Narration ScreenDescriptor")]
        [InlineData("using BannerlordAccess.Narration;", "BannerlordAccess.Services", "private string Count => $\"{_count:#,##0}\"; private ScreenDescriptor _descriptor;", "Narration ScreenDescriptor")]
        public void A_type_of_another_folder_that_a_file_reaches_and_names_is_a_use(string usings, string ns, string body, string use)
        {
            Assert.Equal(new[] { use }, UsesIn(CodeOf(InFile(usings, ns, body)), Planted).Select(found => found.Folder + " " + found.Type));
        }

        [Theory]
        [InlineData("using BannerlordAccess.Abstractions.Adapters;", "private object? Map => GameLocation.TopMapScreen();", "ModRoot uses GameLocation of Adapters")]
        [InlineData("", "private readonly Hooks.RiderSteering _steering;", "ModRoot uses RiderSteering of Hooks")]
        [InlineData("", "private SubModule? _start;", "ModRoot uses SubModule, ")]
        [InlineData("", "private BannerlordAccess.SubModule? _start;", "ModRoot uses SubModule, ")]
        public void The_root_is_kept_from_the_code_that_needs_the_running_game(string usings, string body, string problem)
        {
            Assert.StartsWith(problem, Assert.Single(GamesSideIn("ModRoot", CodeOf(InFile(usings, "BannerlordAccess", body)), Planted)));
        }

        [Fact]
        public void A_second_file_in_the_roots_folder_is_held_to_the_same()
        {
            string[] files = { "ModRoot.cs", "SubModule.cs", "ModRoot.Keys.cs", "Hooks/Planted.cs", "Services/Planted.cs" };

            Assert.Equal(new[] { Source + "ModRoot.cs", Source + "ModRoot.Keys.cs" }, BesideTheStart(files.Select(file => Source + file)));
        }

        // ---- and only that ----

        [Fact]
        public void The_root_may_use_every_other_folder()
        {
            Assert.Empty(GamesSideIn("ModRoot", CodeOf(InFile("using BannerlordAccess.Narration;", "BannerlordAccess", "private ScreenDescriptor _screen; private Audio.PathBeacon _beacon;")), Planted));
        }

        [Theory]
        [InlineData("using BannerlordAccess.Narration;", "BannerlordAccess.Services", "// ScreenDescriptor, and Narration.ScreenDescriptor")]
        [InlineData("using BannerlordAccess.Narration;", "BannerlordAccess.Services", "/* ScreenDescriptor */ private int _count;")]
        [InlineData("using BannerlordAccess.Narration;", "BannerlordAccess.Services", "private string Text => \"ScreenDescriptor, Narration.ScreenDescriptor\";")]
        [InlineData("using BannerlordAccess.Narration;", "BannerlordAccess.Services", "private string Text => @\"ScreenDescriptor \"\" Narration.ScreenDescriptor\";")]
        [InlineData("using BannerlordAccess.Narration;", "BannerlordAccess.Services", "private char Quote => '\"'; private string Text => \"ScreenDescriptor\";")]
        [InlineData("using BannerlordAccess.Narration;", "BannerlordAccess.Services", "private string Text => $\"{{ScreenDescriptor}}\";")]
        [InlineData("using BannerlordAccess.Narration;", "BannerlordAccess.Services", "private object Other => _settings.ScreenDescriptor;")]
        [InlineData("using BannerlordAccess.Narration;", "BannerlordAccess.Services", "\n#region what a ScreenDescriptor hands on\n#endregion")]
        [InlineData("using BannerlordAccess.Narration;", "BannerlordAccess.Services", "")]
        [InlineData("", "BannerlordAccess.Services", "private ScreenDescriptor _descriptor;")]
        [InlineData("", "BannerlordAccess.Narration", "private object Map => Adapters.GameLocation.Map;")]
        [InlineData("", "BannerlordAccess.Narration", "private ScreenDescriptor _descriptor;")]
        public void Nothing_else_is_a_use(string usings, string ns, string body)
        {
            Assert.Empty(UsesIn(CodeOf(InFile(usings, ns, body)), Planted));
        }

        [Theory]
        [InlineData("BannerlordAccess", "Start")]
        [InlineData("BannerlordAccess.Abstractions", "Abstractions")]
        [InlineData("BannerlordAccess.Abstractions.Adapters", "Adapters")]
        [InlineData("BannerlordAccess.Hooks.HarmonyPatches", "Hooks")]
        [InlineData("BannerlordAccess.Narration", "Narration")]
        public void A_namespace_stands_for_its_folder(string ns, string folder)
        {
            Assert.Equal(folder, FolderOf(ns));
        }

        [Fact]
        public void A_type_nested_in_another_is_not_one_of_the_namespace()
        {
            string code = CodeOf(
                "namespace BannerlordAccess.Audio\n{\n    internal sealed class PathBeacon\n    {\n        private sealed class Leg { }\n" +
                "        private enum State { On }\n    }\n\n    public enum RenderLayout { Stereo }\n\n" +
                "    public delegate string? Describe(object viewModel);\n}\n");

            Assert.Equal(new[] { "Describe", "PathBeacon", "RenderLayout" }, TypesDeclaredIn(code).OrderBy(type => type, StringComparer.Ordinal));
        }
    }
}
