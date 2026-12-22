using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The kingdom's election popup against game version 1.5.7: it opens inside the kingdom
    /// screen when a decision waits for you, and lists the decision's options. Space votes for the
    /// focused option, Left and Right set how strongly a supporter backs it, and the game's own
    /// Enter ends the vote once the game allows it (GauntletKingdomScreen, read from the game's
    /// code, v1.5.7). Round 116, step 4 of the plan: every row is pinned over fakes that stand for
    /// the game's own view models. The popup has not been in the field yet: X20 of
    /// docs/FIELD-TESTS-KINGDOM.md waits for a kingdom. The owner kept the mod's words "win chance",
    /// "sponsor" and the three strengths, where the screen shows a percentage, a portrait, and
    /// three buttons with their costs: Q43, which docs/DECISIONS.md holds.
    /// </summary>
    public class KingdomDecisionSourceTests : ScreenBuilderTests
    {
        private const string Keys = "Up and down browse the options. Space votes for the focused option. "
            + "Left and Right set support strength. Enter confirms when done.";

        private const string RulersKeys = "Up and down browse the options. Space chooses the focused option. Enter confirms when done.";

        private readonly FakeKingdomDecisions _decisions = new FakeKingdomDecisions
        {
            IsActive = true,
            CurrentDecision = new FakeDecision(),
        };

        private FakeDecision Decision => _decisions.CurrentDecision!;

        /// <summary>
        /// The popup names itself, reads the decision's title and your influence, reads them again
        /// when the game puts up the next decision, and after a vote reads what it costs you. Its
        /// keys add the game's reason while the vote cannot end yet.
        /// </summary>
        [Fact]
        public void ThePopupNamesItself_ReadsTheDecision_AndSaysWhyItCannotEndYet()
        {
            ScreenDescriptor popup = Popup();

            Assert.Equal("Decision", popup.ScreenName);
            Assert.Equal(new[] { "CurrentDecision.TitleText", "CurrentDecision.TotalInfluenceText" }, popup.AnnounceProperties);
            Assert.Equal(new[] { "CurrentDecision" }, popup.ReannounceOnPropertyChange);
            Assert.True(popup.SuppressEnterActivation);
            Assert.True(popup.AnnounceCurrentAfterActivate);
            Assert.Equal(
                new[] { "CurrentDecision.InfluenceCostText", "CurrentDecision.RelationChangeText" },
                popup.ActivateAnnounceScreenProperties);
            Assert.Equal(
                Keys + " You need to select an outcome and how much you want to support that outcome.",
                popup.DynamicAttachHint!(_decisions, Log));

            Decision.CanEndDecision = true;
            Assert.Equal(Keys, popup.DynamicAttachHint!(_decisions, Log));
        }

        /// <summary>
        /// A ruler decides alone: the screen gives them no strengths to set, on any option
        /// (KingdomDecisionOptionWidget, read from the game's code, v1.5.7). So their keys leave
        /// Left and Right out, and Space chooses where a supporter's votes (round 158). The
        /// game's reason behind them is the ruler's own too.
        /// </summary>
        [Fact]
        public void ARulersKeysLeaveTheStrengthsOut()
        {
            ScreenDescriptor popup = Popup();
            Decision.IsPlayerSupporter = false;

            Assert.Equal(RulersKeys + " You need to select an outcome.", popup.DynamicAttachHint!(_decisions, Log));

            Decision.CanEndDecision = true;
            Assert.Equal(RulersKeys, popup.DynamicAttachHint!(_decisions, Log));
        }

        /// <summary>
        /// The ruler's popup as it is played. Enter says the game's reason until an option is
        /// chosen. Space chooses, and says the option with what it costs to go against the option
        /// that has the most support, in the game's words (DecisionItemBaseVM.OnChangeVote, read
        /// from the game's code, v1.5.7). The arrows set nothing and say nothing. Enter is the
        /// game's then, which ends the vote.
        /// </summary>
        [Fact]
        public void ARulerChooses_HearsWhatOverrulingCosts_AndEndsTheVote()
        {
            Decision.IsPlayerSupporter = false;
            FakeDecisionOption clan = Option("Aldric", "30%", "Aldric");
            clan.Chosen = () =>
            {
                clan.IsSelected = true;
                Decision.CanEndDecision = true;
                Decision.InfluenceCostText = "You're going to spend 250{=!}<img src=\"General\\Icons\\Influence@2x\" extend=\"5\"> to overrule the decision";
            };
            Option("Abstain", string.Empty).IsOptionForAbstain = true;
            var play = new ScreenInPlay(Popup(), _decisions, Log);

            Assert.Equal(new[] { "You need to select an outcome." }, play.SaidAtEnter());
            Assert.Equal(new[] { "Aldric, win chance 30%, sponsor Aldric, 1 of 2" }, play.SaidAt(Key.Down));
            Assert.Empty(play.SaidAt(Key.Right));
            Assert.Equal(
                new[] { "Aldric, win chance 30%, sponsor Aldric, selected, 1 of 2. You're going to spend 250 Influence to overrule the decision" },
                play.SaidAt(Key.Space).Select(TextSanitizer.Sanitize));
            Assert.Empty(play.SaidAtEnter());
        }

        /// <summary>
        /// The popup opens with the decision's title and your influence, then its keys. The game
        /// keeps the influence and a description of the decision for the popup, and shows neither
        /// on it (KingdomDecision.xml, read from the game's files, v1.5.7). Round 153 took both
        /// out; the influence is there again by the owner's word, and the description is not (round 158).
        /// </summary>
        [Fact]
        public void TheOpeningSaysTheTitleAndYourInfluence_AndNotTheDescription()
        {
            Decision.IsPlayerSupporter = false;
            Decision.TitleText = "Owner of Pravend";
            Decision.TotalInfluenceText = "Total Influence: 993";
            var play = new ScreenInPlay(Popup(), _decisions, Log);

            Assert.Equal(
                new[] { $"Decision. Owner of Pravend. Total Influence: 993. {RulersKeys} You need to select an outcome." },
                play.Opening);
        }

        /// <summary>Round 147: the reason is said at Enter itself too, which the game leaves unanswered until the vote can end.</summary>
        [Fact]
        public void WhileTheVoteCannotEnd_EnterSaysTheGamesReason()
        {
            var play = new ScreenInPlay(Popup(), _decisions, Log);

            Assert.Equal(
                new[] { "You need to select an outcome and how much you want to support that outcome." }, play.SaidAtEnter());

            Decision.CanEndDecision = true;
            Assert.Empty(play.SaidAtEnter());
        }

        /// <summary>
        /// Each option reads its name, its description, its chance and its sponsor, as far as the
        /// game fills them; the abstain option has only its name.
        /// </summary>
        [Fact]
        public void EachOptionReadsItsName_Description_ChanceAndSponsor()
        {
            Option("Declare War", "62%", "Derthert").Description = "Vlandia will declare war on Battania.";
            Option("Stay at Peace", "38%");
            Option("Abstain", string.Empty).IsOptionForAbstain = true;

            Assert.Equal(
                new[]
                {
                    "Declare War, Vlandia will declare war on Battania., win chance 62%, sponsor Derthert",
                    "Stay at Peace, win chance 38%",
                    "Abstain",
                },
                Spoken(Source()));
        }

        /// <summary>
        /// An option's card shows, beside the sponsor's portrait, the picture of the weight the
        /// sponsor puts behind it, then the other clans' leaders who back it, each a portrait with
        /// its own weight's picture (KingdomDecisionOptionItem and DecisionOptionVM, read from the
        /// screen's prefab and the game's code, v1.5.7). The row reads them after the sponsor,
        /// each weight in the words of the three strengths. The owner's answer to Q42.
        /// </summary>
        [Fact]
        public void EachOptionReadsItsSupporters_EachWithItsWeight()
        {
            FakeDecisionOption war = Option("Declare War", "62%", "Derthert");
            war.SponsorWeightImagePath = FakeDecisionSupporter.Weight(3);
            war.SupportersOfThisOption.Add(new FakeDecisionSupporter("Aldric", 1));
            war.SupportersOfThisOption.Add(new FakeDecisionSupporter("Polmarc", 2));
            Option("Stay at Peace", "38%").SupportersOfThisOption.Add(new FakeDecisionSupporter("Caladog", 3));

            Assert.Equal(
                new[]
                {
                    "Declare War, win chance 62%, sponsor Derthert fully pushes, Aldric slightly favors, Polmarc strongly favors",
                    "Stay at Peace, win chance 38%, Caladog fully pushes",
                },
                Spoken(Source()));
        }

        /// <summary>
        /// A weight's picture the mod does not know, as after a game update, leaves the
        /// supporter's name alone, and the log says so once, however often the row is read.
        /// </summary>
        [Fact]
        public void AWeightsPictureTheModDoesNotKnow_LeavesTheNameAlone_AndIsLoggedOnce()
        {
            Option("Declare War", "62%").SupportersOfThisOption.Add(
                new FakeDecisionSupporter("Aldric", FakeDecisionSupporter.Weight(4)));
            ListSource source = Source();

            Assert.Equal("Declare War, win chance 62%, Aldric", Spoken(source)[0]);
            Assert.Equal("Declare War, win chance 62%, Aldric", Spoken(source)[0]);
            Assert.Equal(
                new[] { "An election supporter's weight has a picture the mod does not know: SPKingdom\\voter_strength4." },
                TakeWarnings());
        }

        /// <summary>
        /// Space votes through the game's own method, and the row then reads as selected. An
        /// option the game greys out says the game's reason.
        /// </summary>
        [Fact]
        public void SpaceVotes_AndAGreyedOutOptionSaysTheGamesReason()
        {
            FakeDecisionOption war = Option("Declare War", "62%");
            FakeDecisionOption peace = Option("Stay at Peace", "38%");
            peace.CanBeChosen = false;
            peace.OptionHint.HintText = "Not Enough Influence";
            ListSource source = Source();

            new ListNavigator(source).Activate(0);
            war.IsSelected = true;

            Assert.Equal(1, war.Selections);
            Assert.Equal("Declare War, win chance 62%, selected", Spoken(source)[0]);
            Assert.True(source.IsDisabledAt(1));
            Assert.Equal("Not Enough Influence", source.DisabledReasonAt!(1));
        }

        /// <summary>
        /// Period on an option reads the option again, as it stands then, with the game's reason
        /// where it cannot be chosen (round 158, the owner's answer; it had said "No details.").
        /// </summary>
        [Fact]
        public void PeriodReadsAnOptionAgain()
        {
            FakeDecisionOption war = Option("Declare War", "62%", "Derthert");
            FakeDecisionOption peace = Option("Stay at Peace", "38%");
            peace.CanBeChosen = false;
            peace.OptionHint.HintText = "Not Enough Influence";
            var play = new ScreenInPlay(Popup(), _decisions, Log);

            play.SaidAt(Key.Down);
            Assert.Equal(new[] { "Declare War, win chance 62%, sponsor Derthert" }, play.SaidAt(Key.Period));
            war.IsSelected = true;
            Assert.Equal(new[] { "Declare War, win chance 62%, sponsor Derthert, selected" }, play.SaidAt(Key.Period));
            play.SaidAt(Key.Down);
            Assert.Equal(new[] { "Stay at Peace, win chance 38%, disabled: Not Enough Influence" }, play.SaidAt(Key.Period));
        }

        /// <summary>
        /// Left and Right set a supporter's strength on the option voted for, through the game's
        /// own method, in the order of the screen's three buttons, and say what it costs. The first
        /// press either way gives the first strength; the ends hold.
        /// </summary>
        [Fact]
        public void LeftAndRightSetTheStrengthOfTheVote_AndSayItsCost()
        {
            FakeDecisionOption war = Option("Declare War", "62%");
            war.IsSelected = true;
            ListSource source = Source();

            Assert.Equal("Slightly favor, costs 20 influence.", source.AdjustAt!(0, -1));
            Assert.Equal(FakeSupportWeight.SlightlyFavor, war.CurrentSupportWeight);
            Assert.Equal("Strongly favor, costs 40 influence.", source.AdjustAt!(0, 1));
            Assert.Equal("Fully push, costs 60 influence.", source.AdjustAt!(0, 1));
            Assert.Equal("Fully push, costs 60 influence.", source.AdjustAt!(0, 1));
            Assert.Equal(FakeSupportWeight.FullyPush, war.CurrentSupportWeight);
            Assert.Equal("Strongly favor, costs 40 influence.", source.AdjustAt!(0, -1));
            Assert.Equal(FakeSupportWeight.StronglyFavor, war.CurrentSupportWeight);
        }

        /// <summary>A strength you cannot pay for is refused, and the strength stays.</summary>
        [Fact]
        public void AStrengthYouCannotPayForIsRefused()
        {
            FakeDecisionOption war = Option("Declare War", "62%");
            war.IsSelected = true;
            war.CurrentSupportWeight = FakeSupportWeight.SlightlyFavor;
            war.IsSupportOption2Enabled = false;

            Assert.Equal("Not enough influence to strongly favor.", Source().AdjustAt!(0, 1));
            Assert.Equal(FakeSupportWeight.SlightlyFavor, war.CurrentSupportWeight);
        }

        /// <summary>
        /// Left and Right say why they set nothing: on an option not voted for, and on the
        /// abstain option. The ruler chooses outright, without strengths: the arrows say nothing.
        /// </summary>
        [Fact]
        public void TheArrowsSayWhyTheySetNothing_AndAreSilentForTheRuler()
        {
            Option("Declare War", "62%");
            Option("Abstain", string.Empty).IsOptionForAbstain = true;
            ListSource source = Source();

            Assert.Equal("Vote for this option first, with Space.", source.AdjustAt!(0, 1));
            Assert.Equal("Abstain has no support strength.", source.AdjustAt!(1, 1));

            Decision.IsPlayerSupporter = false;
            Assert.Null(source.AdjustAt!(0, 1));
            Assert.Equal(FakeSupportWeight.Choose, Decision.DecisionOptionsList[0].CurrentSupportWeight);
        }

        private FakeDecisionOption Option(string name, string chance, string? sponsor = null)
        {
            var option = new FakeDecisionOption(name)
            {
                WinPercentageStr = chance,
                Sponsor = sponsor == null ? null : new FakeHeroVM(sponsor),
            };
            Decision.DecisionOptionsList.Add(option);
            return option;
        }

        private static ScreenDescriptor Popup()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(KingdomTypes.Management + "KingdomManagementVM")!.AutoPopups!
                .Single(popup => popup.PopupProperty == "Decision").Descriptor;
        }

        private ListSource Source() => Popup().CustomListSource!(_decisions, Log)!;
    }
}
