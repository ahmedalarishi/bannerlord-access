using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>A chord (round 146): its two forms, when it is met, and which of two goes before the other.</summary>
    public class KeyChordTests
    {
        /// <summary>Modifiers from their names, as "Ctrl Shift": a public test method cannot take the enumeration itself.</summary>
        private static KeyModifiers Modifiers(string names) => names.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Aggregate(KeyModifiers.None, (all, name) => all | (KeyModifiers)Enum.Parse(typeof(KeyModifiers), name));

        [Theory]
        [InlineData(Key.F11, "", "F11", "F11")]
        [InlineData(Key.F11, "Ctrl", "Ctrl+F11", "Ctrl plus F11")]
        [InlineData(Key.F11, "Ctrl Shift", "Ctrl+Shift+F11", "Ctrl plus Shift plus F11")]
        [InlineData(Key.CloseBraces, "Shift", "Shift+CloseBraces", "Shift plus right bracket")]
        [InlineData(Key.Numpad5, "", "Numpad5", "Numpad 5")]
        public void A_chord_has_one_written_and_one_spoken_form(Key key, string modifiers, string written, string spoken)
        {
            var chord = new KeyChord(key, Modifiers(modifiers));

            Assert.Equal(written, chord.ToString());
            Assert.Equal(spoken, chord.Spoken);
        }

        [Fact]
        public void The_catalogs_short_ways_to_write_a_chord()
        {
            KeyChord alone = Key.M;

            Assert.Equal((Key.M, KeyModifiers.None, false), (alone.Key, alone.Modifiers, alone.IsExact));
            Assert.Equal((Key.M, KeyModifiers.Shift, false), Parts(KeyChord.Shift(Key.M)));
            Assert.Equal((Key.M, KeyModifiers.Ctrl, false), Parts(KeyChord.Ctrl(Key.M)));
            Assert.Equal((Key.M, KeyModifiers.Ctrl | KeyModifiers.Shift, false), Parts(KeyChord.CtrlShift(Key.M)));
            Assert.Equal((Key.M, KeyModifiers.None, true), Parts(KeyChord.Only(Key.M)));
        }

        private static (Key Key, KeyModifiers Modifiers, bool IsExact) Parts(KeyChord chord) => (chord.Key, chord.Modifiers, chord.IsExact);

        [Fact]
        public void A_chord_can_name_the_mode_in_which_its_key_is_the_mods_alone()
        {
            KeyChord plain = KeyChord.Shift(Key.M);
            KeyChord taken = KeyChord.TakenIn(KeyMode.Combat, KeyChord.Shift(Key.M));
            KeyChord only = KeyChord.OnlyIn(KeyMode.Combat, KeyChord.Only(Key.J));

            Assert.Equal((null, false), (plain.Mode, plain.RestsOutsideItsMode));
            Assert.Equal((KeyMode.Combat, false), (taken.Mode!.Value, taken.RestsOutsideItsMode));
            Assert.Equal((KeyMode.Combat, true), (only.Mode!.Value, only.RestsOutsideItsMode));

            // The rest of the chord stays as it was, and so do its two forms.
            Assert.Equal((Key.M, KeyModifiers.Shift, false), Parts(taken));
            Assert.Equal((Key.J, KeyModifiers.None, true), Parts(only));
            Assert.Equal("Shift+M", taken.ToString());
            Assert.Equal("Shift plus M", taken.Spoken);
        }

        /// <summary>The modifiers of a chord, what is held, whether the chord is met, and whether it is when it is exact.</summary>
        [Theory]
        [InlineData("", "", true, true)]
        [InlineData("", "Shift", true, false)]
        [InlineData("", "Ctrl", true, false)]
        [InlineData("", "Ctrl Shift", true, false)]
        [InlineData("Shift", "", false, false)]
        [InlineData("Shift", "Shift", true, true)]
        [InlineData("Shift", "Ctrl", false, false)]
        [InlineData("Shift", "Ctrl Shift", true, false)]
        [InlineData("Ctrl", "", false, false)]
        [InlineData("Ctrl", "Shift", false, false)]
        [InlineData("Ctrl", "Ctrl", true, true)]
        [InlineData("Ctrl", "Ctrl Shift", true, false)]
        [InlineData("Ctrl Shift", "Shift", false, false)]
        [InlineData("Ctrl Shift", "Ctrl", false, false)]
        [InlineData("Ctrl Shift", "Ctrl Shift", true, true)]
        public void A_chord_is_met_when_its_modifiers_are_held_and_an_exact_one_when_no_other_is(
            string modifiers, string held, bool met, bool metWhenExact)
        {
            Assert.Equal(met, new KeyChord(Key.M, Modifiers(modifiers)).IsMetBy(Modifiers(held)));
            Assert.Equal(metWhenExact, new KeyChord(Key.M, Modifiers(modifiers), isExact: true).IsMetBy(Modifiers(held)));
        }

        [Fact]
        public void A_key_of_the_games_starts_on_the_key_the_game_gives_it_and_one_without_a_name_has_none()
        {
            KeyChord drop = KeyChord.OfTheGame(GameKeyId.DropWeapon);

            Assert.Equal(Key.G, drop.Key);
            Assert.Equal(GameKeyId.DropWeapon, drop.GameKey);
            Assert.Throws<ArgumentException>(() => KeyChord.OfTheGame(GameKeyId.SheathWeapon));
        }

        /// <summary>Each chord goes before all that stand after it, and before none that stand ahead of it.</summary>
        [Fact]
        public void The_chord_with_the_most_modifiers_goes_first_and_of_as_many_the_one_with_Ctrl()
        {
            KeyChord[] inOrder = { KeyChord.CtrlShift(Key.M), KeyChord.Ctrl(Key.M), KeyChord.Shift(Key.M), Key.M };

            for (int first = 0; first < inOrder.Length; first++)
            {
                for (int second = 0; second < inOrder.Length; second++)
                {
                    Assert.Equal(first < second, inOrder[first].GoesBefore(inOrder[second]));
                }
            }
        }
    }
}
