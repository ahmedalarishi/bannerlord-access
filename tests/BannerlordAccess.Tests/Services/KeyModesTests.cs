using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Which modes are on now, and what that makes of a chord (round 148): whether it acts, and
    /// whether its key is the mod's alone. While the modes are not in use, for either reason,
    /// every key acts as it did before there were any.
    /// </summary>
    public class KeyModesTests
    {
        private static readonly KeyChord Plain = Key.M;
        private static readonly KeyChord Shared = KeyChord.TakenIn(KeyMode.Combat, Key.P);
        private static readonly KeyChord Letter = KeyChord.OnlyIn(KeyMode.Combat, Key.J);
        private static readonly KeyChord Switch = KeyChord.TakenIn(KeyMode.Always, KeyChord.Ctrl(Key.N));

        private readonly KeyModes _modes = new KeyModes();

        /// <summary>What the modes make of the four kinds of chord, in their order: "acts" or "rests", and "alone" where the key is the mod's alone.</summary>
        private string Now => string.Join(", ", Word(Plain), Word(Shared), Word(Letter), Word(Switch));

        private string Word(KeyChord chord) => (_modes.IsLive(chord) ? "acts" : "rests") + (_modes.IsTaken(chord) ? " alone" : string.Empty);

        [Fact]
        public void Until_the_modes_are_in_use_every_chord_acts_and_no_key_is_taken()
        {
            Assert.Equal("SwitchedOff", _modes.Use.ToString());
            Assert.Equal("acts, acts, acts, acts", Now);

            _modes.Set(KeyMode.Combat, on: true);
            Assert.Equal("acts, acts, acts, acts", Now);
        }

        [Theory]
        [InlineData("SwitchedOff")]
        [InlineData("NotAvailable")]
        public void Modes_that_are_switched_off_or_not_available_change_nothing(string use)
        {
            _modes.Set(KeyMode.Combat, on: true);
            _modes.Use = KeyModeUse.InUse;
            _modes.Use = (KeyModeUse)Enum.Parse(typeof(KeyModeUse), use);

            Assert.Equal("acts, acts, acts, acts", Now);
        }

        [Fact]
        public void A_chord_of_a_mode_rests_while_the_mode_is_off_and_is_the_mods_alone_while_it_is_on()
        {
            _modes.Use = KeyModeUse.InUse;
            Assert.Equal("acts, acts, rests, acts alone", Now);

            _modes.Set(KeyMode.Combat, on: true);
            Assert.Equal("acts, acts alone, acts alone, acts alone", Now);

            _modes.Set(KeyMode.Combat, on: false);
            Assert.Equal("acts, acts, rests, acts alone", Now);
        }

        /// <summary>
        /// Round 150, the owner's choice: a screen can take keys of every screen from the game
        /// while it is up, as the deployment screen takes Enter. Its mode comes and goes with the
        /// screen, apart from the combat mode.
        /// </summary>
        [Fact]
        public void A_chord_of_the_screen_mode_is_the_mods_alone_while_a_screen_that_takes_it_is_up()
        {
            KeyChord enter = KeyChord.TakenIn(KeyMode.Screen, Key.Enter);
            _modes.Use = KeyModeUse.InUse;
            Assert.Equal("acts", Word(enter));

            _modes.Set(KeyMode.Screen, on: true);
            Assert.Equal("acts alone", Word(enter));
            Assert.Equal("acts, acts, rests, acts alone", Now);

            _modes.Set(KeyMode.Combat, on: true);
            _modes.Set(KeyMode.Screen, on: false);
            Assert.Equal("acts", Word(enter));
            Assert.Equal("acts, acts alone, acts alone, acts alone", Now);
        }

        /// <summary>
        /// Round 158, the owner's choice: on a row of a menu that waits Space only chooses, and
        /// the game, whose time key it is there, does not see it. That mode is apart from the
        /// others too.
        /// </summary>
        [Fact]
        public void A_chord_of_a_waits_row_is_the_mods_alone_while_such_a_row_has_the_focus()
        {
            KeyChord space = KeyChord.TakenIn(KeyMode.WaitRow, Key.Space);
            _modes.Use = KeyModeUse.InUse;
            _modes.Set(KeyMode.Combat, on: true);
            _modes.Set(KeyMode.Screen, on: true);
            Assert.Equal("acts", Word(space));

            _modes.Set(KeyMode.Combat, on: false);
            _modes.Set(KeyMode.Screen, on: false);
            _modes.Set(KeyMode.WaitRow, on: true);
            Assert.Equal("acts alone", Word(space));
            Assert.Equal("acts, acts, rests, acts alone", Now);

            _modes.Set(KeyMode.WaitRow, on: false);
            Assert.Equal("acts", Word(space));
        }

        [Fact]
        public void A_key_that_is_always_the_mods_needs_no_mode_and_none_can_be_switched_for_it()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _modes.Set(KeyMode.Always, on: false));
        }

        /// <summary>
        /// While a player types, in a text field of the game, the console or the search, a key
        /// they chose without Ctrl rests, so that it is typed (round 153). With Ctrl it acts.
        /// A key of the catalog's own is left to its table, which knows what typing means there.
        /// </summary>
        [Theory]
        [InlineData("InUse")]
        [InlineData("SwitchedOff")]
        public void While_a_player_types_a_key_they_chose_without_Ctrl_rests_and_is_not_taken(string use)
        {
            _modes.Use = (KeyModeUse)Enum.Parse(typeof(KeyModeUse), use);
            KeyChord letter = KeyChord.TakenIn(KeyMode.Always, new KeyChord(Key.K, isChosen: true));
            KeyChord shifted = KeyChord.TakenIn(KeyMode.Always, new KeyChord(Key.K, KeyModifiers.Shift, isChosen: true));
            KeyChord withCtrl = KeyChord.TakenIn(KeyMode.Always, new KeyChord(Key.K, KeyModifiers.Ctrl, isChosen: true));
            KeyChord catalogs = KeyChord.TakenIn(KeyMode.Always, Key.K);
            bool inUse = _modes.Use == KeyModeUse.InUse;

            _modes.IsTyping = true;
            Assert.False(_modes.IsLive(letter));
            Assert.False(_modes.IsTaken(letter));
            Assert.False(_modes.IsLive(shifted));
            Assert.False(_modes.IsTaken(shifted));
            Assert.True(_modes.IsLive(withCtrl));
            Assert.Equal(inUse, _modes.IsTaken(withCtrl));
            Assert.True(_modes.IsLive(catalogs));
            Assert.Equal(inUse, _modes.IsTaken(catalogs));

            _modes.IsTyping = false;
            Assert.True(_modes.IsLive(letter));
            Assert.Equal(inUse, _modes.IsTaken(letter));
        }

        /// <summary>
        /// While a player chooses a key on the Controls tab (round 153), every chord rests and no
        /// key is the mod's alone: the key they press is the choice and nothing else.
        /// </summary>
        [Fact]
        public void While_a_key_is_chosen_every_chord_rests_and_no_key_is_taken()
        {
            _modes.Use = KeyModeUse.InUse;
            _modes.Set(KeyMode.Combat, on: true);
            Assert.Equal("acts, acts alone, acts alone, acts alone", Now);

            _modes.IsChoosingAKey = true;
            Assert.Equal("rests, rests, rests, rests", Now);

            _modes.IsChoosingAKey = false;
            Assert.Equal("acts, acts alone, acts alone, acts alone", Now);
        }
    }
}
