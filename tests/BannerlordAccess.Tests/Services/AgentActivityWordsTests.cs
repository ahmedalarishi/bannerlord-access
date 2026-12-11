using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// A character's activity and the game's talk refusals in words (rounds 78 and
    /// 79): the game's own agent behavior class names become what the sighted player
    /// sees the character doing; idle and unknown ones get no words; the refusals
    /// follow the game's talk rule — two meters, and from the front while the
    /// character sits or works.
    /// </summary>
    public class AgentActivityWordsTests
    {
        [Theory]
        [InlineData("BoardGameAgentBehavior", "playing a board game")]
        [InlineData("TalkBehavior", "talking")]
        [InlineData("WalkingBehavior", "walking")]
        [InlineData("PatrolAgentBehavior", "patrolling")]
        [InlineData("StandGuardBehavior", "standing guard")]
        [InlineData("FightBehavior", "fighting")]
        [InlineData("FollowAgentBehavior", "following")]
        public void KnownBehaviorsHaveWords(string behavior, string words)
        {
            Assert.Equal(words, AgentActivityWords.Describe(behavior));
        }

        /// <summary>
        /// Round 105: someone hostile says what shows at a glance and matters for a fight:
        /// that they ride, that they are running away. Nothing else, and nothing when
        /// neither holds: in a fight the line has to be short.
        /// </summary>
        [Theory]
        [InlineData(false, false, null)]
        [InlineData(true, false, "mounted")]
        [InlineData(false, true, "fleeing")]
        [InlineData(true, true, "mounted, fleeing")]
        public void SomeoneHostileSaysWhatShowsAtAGlance(bool mounted, bool fleeing, string? expected)
        {
            Assert.Equal(expected, AgentActivityWords.DescribeHostile(mounted, fleeing));
        }

        [Fact]
        public void IdleAndUnknownBehaviorsHaveNone()
        {
            Assert.Null(AgentActivityWords.Describe("IdleAgentBehavior"));
            Assert.Null(AgentActivityWords.Describe("ScriptBehavior"));
            Assert.Null(AgentActivityWords.Describe(null));
        }

        [Fact]
        public void TheRefusalsFollowTheGamesTalkRule()
        {
            Assert.Equal("Sarkan is busy, playing a board game.", AgentActivityWords.DescribeBusy("Sarkan", "playing a board game"));
            Assert.Equal("Townsman is busy.", AgentActivityWords.DescribeBusy("Townsman", null));
            Assert.Equal("Tavern Keeper is busy. Come around to face them.", AgentActivityWords.BusyFromBehind("Tavern Keeper", null));
            Assert.Equal("Sarkan is busy, sitting. Come around to face them.", AgentActivityWords.BusyFromBehind("Sarkan", "sitting"));
            Assert.Equal("Dancer cannot be talked to right now.", AgentActivityWords.Unavailable("Dancer"));
        }

        /// <summary>
        /// Round 89, from the field log: "Game Host is too far to talk to, 2 meters." when
        /// the game's limit IS two meters. Close by, the tenth decides, so it is spoken.
        /// </summary>
        [Theory]
        [InlineData(2.3f, "Game Host is too far to talk to, 2.3 meters.")]
        [InlineData(3.6f, "Game Host is too far to talk to, 3.6 meters.")]
        [InlineData(3.0f, "Game Host is too far to talk to, 3 meters.")]
        [InlineData(12.4f, "Game Host is too far to talk to, 12 meters.")]
        public void TooFarSpeaksTheTenthWhileItMatters(float meters, string expected)
        {
            Assert.Equal(expected, AgentActivityWords.TooFar("Game Host", meters));
        }

        /// <summary>
        /// Round 97: the game mounts within 1.75 meters of a horse's middle, and its head
        /// keeps a player who walks straight at it 1.77 meters away. The side is where a
        /// rider gets close enough.
        /// </summary>
        [Theory]
        [InlineData(1.82f, "Rouncey is too far to mount, 1.8 meters. Come to its side.")]
        [InlineData(3.0f, "Rouncey is too far to mount, 3 meters. Come to its side.")]
        public void TooFarToMountSaysTheDistanceAndWhereToStand(float meters, string expected)
        {
            Assert.Equal(expected, AgentActivityWords.TooFarToMount("Rouncey", meters));
        }

        /// <summary>
        /// Round 89, from the field log: everyone in the tavern read "walking", the game
        /// host sitting at his own board included. The game's WalkingBehavior is its
        /// generic wander-between-spots behavior (SandBox, decompile-verified v1.5.7): it
        /// stays active while the character sits or works at a spot, so for it (and for
        /// idle or no behavior) what the body is doing decides; only moving reads walking.
        /// A specific behavior keeps its own words.
        /// </summary>
        [Theory]
        [InlineData("WalkingBehavior", true, false, false, "sitting")]
        [InlineData("WalkingBehavior", false, true, false, "busy")]
        [InlineData("WalkingBehavior", false, false, true, "walking")]
        [InlineData("WalkingBehavior", false, false, false, null)]
        [InlineData("IdleAgentBehavior", true, false, false, "sitting")]
        [InlineData(null, false, true, false, "busy")]
        [InlineData(null, false, false, true, null)]
        [InlineData("BoardGameAgentBehavior", true, false, false, "playing a board game")]
        [InlineData("FollowAgentBehavior", false, false, true, "following")]
        [InlineData("ScriptBehavior", true, false, false, "sitting")]
        public void TheBodyDecidesForWanderingCharacters(
            string? behavior, bool sitting, bool usingObject, bool moving, string? expected)
        {
            Assert.Equal(expected, AgentActivityWords.DescribeState(behavior, sitting, usingObject, moving));
        }

        /// <summary>
        /// Round 94 (the user's go-ahead): "busy" becomes what the character is doing at
        /// the spot, from the game's animation; a seated character keeps "sitting" first
        /// and adds the activity; the floor and the throne are named; "busy" stays only
        /// where the animation has no words. A specific behavior still wins.
        /// </summary>
        [Theory]
        [InlineData("WalkingBehavior", false, true, "tending the bar", SeatKind.Seat, "tending the bar")]
        [InlineData(null, false, true, "drinking", SeatKind.Seat, "drinking")]
        [InlineData(null, false, true, null, SeatKind.Seat, "busy")]
        [InlineData("WalkingBehavior", true, true, null, SeatKind.Seat, "sitting")]
        [InlineData("WalkingBehavior", true, true, "reading", SeatKind.Seat, "sitting, reading")]
        [InlineData("WalkingBehavior", true, true, "playing the oud", SeatKind.Seat, "sitting, playing the oud")]
        [InlineData("WalkingBehavior", true, true, null, SeatKind.Floor, "sitting on the floor")]
        [InlineData("WalkingBehavior", true, true, "sitting on the floor", SeatKind.Floor, "sitting on the floor")]
        [InlineData("WalkingBehavior", true, true, "drinking", SeatKind.Floor, "sitting on the floor, drinking")]
        [InlineData(null, true, true, null, SeatKind.Throne, "sitting on the throne")]
        [InlineData("WalkingBehavior", true, true, "sitting on a fence", SeatKind.Seat, "sitting on a fence")]
        [InlineData("WalkingBehavior", true, true, "standing", SeatKind.Seat, "sitting")]
        [InlineData("BoardGameAgentBehavior", true, true, "talking", SeatKind.Seat, "playing a board game")]
        public void TheActivityReplacesBusy_AndFollowsSitting(
            string? behavior, bool sitting, bool usingObject, string? activity, SeatKind seat, string? expected)
        {
            Assert.Equal(expected,
                AgentActivityWords.DescribeState(behavior, sitting, usingObject, moving: false, activity, seat));
        }

        /// <summary>
        /// Round 95 (the user's go-ahead): a seat that is not a plain chair is named by the
        /// game's own kind of seat (Chair.ChairType: Log, Sofa, Ground), and a character
        /// taking a seat reads "sitting down" without a posture in front.
        /// </summary>
        [Theory]
        [InlineData(true, null, SeatKind.Log, "sitting on a log")]
        [InlineData(true, null, SeatKind.Sofa, "sitting on a sofa")]
        [InlineData(true, null, SeatKind.Ground, "sitting on the ground")]
        [InlineData(true, "talking with Townswoman", SeatKind.Log, "sitting on a log, talking with Townswoman")]
        [InlineData(true, "drinking", SeatKind.Sofa, "sitting on a sofa, drinking")]
        [InlineData(false, "sitting down", SeatKind.Seat, "sitting down")]
        [InlineData(false, "standing", SeatKind.Seat, "standing")]
        public void TheSeatsOwnKindIsNamed(bool sitting, string? activity, SeatKind seat, string expected)
        {
            Assert.Equal(expected,
                AgentActivityWords.DescribeState("WalkingBehavior", sitting, usingObject: true, moving: false, activity, seat));
        }

        /// <summary>
        /// Round 96 (the user's ask: a companion read "following"; can it say whom?). The
        /// game's follow behavior holds the agent it follows, and its escort behavior the
        /// agent it leads and where to: both are named, the player as "you".
        /// </summary>
        [Theory]
        [InlineData("you", "following you")]
        [InlineData("Townsman", "following Townsman")]
        [InlineData(null, "following")]
        [InlineData("  ", "following")]
        public void AFollowerNamesWhomTheyFollow(string? whom, string expected)
        {
            Assert.Equal(expected, AgentActivityWords.Following(whom));
        }

        [Theory]
        [InlineData("you", null, "leading you")]
        [InlineData("you", "Headman", "leading you to Headman")]
        [InlineData("Townsman", "Guard", "leading Townsman to Guard")]
        [InlineData(null, "Headman", "leading the way to Headman")]
        [InlineData(null, null, "leading the way")]
        public void AnEscortNamesWhomTheyLeadAndWhere(string? whom, string? toWhom, string expected)
        {
            Assert.Equal(expected, AgentActivityWords.Leading(whom, toWhom));
        }

        /// <summary>Without a target to name, each behavior keeps a bare word, and an escort is not a follower.</summary>
        [Fact]
        public void WithoutATarget_TheBareWordsStand()
        {
            Assert.Equal("following", AgentActivityWords.Describe("FollowAgentBehavior"));
            Assert.Equal("leading the way", AgentActivityWords.Describe("EscortAgentBehavior"));
        }

        /// <summary>The behavior's own words, when the reader could name its target, replace the bare word.</summary>
        [Fact]
        public void ABehaviorsOwnWordsReplaceTheBareWord()
        {
            Assert.Equal("following you",
                AgentActivityWords.DescribeState("FollowAgentBehavior", sitting: false, usingObject: false, moving: true,
                    behaviorWords: "following you"));
            Assert.Equal("following",
                AgentActivityWords.DescribeState("FollowAgentBehavior", sitting: false, usingObject: false, moving: true));

            // The wander behavior is never a behavior with words of its own: the body decides.
            Assert.Equal("sitting",
                AgentActivityWords.DescribeState("WalkingBehavior", sitting: true, usingObject: true, moving: false,
                    behaviorWords: "following you"));
        }

        /// <summary>The refusal from behind names the activity: "is busy, tending the bar. Come around to face them."</summary>
        [Fact]
        public void TheRefusalFromBehindNamesTheActivity()
        {
            Assert.Equal("Tavern Keeper is busy, tending the bar. Come around to face them.",
                AgentActivityWords.BusyFromBehind("Tavern Keeper", "tending the bar"));
        }

        /// <summary>Beside "Talk" in the Apostrophe list an activity stays; only the bare "busy" goes (round 92).</summary>
        [Fact]
        public void BesideAnAction_AnActivityStays()
        {
            Assert.Equal("tending the bar", AgentActivityWords.StatusBesideAction("tending the bar", talkable: true));
            Assert.Equal("sitting, drinking", AgentActivityWords.StatusBesideAction("sitting, drinking", talkable: true));
        }

        /// <summary>
        /// Round 92, from the field log: F at the tavern keeper said "Tavern Keeper is busy,
        /// busy. Come around to face them." — her status IS "busy" (working at the bar), and
        /// the refusal said it again.
        /// </summary>
        [Fact]
        public void AStatusThatIsBusy_IsNotSaidTwice()
        {
            Assert.Equal("Tavern Keeper is busy.", AgentActivityWords.DescribeBusy("Tavern Keeper", "busy"));
            Assert.Equal("Tavern Keeper is busy. Come around to face them.",
                AgentActivityWords.BusyFromBehind("Tavern Keeper", "busy"));
        }

        /// <summary>
        /// Round 92, the user's choice: in the Apostrophe list "busy" as a status (working at
        /// something) clashed with "busy" as the talk note (not now) — "Tavern Keeper, busy,
        /// Talk". A person F can talk to drops the status "busy"; other statuses stay, and a
        /// person F cannot talk to keeps it.
        /// </summary>
        [Theory]
        [InlineData("busy", true, null)]
        [InlineData("Busy", true, null)]
        [InlineData("sitting", true, "sitting")]
        [InlineData("busy", false, "busy")]
        [InlineData(null, true, null)]
        public void BesideAnAction_TheStatusBusyGoes(string? status, bool talkable, string? expected)
        {
            Assert.Equal(expected, AgentActivityWords.StatusBesideAction(status, talkable));
        }

        [Theory]
        [InlineData("Tavern Keeper", "Tavern Keeper")]
        [InlineData(null, "This person")]
        [InlineData("", "This person")]
        [InlineData("   ", "This person")]
        public void ARefusalNamesThePerson_OrSaysThisPerson(string? name, string expected)
        {
            Assert.Equal(expected, AgentActivityWords.Who(name));
        }
    }
}
