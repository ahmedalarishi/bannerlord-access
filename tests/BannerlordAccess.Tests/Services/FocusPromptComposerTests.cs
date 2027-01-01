using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The game's own interaction prompt as speech (round 92, user-approved): the two
    /// lines a sighted player sees over what the crosshair is on, built by the game's
    /// MissionFocusableObjectInformationProvider (decompile-verified v1.5.7) — what it
    /// is, and what F does. The inputs below are the game's raw strings: str_key_action
    /// ("{KEY} {ACTION}"), str_hold_key_action ("Hold {KEY} {ACTION}"), the key as
    /// HyperlinkTexts.GetKeyHyperlinkText's icon, lines joined by the game's newline.
    /// The user's choices: the bare action, "Chair, Sit" (F is the key every prompt
    /// uses); ", busy" kept for people; the reason added where the game gives one.
    /// </summary>
    public class FocusPromptComposerTests
    {
        private const string F = "<img src=\"General\\InputKeys\\f\" extend=\"24\">";
        private const string Q = "<img src=\"General\\InputKeys\\q\" extend=\"24\">";
        private const string InteractKey = "f";

        [Fact]
        public void ASeat_ReadsItsActionWithoutTheKey()
        {
            Assert.Equal("Chair, Sit", FocusPromptComposer.Compose("Chair", null, F + " Sit", InteractKey, null));
            Assert.Equal("Chair, Get Up", FocusPromptComposer.Compose("Chair", null, F + " Get Up", InteractKey, null));
        }

        [Fact]
        public void AnItem_ReadsEachActionLine_AndAHeldKeyStays()
        {
            string action = F + " Equip\nHold " + F + " Select Item to Replace";

            Assert.Equal("Hunting Bow, Equip, Hold F Select Item to Replace",
                FocusPromptComposer.Compose("Hunting Bow", null, action, InteractKey, null));
        }

        [Fact]
        public void TheGamesNewlineToken_AlsoSeparatesLines()
        {
            string action = F + " Equip{newline}Hold " + F + " Select Item to Replace";

            Assert.Equal("Hunting Bow, Equip, Hold F Select Item to Replace",
                FocusPromptComposer.Compose("Hunting Bow", null, action, InteractKey, null));
        }

        [Fact]
        public void AnAmount_ReadsAsNOfM()
        {
            Assert.Equal("Bodkin Arrows, 23 of 30, Fill",
                FocusPromptComposer.Compose("Bodkin Arrows (23 / 30)", null, F + " Fill", InteractKey, null));
        }

        [Fact]
        public void AnActionThatRepeatsTheName_IsSaidOnce()
        {
            // A door's action is its destination ("[F] Center"); the mod's door name
            // already leads with it (round 89, destination first).
            Assert.Equal("Center, door", FocusPromptComposer.Compose("Center, door", null, F + " Center", InteractKey, null));
        }

        [Fact]
        public void AReasonWithoutAKey_ReadsAsTheGameWroteIt()
        {
            Assert.Equal("Horse, Riding Skill Not Adequate To Mount",
                FocusPromptComposer.Compose("Horse", null, "Riding Skill Not Adequate To Mount", InteractKey, null));
            Assert.Equal("Bodkin Arrows, Quiver is empty",
                FocusPromptComposer.Compose("Bodkin Arrows", null, "Quiver is empty.", InteractKey, null));
        }

        /// <summary>
        /// Round 132: the game's Japanese ends the reason in its own full stop, which goes as a
        /// period does.
        /// </summary>
        [Fact]
        public void AReasonInJapanese_LosesTheGamesOwnFullStop()
        {
            Assert.Equal(BodkinArrows + ", " + QuiverIsEmpty,
                FocusPromptComposer.Compose(BodkinArrows, null, QuiverIsEmpty + FullStop, InteractKey, null));
        }

        /// <summary>
        /// A text loses a comma at its end as it loses its full stop (round 92): the parts are
        /// joined with commas, so a text's own would stand right before the next one. No test
        /// held that until round 132, when a break of it went unnoticed.
        /// </summary>
        [Fact]
        public void ATextThatEndsInAComma_LosesIt()
        {
            Assert.Equal("Horse, Riding Skill Not Adequate To Mount",
                FocusPromptComposer.Compose("Horse,", null, "Riding Skill Not Adequate To Mount, ", InteractKey, null));
        }

        /// <summary>
        /// A hideout's campfire has no name of its own, only what F does there, and the game writes
        /// the key behind it: "Call Troops {KEY}" (str_call_troops, v1.5.7).
        /// </summary>
        [Fact]
        public void A_thing_goes_by_its_name_and_without_one_by_what_F_does_there()
        {
            Assert.Equal("Call Troops", FocusPromptComposer.NameOf(string.Empty, "Call Troops " + F, InteractKey));
            Assert.Equal("Sit", FocusPromptComposer.NameOf(null, F + " Sit", InteractKey));
            Assert.Equal("Information", FocusPromptComposer.NameOf("Information.", F + " Steal", InteractKey));
            Assert.Null(FocusPromptComposer.NameOf(null, " ", InteractKey));
        }

        [Fact]
        public void A_thing_that_goes_by_what_F_does_there_says_it_once()
        {
            string prompt = "Call Troops " + F;

            Assert.Equal("Call Troops", FocusPromptComposer.Compose("Call Troops", null, prompt, InteractKey, null));
            Assert.Null(FocusPromptComposer.Action(prompt, InteractKey, "Call Troops"));
            Assert.Equal("Call Troops, not available", FocusPromptComposer.Compose("Call Troops", null, null, InteractKey, FocusPromptComposer.NotAvailable));
        }

        /// <summary>The game's Russian writes a held key last (str_hold_key_action, v1.5.7). F is what is held there, and stays.</summary>
        [Fact]
        public void A_held_key_at_the_end_of_its_line_stays()
        {
            string action = F + " Equip\nSelect Item to Replace: hold " + F;

            Assert.Equal("Hunting Bow, Equip, Select Item to Replace: hold F",
                FocusPromptComposer.Compose("Hunting Bow", null, action, InteractKey, null));
        }

        [Fact]
        public void AnotherKeyThanF_IsKept()
        {
            Assert.Equal("Prisoner, Q Follow", FocusPromptComposer.Compose("Prisoner", null, Q + " Follow", InteractKey, null));
        }

        [Fact]
        public void AnUnknownInteractKey_LeavesTheKeySpoken()
        {
            Assert.Equal("Chair, F Sit", FocusPromptComposer.Compose("Chair", null, F + " Sit", null, null));
        }

        [Fact]
        public void TheStatusFollowsTheName_AndTheNoteComesLast()
        {
            Assert.Equal("Game Host, sitting, busy",
                FocusPromptComposer.Compose("Game Host", "sitting", null, InteractKey, "busy"));
            Assert.Equal("Game Host, sitting, Talk",
                FocusPromptComposer.Compose("Game Host", "sitting", F + " Talk", InteractKey, null));
        }

        [Fact]
        public void AWordAlreadySaid_IsNotRepeated()
        {
            // A character busy at an object ("busy") whom the talk rule refuses from
            // behind ("busy, come around to face them"): one "busy".
            Assert.Equal("Tavern Keeper, busy, come around to face them",
                FocusPromptComposer.Compose("Tavern Keeper", "busy", null, InteractKey, "busy, come around to face them"));
            Assert.Equal("Tavern Keeper, busy, come around to face them",
                FocusPromptComposer.JoinParts(new[] { "Tavern Keeper", "busy", null, "busy, come around to face them" }));
        }

        [Fact]
        public void A_thing_within_reach_is_browsed_by_its_name_its_state_and_what_F_does_there()
        {
            Assert.Equal("Game Host, sitting, Talk",
                FocusPromptComposer.BrowsingLine(new NearbyInteractable("host", "Game Host", 1.5f, status: "sitting", action: "Talk")));
        }

        [Fact]
        public void A_thing_within_reach_says_a_part_once_and_its_name_alone_when_nothing_else_is_known()
        {
            Assert.Equal("Tavern Keeper, busy, come around to face them",
                FocusPromptComposer.BrowsingLine(new NearbyInteractable("keeper", "Tavern Keeper", 1f, status: "busy", action: "busy, come around to face them")));
            Assert.Equal("Chair", FocusPromptComposer.BrowsingLine(new NearbyInteractable("chair", "Chair", 0.8f)));
        }

        [Fact]
        public void NothingToSay_IsNull()
        {
            Assert.Null(FocusPromptComposer.Compose(null, null, null, InteractKey, null));
            Assert.Null(FocusPromptComposer.Compose("  ", "", "\n", InteractKey, " "));
        }

        [Fact]
        public void OneGameTextAsSpeech()
        {
            Assert.Equal("Bodkin Arrows, 23 of 30", FocusPromptComposer.Speech("Bodkin Arrows (23 / 30)"));
            Assert.Equal("Leave", FocusPromptComposer.Speech("<b>Leave</b>."));
            Assert.Null(FocusPromptComposer.Speech(" "));
        }

        [Fact]
        public void TheActionPartAlone_ForTheInteractablesRing()
        {
            Assert.Equal("Sit", FocusPromptComposer.Action(F + " Sit", InteractKey, "Chair"));
            Assert.Null(FocusPromptComposer.Action(F + " Center", InteractKey, "Center, door"));
            Assert.Null(FocusPromptComposer.Action(null, InteractKey, "Chair"));
        }

        [Fact]
        public void WhetherThePromptOffersAnFAction()
        {
            Assert.True(FocusPromptComposer.OffersAction(F + " Talk", InteractKey));
            Assert.True(FocusPromptComposer.OffersAction("Hold " + F + " Select Item to Replace", InteractKey));
            Assert.False(FocusPromptComposer.OffersAction("Riding Skill Not Adequate To Mount", InteractKey));
            Assert.False(FocusPromptComposer.OffersAction(null, InteractKey));
        }

        [Fact]
        public void AfterFDidNothing_TheGamesReasonStays_AndAnOfferedActionGives_NotAvailable()
        {
            Assert.Equal("Bodkin Arrows, 23 of 30, Quiver is empty",
                FocusPromptComposer.Refusal("Bodkin Arrows (23 / 30)", "Quiver is empty.", InteractKey));
            Assert.Equal("Horse, not available", FocusPromptComposer.Refusal("Horse", F + " Mount", InteractKey));
            Assert.Equal("Center, door, not available", FocusPromptComposer.Refusal("Center, door", null, InteractKey));
        }

        [Fact]
        public void FWithNothingToActOn_SaysSo()
        {
            Assert.Equal("Nothing to interact.", FocusPromptComposer.NothingToInteract);
        }

        [Fact]
        public void AThingNobodyNames_IsThat()
        {
            Assert.Equal("That, not available", FocusPromptComposer.Refusal(FocusPromptComposer.UnnamedThing, null, InteractKey));
        }
    }
}
