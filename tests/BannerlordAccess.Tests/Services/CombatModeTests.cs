using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The combat mode of a scene (round 148, stage five of docs/INPUT-SYSTEM.md): when it goes
    /// on and off by itself, how long a switch by hand holds, and what the player hears of it.
    /// The rules are the owner's answers of that round. Which keys it takes is held by
    /// CombatModeKeysTests.
    /// </summary>
    public class CombatModeTests
    {
        private const string On = "High: Combat mode on.";
        private const string Off = "High: Combat mode off.";
        private const string OnByHand = "Interrupt: Combat mode on.";
        private const string OffByHand = "Interrupt: Combat mode off.";
        private const string NotAvailable = "Combat mode is not available: the game hears the fight's keys as well.";

        private static readonly KeyChord Letter = KeyChord.OnlyIn(KeyMode.Combat, Key.J);

        private readonly KeyModes _modes = new KeyModes { Use = KeyModeUse.InUse };
        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly CombatMode _mode;

        public CombatModeTests()
        {
            _mode = new CombatMode(_modes, _screenReader);
            _mode.BeginScene(isUnmarkedFight: false);
        }

        /// <summary>Whether the fight has its keys for itself.</summary>
        private bool IsOn => _modes.IsTaken(Letter);

        /// <summary>One frame of the scene, with the game's mark; and what was said in it.</summary>
        private string Frame(SceneMark mark, bool keysAreLive = true, bool inPhotoMode = false)
        {
            _mode.Follow(mark, inPhotoMode, keysAreLive);
            return Said();
        }

        /// <summary>An arena's round ends, or a brawl, and the game begins the talk after it in the same go: no frame shows the mark between the two.</summary>
        private void TheFightEndsInATalk()
        {
            _mode.MarkChanged(SceneMark.StartUp);
            _mode.MarkChanged(SceneMark.Conversation);
        }

        private string SwitchByHand()
        {
            _mode.Toggle();
            return Said();
        }

        private string Said()
        {
            string said = string.Join(", ", _screenReader.Announced.Select(line => $"{line.Priority}: {line.Text}"));
            _screenReader.Announced.Clear();
            return said;
        }

        // ---- by itself ----

        [Theory]
        [InlineData(SceneMark.Battle)]
        [InlineData(SceneMark.Tournament)]
        [InlineData(SceneMark.Duel)]
        [InlineData(SceneMark.Stealth)]
        public void Where_the_game_marks_a_fight_or_stealth_it_comes_on_and_goes_with_the_mark(SceneMark fight)
        {
            Assert.Equal(string.Empty, Frame(SceneMark.StartUp));
            Assert.False(IsOn);

            Assert.Equal(On, Frame(fight));
            Assert.True(IsOn);
            Assert.Equal(string.Empty, Frame(fight));
            Assert.True(IsOn);

            Assert.Equal(Off, Frame(SceneMark.StartUp));
            Assert.False(IsOn);
            Assert.Equal(string.Empty, Frame(SceneMark.StartUp));
        }

        /// <summary>The last is a mark that this version of the game does not have.</summary>
        [Theory]
        [InlineData(SceneMark.StartUp)]
        [InlineData(SceneMark.Deployment)]
        [InlineData(SceneMark.Replay)]
        [InlineData(SceneMark.Benchmark)]
        [InlineData(SceneMark.Conversation)]
        [InlineData(SceneMark.Barter)]
        [InlineData(SceneMark.CutScene)]
        [InlineData((SceneMark)99)]
        public void With_any_other_mark_a_scene_begins_without_it_and_nothing_is_said(SceneMark mark)
        {
            Assert.Equal(string.Empty, Frame(mark));
            Assert.False(IsOn);
        }

        [Theory]
        [InlineData(SceneMark.Deployment)]
        [InlineData(SceneMark.Replay)]
        [InlineData(SceneMark.Benchmark)]
        [InlineData((SceneMark)99)]
        public void A_mark_that_is_no_fight_ends_one(SceneMark mark)
        {
            Frame(SceneMark.Battle);

            Assert.Equal(Off, Frame(mark));
            Assert.False(IsOn);
        }

        /// <summary>A talk, a barter and a scene that is only watched come in between, and the game then goes on as before.</summary>
        [Theory]
        [InlineData(SceneMark.Conversation)]
        [InlineData(SceneMark.Barter)]
        [InlineData(SceneMark.CutScene)]
        public void What_comes_in_between_leaves_it_as_it_was(SceneMark between)
        {
            Frame(SceneMark.Stealth);
            Assert.Equal(string.Empty, Frame(between));
            Assert.True(IsOn);
            Assert.Equal(string.Empty, Frame(SceneMark.Stealth));
            Assert.True(IsOn);

            Frame(SceneMark.StartUp);
            Assert.Equal(string.Empty, Frame(between));
            Assert.False(IsOn);
        }

        [Fact]
        public void A_fight_that_ends_is_seen_although_a_talk_begins_in_the_same_go()
        {
            Frame(SceneMark.Battle);

            TheFightEndsInATalk();

            Assert.Equal(string.Empty, Said());
            Assert.False(IsOn);
            Assert.Equal(string.Empty, Frame(SceneMark.Conversation, keysAreLive: false));
            Assert.False(IsOn);
            Assert.Equal(Off, Frame(SceneMark.StartUp));
        }

        [Fact]
        public void An_ambush_that_is_discovered_goes_on_in_it_without_a_word()
        {
            Assert.Equal(On, Frame(SceneMark.Stealth));

            Assert.Equal(string.Empty, Frame(SceneMark.Battle));
            Assert.True(IsOn);
        }

        /// <summary>The tutorial's field and a duel in an arena have no mark of a fight: their scene stays as a town's is.</summary>
        [Fact]
        public void In_a_fight_that_the_game_does_not_mark_it_is_on_from_the_start_and_only_there()
        {
            _mode.BeginScene(isUnmarkedFight: true);

            Assert.Equal(On, Frame(SceneMark.StartUp));
            Assert.True(IsOn);
            Assert.Equal(string.Empty, Frame(SceneMark.Conversation));
            Assert.Equal(string.Empty, Frame(SceneMark.StartUp));
            Assert.True(IsOn);

            _mode.BeginScene(isUnmarkedFight: false);
            Assert.Equal(string.Empty, Frame(SceneMark.StartUp));
            Assert.False(IsOn);
        }

        // ---- by hand ----

        [Fact]
        public void Switched_off_by_hand_in_a_fight_it_stays_off_until_a_fight_begins_or_ends()
        {
            Frame(SceneMark.Battle);

            Assert.Equal(OffByHand, SwitchByHand());
            Assert.False(IsOn);
            Assert.Equal(string.Empty, Frame(SceneMark.Battle));
            Assert.Equal(string.Empty, Frame(SceneMark.Conversation)); // a talk is neither
            Assert.Equal(string.Empty, Frame(SceneMark.Battle));
            Assert.False(IsOn);

            Assert.Equal(string.Empty, Frame(SceneMark.StartUp)); // the fight ends; it was off already
            Assert.False(IsOn);
            Assert.Equal(On, Frame(SceneMark.Battle));
            Assert.True(IsOn);
        }

        /// <summary>The next round can begin out of the talk that follows the last one.</summary>
        [Fact]
        public void From_one_round_of_an_arena_to_the_next_a_switch_by_hand_does_not_hold()
        {
            Frame(SceneMark.Battle);
            Assert.Equal(OffByHand, SwitchByHand());

            TheFightEndsInATalk();
            Frame(SceneMark.Conversation, keysAreLive: false);
            _mode.MarkChanged(SceneMark.Battle);

            Assert.Equal(On, Frame(SceneMark.Battle));
            Assert.True(IsOn);
        }

        [Fact]
        public void Switched_on_by_hand_outside_a_fight_it_stays_on_until_a_fight_begins_or_ends()
        {
            Frame(SceneMark.StartUp);

            Assert.Equal(OnByHand, SwitchByHand());
            Assert.True(IsOn);
            Assert.Equal(string.Empty, Frame(SceneMark.StartUp));
            Assert.Equal(string.Empty, Frame(SceneMark.Conversation));
            Assert.Equal(string.Empty, Frame(SceneMark.StartUp));
            Assert.True(IsOn);

            Assert.Equal(string.Empty, Frame(SceneMark.Battle)); // the fight begins; it was on already
            Assert.True(IsOn);
            Assert.Equal(Off, Frame(SceneMark.StartUp));
            Assert.False(IsOn);
        }

        [Fact]
        public void The_key_switches_it_back_and_forth()
        {
            Frame(SceneMark.StartUp);

            Assert.Equal(OnByHand, SwitchByHand());
            Assert.Equal(OffByHand, SwitchByHand());
            Assert.Equal(OnByHand, SwitchByHand());
            Assert.True(IsOn);
        }

        [Fact]
        public void An_ambush_that_is_discovered_is_a_fight_that_begins()
        {
            Frame(SceneMark.Stealth);
            SwitchByHand();

            Assert.Equal(On, Frame(SceneMark.Battle));
            Assert.True(IsOn);
        }

        [Fact]
        public void In_a_fight_that_the_game_does_not_mark_a_switch_by_hand_holds_as_well()
        {
            _mode.BeginScene(isUnmarkedFight: true);
            Frame(SceneMark.StartUp);
            SwitchByHand();

            Frame(SceneMark.Conversation);
            Assert.Equal(string.Empty, Frame(SceneMark.StartUp));
            Assert.False(IsOn);
        }

        // ---- a scene's beginning and its end ----

        [Fact]
        public void With_the_scene_it_ends_without_a_word_and_the_switch_by_hand_with_it()
        {
            Frame(SceneMark.StartUp);
            SwitchByHand();

            _mode.EndScene();
            Assert.Equal(string.Empty, Said());
            Assert.False(IsOn);

            _mode.BeginScene(isUnmarkedFight: false);
            Assert.Equal(string.Empty, Frame(SceneMark.StartUp));
            Assert.False(IsOn);
        }

        /// <summary>Also where the end of the scene before was never told.</summary>
        [Fact]
        public void Each_scene_begins_anew_and_says_it_anew()
        {
            Assert.Equal(On, Frame(SceneMark.Battle));
            SwitchByHand();

            _mode.BeginScene(isUnmarkedFight: false);
            Assert.False(IsOn);
            Assert.Equal(On, Frame(SceneMark.Battle));
            Assert.True(IsOn);
        }

        // ---- when the player hears of it ----

        [Fact]
        public void While_the_scene_does_not_have_the_keys_it_changes_without_a_word_and_the_word_follows()
        {
            Assert.Equal(string.Empty, Frame(SceneMark.Battle, keysAreLive: false));
            Assert.True(IsOn);
            Assert.Equal(On, Frame(SceneMark.Battle));
            Assert.Equal(string.Empty, Frame(SceneMark.Battle));
        }

        [Fact]
        public void A_change_that_came_and_went_meanwhile_is_not_said()
        {
            Frame(SceneMark.StartUp);
            Frame(SceneMark.Battle, keysAreLive: false);
            Frame(SceneMark.StartUp, keysAreLive: false);

            Assert.Equal(string.Empty, Frame(SceneMark.StartUp));
        }

        /// <summary>The game's photo mode has H, B and others for itself.</summary>
        [Fact]
        public void In_photo_mode_it_rests_without_a_word()
        {
            Frame(SceneMark.Battle);

            Assert.Equal(string.Empty, Frame(SceneMark.Battle, inPhotoMode: true));
            Assert.False(IsOn);
            Assert.Equal(string.Empty, Frame(SceneMark.Battle));
            Assert.True(IsOn);

            _mode.BeginScene(isUnmarkedFight: false);
            Assert.Equal(string.Empty, Frame(SceneMark.Battle, inPhotoMode: true));
            Assert.Equal(On, Frame(SceneMark.Battle));
        }

        // ---- switched off, or not to be had ----

        [Fact]
        public void Switched_off_in_the_options_it_says_nothing_by_itself_and_the_key_says_why()
        {
            _modes.Use = KeyModeUse.SwitchedOff;

            Assert.Equal(string.Empty, Frame(SceneMark.Battle));
            Assert.Equal("Interrupt: Combat mode is switched off in the mod's options.", SwitchByHand());

            // The key changed nothing: switched on in the middle of the fight, it goes by the mark.
            _modes.Use = KeyModeUse.InUse;
            Assert.Equal(On, Frame(SceneMark.Battle));
            Assert.True(IsOn);

            // Off again is the player's own doing, and said on the options screen. Back on is heard.
            _modes.Use = KeyModeUse.SwitchedOff;
            Assert.Equal(string.Empty, Frame(SceneMark.Battle));
            _modes.Use = KeyModeUse.InUse;
            Assert.Equal(On, Frame(SceneMark.Battle));
        }

        [Fact]
        public void Where_no_key_can_be_kept_from_the_game_that_is_said_once_where_it_would_have_come_on()
        {
            _modes.Use = KeyModeUse.NotAvailable;

            Assert.Equal(string.Empty, Frame(SceneMark.StartUp));
            Assert.Equal(string.Empty, Frame(SceneMark.Battle, keysAreLive: false));
            Assert.Equal("High: " + NotAvailable, Frame(SceneMark.Battle));
            Assert.Equal(string.Empty, Frame(SceneMark.Battle));

            // Once a session, not once a fight; the key says it every time.
            Frame(SceneMark.StartUp);
            Assert.Equal(string.Empty, Frame(SceneMark.Battle));
            _mode.BeginScene(isUnmarkedFight: false);
            Assert.Equal(string.Empty, Frame(SceneMark.Battle));
            Assert.Equal("Interrupt: " + NotAvailable, SwitchByHand());
            Assert.Equal("Interrupt: " + NotAvailable, SwitchByHand());
        }

        [Fact]
        public void Lost_in_the_middle_of_a_fight_it_is_said_and_when_it_is_back_too()
        {
            Frame(SceneMark.Battle);

            _modes.Use = KeyModeUse.NotAvailable;
            Assert.Equal("High: " + NotAvailable, Frame(SceneMark.Battle));

            _modes.Use = KeyModeUse.InUse;
            Assert.Equal(On, Frame(SceneMark.Battle));
        }
    }
}
