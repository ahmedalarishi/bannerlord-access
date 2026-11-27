using System;
using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// How a seated character sits: the game's own action types Sit, SitOnTheFloor and
    /// SitOnAThrone, and (round 95) the seat's own kind where it is not a plain chair
    /// (SandBox Chair.ChairType: Log, Sofa, Ground).
    /// </summary>
    public enum SeatKind
    {
        Seat,
        Floor,
        Throne,
        Log,
        Sofa,
        Ground,
    }

    /// <summary>
    /// What a character at a scene spot is doing, from the game's own data (round 94; the
    /// user's go-ahead on round 93's finding). Every spot a character can use (SandBox
    /// AnimationPoint and its chair and music variants, decompile-verified v1.5.7) names
    /// the animation it plays (LoopStartAction; PairLoopStartAction while characters at
    /// linked spots act together) and the items it puts in the hands (RightHandItem,
    /// LeftHandItem), and Agent.GetCurrentAction(0).GetName() names the animation
    /// actually playing. Those names say what the sighted player sees: act_drunk_idle
    /// with a mug is a drinker, act_citizen_cleanup with a broom a sweeper,
    /// act_play_oud_sitting a musician with an oud. The table covers every animation
    /// name found on a spot in the game's 117 scene and prefab files; the words are the
    /// mod's. A name without words gives null, and the caller says "busy": never a
    /// guess. Arrive and leave transitions, cutscene poses and plain sitting have none
    /// on purpose.
    /// </summary>
    public static class AnimationActivityWords
    {
        private const string Talking = "talking";

        private static readonly Dictionary<string, string> Exact =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                // The tavern.
                ["act_barloop1"] = "tending the bar",
                ["act_barmaid_serve"] = "serving",
                ["act_bartender_bake"] = "cooking",
                ["act_bartender_meat"] = "cooking",
                ["act_drunk_idle"] = "drinking",
                ["act_applaud_1"] = "applauding",
                ["act_dance_norse"] = "dancing",
                ["act_sitting_play_guitar_start"] = "playing music",

                // Streets, shops and homes.
                ["act_citizen_cleanup"] = "sweeping",
                ["act_citizen_stall"] = "browsing a stall",
                ["act_customer_idle_1"] = "shopping",
                ["act_customer_idle_2"] = "shopping",
                ["act_seller_idle_1"] = "selling",
                ["act_clean_wall_on_left_side"] = "cleaning a wall",
                ["act_clean_wall_on_right_side"] = "cleaning a wall",
                ["act_eating"] = "eating",
                ["act_sit_eating_1"] = "eating",
                ["act_reader"] = "reading",
                ["act_sit_reader"] = "reading",
                ["act_writer"] = "writing",
                ["act_writer_hangout"] = "writing",
                ["act_sit_dictating"] = "dictating",
                ["act_preacher"] = "preaching",
                ["act_instructor"] = "teaching",
                ["act_working_explaining"] = "explaining",
                ["act_working_at_desk"] = "working at a desk",
                ["act_table_top_work"] = "working at a table",
                ["act_beggar_idle"] = "begging",
                ["act_sit_beggar_idle"] = "begging",
                ["act_sit_beggar_beg"] = "begging",
                ["act_stand_beggar_1"] = "begging",
                ["act_bully"] = "bullying someone",
                ["act_bullied"] = "being bullied",
                ["act_gossip"] = "gossiping",
                ["act_gossip_2"] = "gossiping",

                // Guards.
                ["act_lookout"] = "keeping watch",
                ["act_guard_idle_spear"] = "standing guard",

                // Villages and workshops.
                ["act_npc_farmer_bush_cutting"] = "cutting brush",
                ["act_npc_farmer_bush_cutting_while_stand"] = "cutting brush",
                ["act_npc_farmer_digging"] = "digging",
                ["act_npc_farmer_scythe_using"] = "mowing",
                ["act_npc_horse_grooming"] = "grooming a horse",
                ["act_npc_villager_cloth_washing"] = "washing clothes",
                ["act_npc_villager_fishing"] = "fishing",
                ["act_npc_villager_leather_cleaning"] = "cleaning leather",
                ["act_npc_villager_lumberjack"] = "chopping wood",
                ["act_npc_villager_shoveling"] = "shoveling",
                ["act_npc_villager_working_while_stand"] = "working",
                ["act_npc_villager_working_while_stand_2"] = "working",
                ["act_pick_up_from_ground"] = "working",
                ["act_pick_up_from_left_side"] = "working",
                ["act_pick_up_from_right_side"] = "working",
                ["act_smithing_machine_anvil_start"] = "smithing",
                ["act_wood_workshop_idle_part_01"] = "woodworking",
                ["act_wood_workshop_idle_part_02"] = "woodworking",

                // Leaning and resting.
                ["act_lean_side_wall_loop"] = "leaning on a wall",
                ["act_lean_side_wall_loop_left"] = "leaning on a wall",
                ["act_stand_wall_loop"] = "leaning on a wall",
                ["act_stand_fence_loop"] = "leaning on a fence",
                ["act_sit_fence_loop"] = "sitting on a fence",
                ["act_sit_fence_front_loop"] = "sitting on a fence",
                ["act_sit_down_on_floor_1"] = "sitting on the floor",
                ["act_sit_idle_on_floor_1"] = "sitting on the floor",

                // The dungeon.
                ["act_dungeon_guardian_sit_and_nap_cycle"] = "napping",
                ["act_dungeon_prisoner_cleaning_floor_cycle"] = "scrubbing the floor",
                ["act_dungeon_prisoner_idle_exhausted"] = "resting",
                ["act_dungeon_prisoner_idle_holding_cage_cycle"] = "holding the bars",
                ["act_dungeon_prisoner_idle_leaning_wall_cycle"] = "leaning on a wall",
                ["act_dungeon_prisoner_idle_leaning_wall_b_cycle"] = "leaning on a wall",
                ["act_dungeon_prisoner_lay_cycle"] = "lying down",
                ["act_dungeon_prisoner_sitting_ground_cycle"] = "sitting on the floor",

                // Standing at a spot with nothing else going on.
                ["act_stand_1"] = Standing,
            };

        /// <summary>Animation name beginnings that share one meaning, most specific first.</summary>
        private static readonly KeyValuePair<string, string>[] Beginnings =
        {
            new KeyValuePair<string, string>("act_argue", "arguing"),
            new KeyValuePair<string, string>("act_drunk_", "drinking"),
            new KeyValuePair<string, string>("act_audience_", "watching"),
            new KeyValuePair<string, string>("act_guard_report_", "reporting"),
            new KeyValuePair<string, string>("act_listen_", "listening"),
            new KeyValuePair<string, string>("act_lean_fence", "leaning on a fence"),
            new KeyValuePair<string, string>("act_repair", "repairing"),
            new KeyValuePair<string, string>("act_dungeon_prisoner_sleep", "sleeping"),
            new KeyValuePair<string, string>("act_customer_talk", Talking),
            new KeyValuePair<string, string>("act_conversation_", Talking),
            // Round 98, from the field log: the blacksmith at a town's forge, and the
            // gesture a townsperson makes at someone passing.
            new KeyValuePair<string, string>("act_use_smithing_machine", "smithing"),
            new KeyValuePair<string, string>("act_greeting_", "greeting someone"),
        };

        /// <summary>The game's instrument ids as they appear in animation names, where the spoken word differs.</summary>
        private static readonly Dictionary<string, string> Instruments =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["celtic_harp"] = "harp",
                ["hurdygurdy"] = "hurdy-gurdy",
            };

        /// <summary>
        /// Held items that say what plain sitting or standing is for, by the beginning of
        /// the game's item name (kitchen_mug_d, foods_cured_ham_leg); the first match wins.
        /// </summary>
        private static readonly KeyValuePair<string, string>[] ItemBeginnings =
        {
            new KeyValuePair<string, string>("kitchen_mug", "drinking"),
            new KeyValuePair<string, string>("foods_", "eating"),
            new KeyValuePair<string, string>("cleaner_broom", "sweeping"),
            new KeyValuePair<string, string>("rag_for_cleaning", "cleaning"),
            new KeyValuePair<string, string>("tavernkeeper_", "cooking"),
        };

        /// <summary>Held items matched by their whole name.</summary>
        private static readonly Dictionary<string, string> ItemNames =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["apple"] = "eating",
                ["pen"] = "writing",
                ["notebook"] = "writing",
                ["schoolbook"] = "reading",
            };

        /// <summary>The word for standing at a spot with nothing else going on.</summary>
        public const string Standing = "standing";

        /// <summary>The word for a character who has taken a seat's spot and is not seated yet.</summary>
        public const string SittingDown = "sitting down";

        /// <summary>The game's name for "no animation on this channel" (ActionIndexCache.act_none).</summary>
        private const string NoAnimation = "act_none";

        /// <summary>
        /// How a joint activity names the others at the linked spots (round 95). Mutual
        /// ones name everyone; one-way ones (who speaks, who listens) only a single
        /// partner, since among several the game does not say which is which.
        /// </summary>
        private static readonly Dictionary<string, (string Pattern, bool Mutual)> PartnerPhrases =
            new Dictionary<string, (string, bool)>(StringComparer.OrdinalIgnoreCase)
            {
                [Talking] = ("talking with {0}", true),
                ["arguing"] = ("arguing with {0}", true),
                ["gossiping"] = ("gossiping with {0}", true),
                ["drinking"] = ("drinking with {0}", true),
                ["listening"] = ("listening to {0}", false),
                ["bullying someone"] = ("bullying {0}", false),
                ["being bullied"] = ("being bullied by {0}", false),
                ["explaining"] = ("explaining to {0}", false),
                ["dictating"] = ("dictating to {0}", false),
                ["teaching"] = ("teaching {0}", false),
                ["preaching"] = ("preaching to {0}", false),
                ["reporting"] = ("reporting to {0}", false),
            };

        private const string PlayPrefix = "act_play_";
        private const string AndTalk = "_and_talk";

        /// <summary>
        /// The activity an animation shows, or null when it has no words. Plain sitting
        /// and standing (and no animation at all) say what the hands hold instead.
        /// </summary>
        public static string? Describe(string? action, string? rightHandItem = null, string? leftHandItem = null)
        {
            string name = (action ?? string.Empty).Trim();
            string? words = name.Length == 0 ? null : FromAction(name);
            if (words == null || words == Standing)
            {
                return FromItems(rightHandItem) ?? FromItems(leftHandItem) ?? words;
            }

            return words;
        }

        /// <summary>
        /// What a character at a spot is doing, from everything the game says about it
        /// (round 95, from the field log: a Tavern Maid standing at a spot with no
        /// animation read "busy" for minutes). The animation playing wins. With nothing
        /// telling playing, the spot says what it is for: its own animation, then the
        /// items it puts in the hands. A seated character with nothing more is plainly
        /// sitting (null: the posture says it). A character who has taken a seat's spot
        /// and is not seated yet is sitting down (the spot's user is set on arrival and
        /// cleared when the use ends, AnimationPoint, decompile-verified v1.5.7). Nothing
        /// playing at a spot with no animation of its own is standing. Anything else has
        /// no words.
        /// </summary>
        public static string? DescribeAtSpot(
            string? playing, string? spotAnimation, string? rightHandItem, string? leftHandItem, bool sitting, bool seatSpot)
        {
            string? fromPlaying = Describe(playing);
            if (fromPlaying != null && fromPlaying != Standing)
            {
                return fromPlaying;
            }

            string? fromSpot = Describe(spotAnimation, rightHandItem, leftHandItem);
            if (fromSpot != null && fromSpot != Standing)
            {
                return fromSpot;
            }

            if (sitting)
            {
                return null;
            }

            if (seatSpot)
            {
                return SittingDown;
            }

            bool idle = IsNoAnimation(playing) || fromPlaying == Standing;
            bool plainSpot = IsNoAnimation(spotAnimation) || fromSpot == Standing;
            return idle && plainSpot ? Standing : null;
        }

        /// <summary>
        /// The activity with the others at the linked spots named: "talking with
        /// Townswoman", "arguing with Townsman and Townswoman", "repairing, talking with
        /// Townsman". An activity with no partner relation, and a one-way activity among
        /// several partners, stay as they are.
        /// </summary>
        public static string? WithPartners(string? activity, IReadOnlyList<string> partners)
        {
            if (string.IsNullOrWhiteSpace(activity) || partners == null || partners.Count == 0)
            {
                return activity;
            }

            // "repairing, talking": the chat is the joint part.
            int lastPart = activity!.LastIndexOf(", ", StringComparison.Ordinal);
            string head = lastPart < 0 ? string.Empty : activity.Substring(0, lastPart + 2);
            string tail = lastPart < 0 ? activity : activity.Substring(lastPart + 2);
            if (!PartnerPhrases.TryGetValue(tail.Trim(), out (string Pattern, bool Mutual) phrase)
                || (!phrase.Mutual && partners.Count != 1))
            {
                return activity;
            }

            return head + string.Format(phrase.Pattern, JoinNames(partners));
        }

        /// <summary>"Aldric", "Aldric and Bera", "Aldric, Bera and Corein".</summary>
        private static string JoinNames(IReadOnlyList<string> names)
        {
            if (names.Count == 1)
            {
                return names[0];
            }

            var leading = new List<string>();
            for (int i = 0; i < names.Count - 1; i++)
            {
                leading.Add(names[i]);
            }

            return $"{string.Join(", ", leading)} and {names[names.Count - 1]}";
        }

        /// <summary>"act_stand_" followed by digits only: a numbered variation of the standing animation.</summary>
        private static bool IsStandingVariation(string name)
        {
            if (!name.StartsWith(StandingVariationPrefix, StringComparison.OrdinalIgnoreCase)
                || name.Length == StandingVariationPrefix.Length)
            {
                return false;
            }

            for (int i = StandingVariationPrefix.Length; i < name.Length; i++)
            {
                if (!char.IsDigit(name[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsNoAnimation(string? name)
        {
            return string.IsNullOrWhiteSpace(name)
                || string.Equals(name!.Trim(), NoAnimation, StringComparison.OrdinalIgnoreCase);
        }

        private const string StandingVariationPrefix = "act_stand_";

        private static string? FromAction(string name)
        {
            if (Exact.TryGetValue(name, out string exact))
            {
                return exact;
            }

            // act_stand_2 to act_stand_10: the numbered variations a character at a
            // standing spot shifts through (round 96, from the field log).
            if (IsStandingVariation(name))
            {
                return Standing;
            }

            // "act_repair_and_talk_to_right": the work goes on, with a chat.
            int andTalk = name.IndexOf(AndTalk, StringComparison.OrdinalIgnoreCase);
            if (andTalk > 0)
            {
                string? work = FromAction(name.Substring(0, andTalk));
                return work == null || work == Standing ? Talking : $"{work}, {Talking}";
            }

            if (name.StartsWith(PlayPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return Instrument(name.Substring(PlayPrefix.Length));
            }

            foreach (KeyValuePair<string, string> beginning in Beginnings)
            {
                if (name.StartsWith(beginning.Key, StringComparison.OrdinalIgnoreCase))
                {
                    return beginning.Value;
                }
            }

            // act_talk_to_1, act_sit_talk_to_left_1, act_bar_talk_to_1, act_bartender_talk_to_customer.
            return name.IndexOf("talk_to", StringComparison.OrdinalIgnoreCase) >= 0 ? Talking : null;
        }

        /// <summary>"oud_sitting" and "flute_stand" as "playing the oud" and "playing the flute".</summary>
        private static string? Instrument(string rest)
        {
            string id = rest;
            foreach (string posture in new[] { "_sitting", "_stand" })
            {
                if (id.EndsWith(posture, StringComparison.OrdinalIgnoreCase))
                {
                    id = id.Substring(0, id.Length - posture.Length);
                    break;
                }
            }

            if (id.Length == 0)
            {
                return null;
            }

            string spoken = Instruments.TryGetValue(id, out string known) ? known : id.Replace('_', ' ').ToLowerInvariant();
            return $"playing the {spoken}";
        }

        private static string? FromItems(string? item)
        {
            if (string.IsNullOrWhiteSpace(item))
            {
                return null;
            }

            string name = item!.Trim();
            if (ItemNames.TryGetValue(name, out string whole))
            {
                return whole;
            }

            foreach (KeyValuePair<string, string> entry in ItemBeginnings)
            {
                if (name.StartsWith(entry.Key, StringComparison.OrdinalIgnoreCase))
                {
                    return entry.Value;
                }
            }

            return null;
        }
    }
}
