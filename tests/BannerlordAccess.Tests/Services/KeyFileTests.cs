using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// keys.txt (round 153, stage two of docs/INPUT-SYSTEM.md): the keys a player chose on the
    /// Controls tab, beside settings.txt. It holds only what differs from the catalog, and a line
    /// the mod cannot use is passed over, its key keeping its default, by the plan the owner
    /// approved. The lines are judged together, so their order does not matter.
    /// </summary>
    public class KeyFileTests
    {
        private readonly KeyBindings _bindings = new KeyBindings(KeyActions.All);

        private static KeySlot Slot(KeyAction action) => action.Slots[0];

        private static KeySlot SlotNamed(string id) => KeyActions.All.SelectMany(action => action.Slots).Single(slot => slot.Id == id);

        /// <summary>The keys of the slot now, as they are written down.</summary>
        private string KeysOf(KeySlot slot) => string.Join(", ", _bindings.Of(slot));

        private IReadOnlyList<string> Load(params string[] lines) => KeyFile.Load(string.Join("\r\n", lines), _bindings);

        [Fact]
        public void TheFileSaysWhatItIs_AndHoldsAChosenKeyALineEach_InTheOrderOfTheTabsRows()
        {
            KeyChoices choices = KeyChoices.None
                .With(SlotNamed("Scene.Thrust.Combat"), KeyChord.Ctrl(Key.K))
                .WithNoKey(Slot(SceneActions.TurnToPath))
                .With(Slot(SceneActions.NextTarget), Key.F10);

            string written = KeyFile.Write(choices, KeyActions.All);

            Assert.Equal(
                new[]
                {
                    "# Bannerlord Access: the keys chosen on the Controls tab of the mod's options, Ctrl plus F11 in the game.",
                    "# Only a key that differs from its default stands here: its name, =, and the key, such as Ctrl+K or Shift+F10, or none for no key.",
                    "# Without its line a key has its default again.",
                    "Scene.NextTarget=F10",
                    "Scene.TurnToPath=none",
                    "Scene.Thrust.Combat=Ctrl+K",
                },
                written.Split(new[] { "\r\n" }, System.StringSplitOptions.RemoveEmptyEntries));
        }

        [Fact]
        public void WhatIsWritten_IsReadBackAsItWas()
        {
            KeyChoices choices = KeyChoices.None
                .With(SlotNamed("Scene.Thrust.Combat"), KeyChord.Ctrl(Key.K))
                .WithNoKey(Slot(SceneActions.TurnToPath))
                .With(Slot(SceneActions.NextTarget), new KeyChord(Key.F10, KeyModifiers.Ctrl | KeyModifiers.Shift));

            IReadOnlyList<string> problems = KeyFile.Load(KeyFile.Write(choices, KeyActions.All), _bindings);

            Assert.Empty(problems);
            Assert.Equal(3, _bindings.Choices.Count);
            Assert.Equal("Ctrl+Shift+F10", KeysOf(Slot(SceneActions.NextTarget)));
            Assert.Equal(string.Empty, KeysOf(Slot(SceneActions.TurnToPath)));
            Assert.Equal("Ctrl+K", KeysOf(SlotNamed("Scene.Thrust.Combat")));
        }

        [Fact]
        public void AHandWrittenLine_MayHaveSpacesAndAnyCase_AndCommentsAndEmptyLinesArePassedOver()
        {
            IReadOnlyList<string> problems = Load("# mine", string.Empty, "  scene.nexttarget = shift+f10  ", "Scene.TurnToPath=NONE");

            Assert.Empty(problems);
            Assert.Equal("Shift+F10", KeysOf(Slot(SceneActions.NextTarget)));
            Assert.Equal(string.Empty, KeysOf(Slot(SceneActions.TurnToPath)));
        }

        [Theory]
        [InlineData("Scene.NoSuchKey=K", "the mod has no key of that name")]
        [InlineData("Scene.NextTarget", "it has no =")]
        [InlineData("Scene.NextTarget=Ctrl+Nothing", "the mod cannot name that key")]
        [InlineData("Scene.NextTarget=Alt+K", "the mod cannot name that key")]
        [InlineData("Scene.NextTarget=28", "the mod cannot name that key")]
        [InlineData("Scene.NextTarget=F11", "the mod never keeps F11 from the game")]
        [InlineData("Scene.NextTarget=Down", "Down stays the key of Scene.TiltDown")]
        [InlineData("Map.Travel=Enter", "Enter stays the key of Screen.Confirm")]
        public void ALineTheModCannotUse_IsPassedOver_AndToldWithItsNumber(string line, string why)
        {
            IReadOnlyList<string> problems = Load("# mine", line, "Scene.TurnToPath=F10");

            Assert.Equal(new[] { $"keys.txt, line 2, {line}: {why}; the line is passed over." }, problems);
            Assert.Equal("CloseBraces", KeysOf(Slot(SceneActions.NextTarget)));
            Assert.Equal("F10", KeysOf(Slot(SceneActions.TurnToPath)));
        }

        [Fact]
        public void TwoLinesWithOneKey_AreBothPassedOver()
        {
            IReadOnlyList<string> problems = Load("Scene.NextTarget=F10", "Scene.PreviousTarget=F10");

            Assert.Equal(
                new[]
                {
                    "keys.txt, line 1, Scene.NextTarget=F10: Scene.PreviousTarget has that key too; the line is passed over.",
                    "keys.txt, line 2, Scene.PreviousTarget=F10: Scene.NextTarget has that key too; the line is passed over.",
                },
                problems);
            Assert.Equal(0, _bindings.Choices.Count);
        }

        [Theory]
        [InlineData("Scene.NextTarget=M", "Scene.TurnToPath=F10")]
        [InlineData("Scene.TurnToPath=F10", "Scene.NextTarget=M")]
        [InlineData("Scene.TurnToPath=none", "Scene.NextTarget=M")]
        public void AKeyAnotherSlotStartsWith_Holds_WhereTheFileGivesThatSlotAnother(string first, string second)
        {
            IReadOnlyList<string> problems = Load(first, second);

            Assert.Empty(problems);
            Assert.Equal("M", KeysOf(Slot(SceneActions.NextTarget)));
        }

        /// <summary>A line passed over gives a slot its default back, which another line may have: that line is judged again.</summary>
        [Fact]
        public void ALinePassedOver_GivesItsDefaultBack_AndALineThatHasItIsPassedOverToo()
        {
            IReadOnlyList<string> problems = Load("Scene.TurnToPath=F11", "Scene.NextTarget=M");

            Assert.Equal(
                new[]
                {
                    "keys.txt, line 1, Scene.TurnToPath=F11: the mod never keeps F11 from the game; the line is passed over.",
                    "keys.txt, line 2, Scene.NextTarget=M: Scene.TurnToPath has that key too; the line is passed over.",
                },
                problems);
            Assert.Equal("M", KeysOf(Slot(SceneActions.TurnToPath)));
            Assert.Equal("CloseBraces", KeysOf(Slot(SceneActions.NextTarget)));
        }

        [Fact]
        public void ALineWithTheKeysOwnDefault_IsNoChoice()
        {
            IReadOnlyList<string> problems = Load("Scene.NextTarget=CloseBraces");

            Assert.Empty(problems);
            Assert.Equal(0, _bindings.Choices.Count);
        }

        [Fact]
        public void AKeyNamedTwice_TheLaterLineHolds()
        {
            IReadOnlyList<string> problems = Load("Scene.NextTarget=F10", "Scene.NextTarget=Ctrl+F10");

            Assert.Equal(new[] { "keys.txt, line 1, Scene.NextTarget=F10: line 2 names the same key again, and holds; the line is passed over." }, problems);
            Assert.Equal("Ctrl+F10", KeysOf(Slot(SceneActions.NextTarget)));
        }
    }
}
