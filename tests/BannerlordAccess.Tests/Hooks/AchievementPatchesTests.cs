using System;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Hooks.HarmonyPatches;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Hooks
{
    /// <summary>
    /// The achievement patches are opt-in only. Harmony's PatchAll applies every class
    /// carrying a HarmonyPatch attribute in the assembly; the guarantee that a player
    /// who never switched the setting on is untouched rests on this class carrying
    /// none, so it can only ever be applied by hand behind the settings switch, and on
    /// that switch defaulting to off.
    /// </summary>
    public class AchievementPatchesTests
    {
        [Fact]
        public void TheOptInPatchesCarryNoHarmonyAttributes_SoPatchAllNeverAppliesThem()
        {
            Type type = typeof(AchievementPatches);

            Assert.DoesNotContain(type.GetCustomAttributesData(), IsHarmonyAttribute);
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                Assert.DoesNotContain(method.GetCustomAttributesData(), IsHarmonyAttribute);
            }
        }

        [Fact]
        public void TheSwitchIsOffUntilAPlayerTurnsItOn()
        {
            Assert.False(new ModSettings().EnableAchievements);
            Assert.False(ModSettings.Parse("# an empty settings file\n").EnableAchievements);
        }

        private static bool IsHarmonyAttribute(CustomAttributeData attribute)
        {
            return attribute.AttributeType.Name.StartsWith("Harmony", StringComparison.Ordinal);
        }
    }
}
