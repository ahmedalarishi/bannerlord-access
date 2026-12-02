using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

// Dumps every type and member (public and non-public, declared only) of a set of
// reference assemblies to one sorted text file per assembly, so two game versions can
// be diffed line by line. Metadata only: nothing is executed.
// Usage: ApiDump <frameworkDir> <outDir> <assemblyDir> [<assemblyDir> ...]
internal static class Program
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
        | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static int Main(string[] args)
    {
        string frameworkDir = args[0];
        string outDir = args[1];
        Directory.CreateDirectory(outDir);

        var gameFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string dir in args.Skip(2))
        {
            foreach (string path in Directory.GetFiles(dir, "*.dll"))
            {
                if (!gameFiles.ContainsKey(Path.GetFileName(path)))
                {
                    gameFiles[Path.GetFileName(path)] = path;
                }
            }
        }

        var resolverPaths = new Dictionary<string, string>(gameFiles, StringComparer.OrdinalIgnoreCase);
        var frameworkFiles = Directory.GetFiles(frameworkDir, "*.dll").ToList();
        string facades = Path.Combine(frameworkDir, "Facades");
        if (Directory.Exists(facades))
        {
            frameworkFiles.AddRange(Directory.GetFiles(facades, "*.dll"));
        }

        foreach (string path in frameworkFiles)
        {
            if (!resolverPaths.ContainsKey(Path.GetFileName(path)))
            {
                resolverPaths[Path.GetFileName(path)] = path;
            }
        }

        using var context = new MetadataLoadContext(new PathAssemblyResolver(resolverPaths.Values), "mscorlib");
        foreach (string file in gameFiles.Values.OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            Assembly assembly;
            try
            {
                assembly = context.LoadFromAssemblyPath(file);
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"skip {Path.GetFileName(file)}: {exception.GetType().Name}");
                continue;
            }

            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                types = exception.Types.Where(t => t != null).ToArray()!;
                Console.Error.WriteLine($"{Path.GetFileName(file)}: {exception.LoaderExceptions.Length} types failed to load");
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"{Path.GetFileName(file)}: {exception.GetType().Name}");
                continue;
            }

            var lines = new List<string>();
            foreach (Type type in types)
            {
                string typeName = Name(type);
                string kind = Safe(() => type.IsEnum ? "enum" : type.IsInterface ? "interface" : type.IsValueType ? "struct" : "class");
                lines.Add($"T {typeName} [{kind}] : {Safe(() => type.BaseType == null ? string.Empty : Name(type.BaseType))}");
                Collect(lines, typeName, "fields", () => type.GetFields(All).Select(f =>
                    $"F {typeName}::{f.Name} : {Safe(() => Name(f.FieldType))}{(f.IsStatic ? " static" : string.Empty)}"
                    + $"{(f.IsLiteral ? " = " + Safe(() => Convert.ToString(f.GetRawConstantValue()) ?? "null") : string.Empty)} {Access(f)}"));
                Collect(lines, typeName, "properties", () => type.GetProperties(All).Select(p =>
                    $"P {typeName}::{p.Name} : {Safe(() => Name(p.PropertyType))} {{"
                    + $"{(p.GetMethod != null ? Access(p.GetMethod) + " get;" : string.Empty)}"
                    + $"{(p.SetMethod != null ? " " + Access(p.SetMethod) + " set;" : string.Empty)}}}"));
                Collect(lines, typeName, "methods", () => type.GetMethods(All).Select(m =>
                    $"M {typeName}::{m.Name}{(m.IsGenericMethodDefinition ? "`" + m.GetGenericArguments().Length : string.Empty)}"
                    + $"({Parameters(m)}) : {Safe(() => Name(m.ReturnType))}{(m.IsStatic ? " static" : string.Empty)} {Access(m)}"));
                Collect(lines, typeName, "constructors", () => type.GetConstructors(All).Select(c =>
                    $"C {typeName}::{c.Name}({Parameters(c)}) {Access(c)}"));
                Collect(lines, typeName, "events", () => type.GetEvents(All).Select(e =>
                    $"E {typeName}::{e.Name} : {Safe(() => Name(e.EventHandlerType!))}"));
            }

            lines.Sort(StringComparer.Ordinal);
            File.WriteAllLines(Path.Combine(outDir, Path.GetFileNameWithoutExtension(file) + ".txt"), lines);
        }

        return 0;
    }

    private static void Collect(List<string> lines, string typeName, string what, Func<IEnumerable<string>> read)
    {
        try
        {
            lines.AddRange(read());
        }
        catch (Exception exception)
        {
            lines.Add($"! {typeName} {what}: {exception.GetType().Name}");
        }
    }

    private static string Parameters(MethodBase method) =>
        Safe(() => string.Join(", ", method.GetParameters().Select(p => Name(p.ParameterType))));

    private static string Name(Type type) => type.FullName ?? type.ToString();

    private static string Safe(Func<string> read)
    {
        try
        {
            return read();
        }
        catch (Exception exception)
        {
            return "?" + exception.GetType().Name;
        }
    }

    private static string Access(MethodBase method) =>
        method.IsPublic ? "public" : method.IsFamily ? "protected" : method.IsAssembly ? "internal"
        : method.IsFamilyOrAssembly ? "protected internal" : method.IsFamilyAndAssembly ? "private protected" : "private";

    private static string Access(FieldInfo field) =>
        field.IsPublic ? "public" : field.IsFamily ? "protected" : field.IsAssembly ? "internal"
        : field.IsFamilyOrAssembly ? "protected internal" : field.IsFamilyAndAssembly ? "private protected" : "private";
}
