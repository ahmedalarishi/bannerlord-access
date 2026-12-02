using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Services;
using BannerlordAccess.Setup.Core;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Every text the mod and the setup program hand to a native library goes as Unicode
    /// (round 113). A path handed over in the machine's own code page loses every letter
    /// that code page does not have, and a player's folders may be named in any script.
    /// Such a fault would not show where the machine's own code page holds the letters
    /// of its own folders.
    /// </summary>
    public class NativeBindingsTests
    {
        private static readonly Assembly Mod = typeof(TolkNative).Assembly;
        private static readonly Assembly SetupProgram = typeof(SteamLibraries).Assembly;

        [Fact]
        public void The_library_loader_is_the_Unicode_call()
        {
            DllImportAttribute import = ImportOf(typeof(TolkNative), "LoadLibraryW");

            Assert.Equal("kernel32.dll", import.Value);
            Assert.Equal(CharSet.Unicode, import.CharSet);
            Assert.Equal("LoadLibraryW", import.EntryPoint);
        }

        [Fact]
        public void The_call_that_names_the_sound_librarys_settings_is_the_Unicode_call()
        {
            DllImportAttribute import = ImportOf(typeof(CRuntime), "_wputenv_s");

            Assert.Equal("msvcrt.dll", import.Value);
            Assert.Equal(CharSet.Unicode, import.CharSet);
            Assert.Equal("_wputenv_s", import.EntryPoint);
        }

        [Fact]
        public void Every_text_handed_to_a_native_library_goes_as_Unicode()
        {
            List<MethodInfo> bindings = Bindings(Mod).Concat(Bindings(SetupProgram)).ToList();

            // A moved class must not pass as "every binding is fine".
            Assert.True(bindings.Count >= 40, $"Only {bindings.Count} native bindings were found.");
            Problems.AssertNone(bindings.SelectMany(ProblemsOfTextParameters));
        }

        [Fact]
        public void A_binding_that_hands_text_over_in_the_machines_code_page_is_found()
        {
            MethodInfo plain = typeof(Planted).GetMethod(nameof(Planted.TakesTextInTheCodePage), BindingFlags.Static | BindingFlags.NonPublic)!;
            MethodInfo wide = typeof(Planted).GetMethod(nameof(Planted.TakesTextAsUnicode), BindingFlags.Static | BindingFlags.NonPublic)!;
            MethodInfo marked = typeof(Planted).GetMethod(nameof(Planted.TakesTextMarkedWide), BindingFlags.Static | BindingFlags.NonPublic)!;

            string problem = Assert.Single(ProblemsOfTextParameters(plain));
            Assert.Contains("TakesTextInTheCodePage hands its text \"path\" to a native library in the machine's own code page", problem);
            Assert.Empty(ProblemsOfTextParameters(wide));
            Assert.Empty(ProblemsOfTextParameters(marked));
        }

        private static DllImportAttribute ImportOf(Type type, string method)
        {
            MethodInfo binding = type.GetMethod(method, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException($"{type.Name}.{method} is gone.");
            return binding.GetCustomAttribute<DllImportAttribute>()
                ?? throw new InvalidOperationException($"{type.Name}.{method} is no native binding.");
        }

        private static IEnumerable<MethodInfo> Bindings(Assembly assembly)
        {
            return LoadableTypes(assembly)
                .SelectMany(type => type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                .Where(method => method.GetCustomAttribute<DllImportAttribute>() != null);
        }

        /// <summary>
        /// The mod's types that load without the game. The ones built on the game's own types
        /// cannot be loaded here; they are the game-facing hooks, and none of them binds a
        /// native library: the test below counts the bindings it finds.
        /// </summary>
        private static IEnumerable<Type> LoadableTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                return exception.Types.Where(type => type != null)!;
            }
        }

        private static IEnumerable<string> ProblemsOfTextParameters(MethodInfo binding)
        {
            DllImportAttribute import = binding.GetCustomAttribute<DllImportAttribute>()!;
            foreach (ParameterInfo parameter in binding.GetParameters().Where(parameter => parameter.ParameterType == typeof(string)))
            {
                MarshalAsAttribute? marshal = parameter.GetCustomAttribute<MarshalAsAttribute>();
                bool wide = import.CharSet == CharSet.Unicode || marshal?.Value == UnmanagedType.LPWStr;
                if (!wide)
                {
                    yield return $"{binding.DeclaringType!.Name}.{binding.Name} hands its text \"{parameter.Name}\" to a native library in the machine's own code page. "
                        + "Declare the binding with CharSet.Unicode and bind the library's wide call.";
                }
            }
        }

        private static class Planted
        {
            [DllImport("nothing.dll")]
            internal static extern int TakesTextInTheCodePage(string path);

            [DllImport("nothing.dll", CharSet = CharSet.Unicode)]
            internal static extern int TakesTextAsUnicode(string path);

            [DllImport("nothing.dll")]
            internal static extern int TakesTextMarkedWide([MarshalAs(UnmanagedType.LPWStr)] string path);
        }
    }
}
