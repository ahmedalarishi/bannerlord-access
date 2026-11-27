using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What a character at a scene spot is doing, in words (round 94, the user's go-ahead
    /// on round 93's finding): the game names the animation every spot plays and the
    /// items it puts in the character's hands, and those names say what the sighted
    /// player sees — a drinker, a sweeper, a musician with an oud. The names below are
    /// the game's own, from every scene and prefab file of v1.5.7. An animation without
    /// words gives none: the caller falls back to "busy", never to a guess.
    /// </summary>
    public class AnimationActivityWordsTests
    {
        [Theory]
        [InlineData("act_barloop1", "tending the bar")]
        [InlineData("act_barmaid_serve", "serving")]
        [InlineData("act_bartender_bake", "cooking")]
        [InlineData("act_bartender_meat", "cooking")]
        [InlineData("act_drunk_idle", "drinking")]
        [InlineData("act_applaud_1", "applauding")]
        [InlineData("act_citizen_cleanup", "sweeping")]
        [InlineData("act_citizen_stall", "browsing a stall")]
        [InlineData("act_customer_idle_2", "shopping")]
        [InlineData("act_seller_idle_1", "selling")]
        [InlineData("act_eating", "eating")]
        [InlineData("act_sit_eating_1", "eating")]
        [InlineData("act_sit_reader", "reading")]
        [InlineData("act_reader", "reading")]
        [InlineData("act_writer", "writing")]
        [InlineData("act_lookout", "keeping watch")]
        [InlineData("act_guard_idle_spear", "standing guard")]
        [InlineData("act_npc_villager_fishing", "fishing")]
        [InlineData("act_npc_villager_lumberjack", "chopping wood")]
        [InlineData("act_npc_farmer_digging", "digging")]
        [InlineData("act_npc_horse_grooming", "grooming a horse")]
        [InlineData("act_smithing_machine_anvil_start", "smithing")]
        [InlineData("act_wood_workshop_idle_part_02", "woodworking")]
        [InlineData("act_working_at_desk", "working at a desk")]
        [InlineData("act_lean_side_wall_loop_left", "leaning on a wall")]
        [InlineData("act_stand_wall_loop", "leaning on a wall")]
        [InlineData("act_lean_fence_loop2", "leaning on a fence")]
        [InlineData("act_sit_idle_on_floor_1", "sitting on the floor")]
        [InlineData("act_dungeon_prisoner_sleep_cycle", "sleeping")]
        [InlineData("act_beggar_idle", "begging")]
        [InlineData("act_dance_norse", "dancing")]
        [InlineData("act_stand_1", "standing")]
        public void TheGamesAnimationNamesBecomeWhatTheCharacterDoes(string action, string words)
        {
            Assert.Equal(words, AnimationActivityWords.Describe(action));
        }

        /// <summary>
        /// Two or three characters at linked spots play a joint animation instead of
        /// their own (AnimationPoint.PairLoopStartAction): talking, arguing, listening.
        /// </summary>
        [Theory]
        [InlineData("act_talk_to_1", "talking")]
        [InlineData("act_sit_talk_to_right_1", "talking")]
        [InlineData("act_sit_talk_to_no_table", "talking")]
        [InlineData("act_bar_talk_to_1", "talking")]
        [InlineData("act_bartender_talk_to_customer", "talking")]
        [InlineData("act_talk_to_tavern_keeper", "talking")]
        [InlineData("act_customer_talk_1", "talking")]
        [InlineData("act_listen_1", "listening")]
        [InlineData("act_argue", "arguing")]
        [InlineData("act_argue_trio_middle", "arguing")]
        [InlineData("act_gossip_2", "gossiping")]
        [InlineData("act_drunk_trio_left", "drinking")]
        [InlineData("act_drunk_pair_3", "drinking")]
        [InlineData("act_audience_right", "watching")]
        [InlineData("act_guard_report_leader", "reporting")]
        [InlineData("act_bully", "bullying someone")]
        [InlineData("act_bullied", "being bullied")]
        [InlineData("act_sit_dictating", "dictating")]
        [InlineData("act_preacher", "preaching")]
        [InlineData("act_instructor", "teaching")]
        [InlineData("act_working_explaining", "explaining")]
        public void JointAnimationsAtLinkedSpotsHaveWordsToo(string action, string words)
        {
            Assert.Equal(words, AnimationActivityWords.Describe(action));
        }

        /// <summary>
        /// Round 98, from the field log's "has no words for what they do" lines: the
        /// blacksmith at the forge in a town, and a townsman's greeting gesture.
        /// </summary>
        [Theory]
        [InlineData("act_use_smithing_machine_ready", "smithing")]
        [InlineData("act_use_smithing_machine_loop", "smithing")]
        [InlineData("act_greeting_front_5", "greeting someone")]
        [InlineData("act_greeting_front_1", "greeting someone")]
        public void AnimationsNamedByTheFieldLogHaveWords(string action, string words)
        {
            Assert.Equal(words, AnimationActivityWords.Describe(action));
        }

        /// <summary>A working animation's "and talk" variant keeps the work and adds the talk.</summary>
        [Theory]
        [InlineData("act_clean_wall_on_right_side_and_talk", "cleaning a wall, talking")]
        [InlineData("act_repair_and_talk_to_right", "repairing, talking")]
        [InlineData("act_barmaid_serve_and_talk_to_customer_right", "serving, talking")]
        [InlineData("act_inspect_and_talk_to_left", "talking")]
        public void AnAndTalkVariantKeepsTheWork(string action, string words)
        {
            Assert.Equal(words, AnimationActivityWords.Describe(action));
        }

        /// <summary>
        /// A musician's animation names its instrument (settlement_track_instruments.xml:
        /// act_play_{instrument}_sitting and _stand).
        /// </summary>
        [Theory]
        [InlineData("act_play_oud_sitting", "playing the oud")]
        [InlineData("act_play_flute_stand", "playing the flute")]
        [InlineData("act_play_celtic_harp_sitting", "playing the harp")]
        [InlineData("act_play_hurdygurdy_stand", "playing the hurdy-gurdy")]
        [InlineData("act_play_bodhran_sitting", "playing the bodhran")]
        [InlineData("act_play_nay_stand", "playing the nay")]
        public void AMusiciansAnimationNamesTheInstrument(string action, string words)
        {
            Assert.Equal(words, AnimationActivityWords.Describe(action));
        }

        /// <summary>
        /// Plain sitting and standing say what the hands hold: a seated townsman with a
        /// mug is drinking (act_sit_1 with kitchen_mug_d), a standing clerk with pen and
        /// notebook is writing.
        /// </summary>
        [Theory]
        [InlineData("act_sit_1", "kitchen_mug_d", "", "drinking")]
        [InlineData("act_sit_1", "foods_cured_ham_leg", "", "eating")]
        [InlineData("act_stand_1", "pen", "notebook", "writing")]
        [InlineData("act_sit_1", "", "", null)]
        [InlineData("act_stand_1", "", "", "standing")]
        [InlineData("", "cleaner_broom", "", "sweeping")]
        [InlineData(null, "tavernkeeper_spatula", null, "cooking")]
        [InlineData("act_none", "rag_for_cleaning_animation", "", "cleaning")]
        public void PlainPosturesSayWhatTheHandsHold(string? action, string? right, string? left, string? words)
        {
            Assert.Equal(words, AnimationActivityWords.Describe(action, right, left));
        }

        /// <summary>A worded animation is not overridden by an item (the smith holds a hammer and a blade).</summary>
        [Fact]
        public void AWordedAnimationWinsOverTheItems()
        {
            Assert.Equal("smithing",
                AnimationActivityWords.Describe("act_smithing_machine_anvil_start", "blacksmith_hammer", "blacksmith_sword"));
            Assert.Equal("drinking", AnimationActivityWords.Describe("act_drunk_idle", "kitchen_mug_a_drink_anim", ""));
        }

        /// <summary>Unknown, transitional and cutscene animations have no words: the caller says "busy", never a guess.</summary>
        [Theory]
        [InlineData("act_some_future_animation")]
        [InlineData("act_sit_down_from_front")]
        [InlineData("act_idle_to_bar")]
        [InlineData("act_cutscene_wedding_priest")]
        [InlineData("act_main_story_become_king")]
        [InlineData("act_throne_sit_idle1")]
        [InlineData("act_none")]
        [InlineData("")]
        [InlineData(null)]
        public void UnknownAnimationsHaveNoWords(string? action)
        {
            Assert.Null(AnimationActivityWords.Describe(action));
        }

        [Fact]
        public void NamesAreMatchedWhateverTheirCase()
        {
            Assert.Equal("tending the bar", AnimationActivityWords.Describe("ACT_BarLoop1"));
        }

        /// <summary>
        /// Round 96, from the field log: people at a standing spot shift their weight
        /// through numbered variations of the standing animation (act_stand_2 to
        /// act_stand_10 at spots whose own animation is act_stand_1), which had no words.
        /// </summary>
        [Theory]
        [InlineData("act_stand_2")]
        [InlineData("act_stand_10")]
        [InlineData("ACT_STAND_6")]
        public void NumberedStandingVariationsAreStanding(string action)
        {
            Assert.Equal("standing", AnimationActivityWords.Describe(action));
        }

        [Theory]
        [InlineData("act_stand_wall_loop", "leaning on a wall")]
        [InlineData("act_stand_fence_loop", "leaning on a fence")]
        [InlineData("act_stand_beggar_1", "begging")]
        public void OtherStandAnimationsKeepTheirOwnWords(string action, string words)
        {
            Assert.Equal(words, AnimationActivityWords.Describe(action));
        }

        [Theory]
        [InlineData("act_stand_")]
        [InlineData("act_stand_up")]
        [InlineData("act_stand_1b")]
        public void AStandNameThatIsNotANumberedVariationHasNoWords(string action)
        {
            Assert.Null(AnimationActivityWords.Describe(action));
        }

        /// <summary>A character in conversation plays the game's conversation animations.</summary>
        [Theory]
        [InlineData("act_conversation_normal_start")]
        [InlineData("act_conversation_normal_loop")]
        public void ConversationAnimationsReadTalking(string action)
        {
            Assert.Equal("talking", AnimationActivityWords.Describe(action));
        }

        /// <summary>
        /// What a character at a spot is doing, from everything the game says about it
        /// (round 95). The animation playing wins. With nothing telling playing, the
        /// spot says what it is for (its own animation, then the items it puts in the
        /// hands). The field log had a Tavern Maid read "busy" for minutes:
        /// she stood at a spot with no animation at all, playing act_none, which is
        /// simply standing. A character who has taken a seat's spot and is not seated
        /// yet is sitting down. Anything else stays without words.
        /// </summary>
        [Theory]
        [InlineData("act_barloop1", "", "", "", false, false, "tending the bar")]
        [InlineData("act_none", "", "", "", false, false, "standing")]
        [InlineData("", null, null, null, false, false, "standing")]
        [InlineData("act_none", "act_barloop1", "", "", false, false, "tending the bar")]
        [InlineData("act_none", "", "cleaner_broom", "", false, false, "sweeping")]
        [InlineData("act_sit_1", "act_sit_1", "kitchen_mug_d", "", true, true, "drinking")]
        [InlineData("act_sit_1", "act_sit_1", "", "", true, true, null)]
        [InlineData("act_none", "act_sit_1", "", "", false, true, "sitting down")]
        [InlineData("act_stand_10", "act_sit_1", "", "", false, true, "sitting down")]
        [InlineData("act_stand_10", "", "", "", false, false, "standing")]
        [InlineData("act_stand_7", "act_stand_1", "", "", false, false, "standing")]
        [InlineData("act_stand_2", "act_stand_1", "pen", "notebook", false, false, "writing")]
        [InlineData("act_stand_3", "act_barloop1", "", "", false, false, "tending the bar")]
        [InlineData("act_some_future_animation", "act_other", "", "", false, false, null)]
        [InlineData("act_stand_1", "act_stand_1", "", "", false, false, "standing")]
        [InlineData("act_stand_1", "act_stand_1", "pen", "notebook", false, false, "writing")]
        public void AtASpot_ThePlayingAnimationThenTheSpotThenThePosture(
            string? playing, string? spotAnimation, string? right, string? left, bool sitting, bool seatSpot, string? words)
        {
            Assert.Equal(words,
                AnimationActivityWords.DescribeAtSpot(playing, spotAnimation, right, left, sitting, seatSpot));
        }

        /// <summary>
        /// Characters at linked spots act together, and the game knows who is at the
        /// other spots (round 95, the user's go-ahead): mutual activities name everyone
        /// ("arguing with Townsman and Townswoman"); a one-way activity names its
        /// partner only when there is exactly one, since among several the game does
        /// not say who speaks and who listens. An activity with no partner relation
        /// stays as it is.
        /// </summary>
        [Theory]
        [InlineData("talking", new[] { "Townswoman" }, "talking with Townswoman")]
        [InlineData("arguing", new[] { "Townsman", "Townswoman" }, "arguing with Townsman and Townswoman")]
        [InlineData("arguing", new[] { "Aldric", "Bera", "Corein" }, "arguing with Aldric, Bera and Corein")]
        [InlineData("gossiping", new[] { "Townswoman" }, "gossiping with Townswoman")]
        [InlineData("drinking", new[] { "Townsman" }, "drinking with Townsman")]
        [InlineData("repairing, talking", new[] { "Townsman" }, "repairing, talking with Townsman")]
        [InlineData("listening", new[] { "Preacher" }, "listening to Preacher")]
        [InlineData("listening", new[] { "Preacher", "Townsman" }, "listening")]
        [InlineData("bullying someone", new[] { "Townsman" }, "bullying Townsman")]
        [InlineData("being bullied", new[] { "Thug" }, "being bullied by Thug")]
        [InlineData("explaining", new[] { "Townsman" }, "explaining to Townsman")]
        [InlineData("dictating", new[] { "Scribe" }, "dictating to Scribe")]
        [InlineData("teaching", new[] { "Townsman" }, "teaching Townsman")]
        [InlineData("preaching", new[] { "Townsman" }, "preaching to Townsman")]
        [InlineData("preaching", new[] { "Townsman", "Townswoman" }, "preaching")]
        [InlineData("reporting", new[] { "Guard" }, "reporting to Guard")]
        [InlineData("applauding", new[] { "Musician" }, "applauding")]
        [InlineData("talking", new string[0], "talking")]
        [InlineData(null, new[] { "Townsman" }, null)]
        public void JointActivitiesNameThePartner(string? activity, string[] partners, string? words)
        {
            Assert.Equal(words, AnimationActivityWords.WithPartners(activity, partners));
        }
    }
}
