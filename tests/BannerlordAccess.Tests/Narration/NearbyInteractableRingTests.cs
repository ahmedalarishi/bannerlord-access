using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The nearby-interactables ring (round 87, user design): Apostrophe and SemiColon
    /// cycle what F could act on right now, nearest first; the choice follows its id
    /// while things move, lapses when the thing leaves reach, and clears once used.
    /// </summary>
    public class NearbyInteractableRingTests
    {
        private List<NearbyInteractable> _nearby = new List<NearbyInteractable>();

        private NearbyInteractableRing Ring() => new NearbyInteractableRing(() => _nearby);

        private static NearbyInteractable Thing(string id, string name, float meters) =>
            new NearbyInteractable(id, name, meters);

        [Fact]
        public void NothingNearbySaysSo_AndLeavesNoChoice()
        {
            NearbyInteractableRing ring = Ring();

            Assert.Equal("Nothing to interact with nearby.", ring.Next());
            Assert.Equal("Nothing to interact with nearby.", ring.Previous());
            Assert.False(ring.HasChoice);
            Assert.Null(ring.Selected);
        }

        [Fact]
        public void NextWalksTheListAndWraps_PreviousStartsFromTheFarEnd()
        {
            _nearby = new List<NearbyInteractable>
            {
                Thing("chair", "Chair", 0.8f),
                Thing("host", "Game Host, sitting", 1.5f),
                Thing("door", "To the town", 2.4f),
            };
            NearbyInteractableRing ring = Ring();

            Assert.Equal("Chair, 1 of 3", ring.Next());
            Assert.Equal("Game Host, sitting, 2 of 3", ring.Next());
            Assert.Equal("To the town, 3 of 3", ring.Next());
            Assert.Equal("Chair, 1 of 3", ring.Next());
            Assert.Equal("To the town, 3 of 3", ring.Previous());

            Assert.Equal("To the town, 3 of 3", Ring().Previous());
        }

        [Fact]
        public void TheChoiceFollowsItsIdWhenTheOrderChanges()
        {
            _nearby = new List<NearbyInteractable> { Thing("chair", "Chair", 0.8f), Thing("host", "Game Host", 1.5f) };
            NearbyInteractableRing ring = Ring();
            ring.Next();
            ring.Next();

            _nearby = new List<NearbyInteractable> { Thing("host", "Game Host", 0.5f), Thing("chair", "Chair", 1.2f) };

            Assert.Equal("host", ring.Selected!.Id);
            Assert.Equal("Chair, 2 of 2", ring.Next());
        }

        [Fact]
        public void TheChoiceLapsesWhenTheThingLeavesReach_KeepingItsNameForTheExplanation()
        {
            _nearby = new List<NearbyInteractable> { Thing("host", "Game Host", 1.5f) };
            NearbyInteractableRing ring = Ring();
            ring.Next();
            Assert.True(ring.HasChoice);

            _nearby = new List<NearbyInteractable>();

            Assert.Null(ring.Selected);
            Assert.False(ring.HasChoice);
            Assert.Equal("Game Host", ring.ChosenName);
        }

        /// <summary>
        /// Round 89, from the field log: "Game Host, walking is no longer in reach." The
        /// status belongs to the browsing line only; explanations use the bare name.
        /// </summary>
        [Fact]
        public void TheStatusReadsWhileBrowsing_ButTheLapseUsesTheBareName()
        {
            _nearby = new List<NearbyInteractable> { new NearbyInteractable("host", "Game Host", 1.5f, status: "sitting") };
            NearbyInteractableRing ring = Ring();

            Assert.Equal("Game Host, sitting, 1 of 1", ring.Next());

            _nearby = new List<NearbyInteractable>();
            Assert.Null(ring.Selected);
            Assert.Equal("Game Host", ring.ChosenName);
        }

        /// <summary>
        /// Round 92, the user's ask: the ring says what F does with each choice — the
        /// game's own prompt action — or, where F cannot, why; explanations still use
        /// the bare name.
        /// </summary>
        [Fact]
        public void TheBrowsingLineSaysWhatFDoes_OrWhyItCannot()
        {
            _nearby = new List<NearbyInteractable>
            {
                new NearbyInteractable("chair", "Chair", 0.8f, action: "Sit"),
                new NearbyInteractable("host", "Game Host", 1.5f, status: "sitting", action: "Talk"),
                new NearbyInteractable("keeper", "Tavern Keeper", 1.9f, status: "busy", action: "busy, come around to face them"),
            };
            NearbyInteractableRing ring = Ring();

            Assert.Equal("Chair, Sit, 1 of 3", ring.Next());
            Assert.Equal("Game Host, sitting, Talk, 2 of 3", ring.Next());
            Assert.Equal("Tavern Keeper, busy, come around to face them, 3 of 3", ring.Next());

            _nearby = new List<NearbyInteractable>();
            Assert.Null(ring.Selected);
            Assert.Equal("Tavern Keeper", ring.ChosenName);
        }

        /// <summary>
        /// Round 94, the user's design (from the field log: brackets to the Game Host, a
        /// walk over, F, and the answer "Ransom Broker is no longer in reach" for an
        /// Apostrophe choice made a minute earlier): F acts on the latest choice from
        /// either list. Once the bracket list is used, the Apostrophe choice is dropped
        /// and the bracket target is what F acts on as soon as it is within reach.
        /// </summary>
        [Fact]
        public void AfterTheBracketListIsUsed_FActsOnItsTarget_NotOnTheOlderNearbyChoice()
        {
            _nearby = new List<NearbyInteractable> { Person("agent:7", "Ransom Broker", 0.9f) };
            NearbyInteractableRing ring = Ring();
            ring.Next();

            ring.YieldToTarget();
            _nearby = new List<NearbyInteractable> { Person("agent:12", "Game Host", 1.1f) };

            NearbyInteractable? taken = ring.TakeForInteractKey(
                seated: false, Target("agent:12", "Game Host"), out string? lost);

            Assert.Equal("agent:12", taken!.Id);
            Assert.Null(lost);
            Assert.False(ring.HasChoice);
        }

        /// <summary>A horse 1.82 meters away, as the nearby list reports it: named, with the reason F will say.</summary>
        private NearbyInteractableRing RingBesideAHorseOutOfReach(out string why)
        {
            why = AgentActivityWords.TooFarToMount("Rouncey", 1.82f);
            _nearby = new List<NearbyInteractable>
            {
                new NearbyInteractable("agent:7", "Rouncey", 1.82f, action: AgentActivityWords.TooFarToMountNote, refusal: why),
            };
            return Ring();
        }

        /// <summary>
        /// Round 97, from the field: beside a horse 1.8 meters away the list was empty
        /// and F said "Nothing to interact." The horse is now listed with its reason; F
        /// says the reason in full, keeps the choice, and mounts from it once the player
        /// has stepped into reach.
        /// </summary>
        [Fact]
        public void AHorseCloseButOutOfReach_IsListedWithItsReason_AndMountsOnceInReach()
        {
            NearbyInteractableRing ring = RingBesideAHorseOutOfReach(out _);

            Assert.Equal("Rouncey, too far to mount, come to its side, 1 of 1", ring.Next());
            Assert.Null(ring.TakeForInteractKey(seated: false, selectedTarget: null, out string? said));
            Assert.Equal("Rouncey is too far to mount, 1.8 meters. Come to its side.", said);
            Assert.True(ring.HasChoice);

            _nearby = new List<NearbyInteractable>
            {
                new NearbyInteractable("agent:7", "Rouncey", 1.1f, action: "Mount"),
            };
            Assert.Equal("agent:7", ring.TakeForInteractKey(seated: false, selectedTarget: null, out said)!.Id);
            Assert.Null(said);
        }

        [Fact]
        public void TheBracketTargetHorseOutOfReach_ExplainsItselfTheSameWay()
        {
            NearbyInteractableRing ring = RingBesideAHorseOutOfReach(out string why);
            ring.YieldToTarget();
            NavTarget horse = new NavTarget("agent:7", "Rouncey", 1f, 1.5f, 0f, NavTargetCategories.Mounts, inReach: false);

            Assert.Null(ring.TakeForInteractKey(seated: false, horse, out string? said));
            Assert.Equal(why, said);
            Assert.True(ring.TargetClaims);
        }

        [Fact]
        public void ATargetOutOfReachLeavesFToTheGame_AndActsOnceItIsInReach()
        {
            NearbyInteractableRing ring = Ring();
            ring.YieldToTarget();
            NavTarget host = Target("agent:12", "Game Host");

            Assert.Null(ring.TakeForInteractKey(seated: false, host, out string? lost));
            Assert.Null(lost);

            _nearby = new List<NearbyInteractable> { Person("agent:12", "Game Host", 1.4f) };
            Assert.Equal("agent:12", ring.TakeForInteractKey(seated: false, host, out _)!.Id);
        }

        [Fact]
        public void TheTargetActsOnce_ThenFIsTheGamesAgain()
        {
            _nearby = new List<NearbyInteractable> { Person("agent:12", "Game Host", 1.4f) };
            NearbyInteractableRing ring = Ring();
            ring.YieldToTarget();
            NavTarget host = Target("agent:12", "Game Host");

            Assert.NotNull(ring.TakeForInteractKey(seated: false, host, out _));
            Assert.Null(ring.TakeForInteractKey(seated: false, host, out _));
        }

        [Fact]
        public void WithoutABracketGesture_TheSelectedTargetDoesNotAct()
        {
            _nearby = new List<NearbyInteractable> { Person("agent:12", "Game Host", 1.4f) };

            Assert.Null(Ring().TakeForInteractKey(seated: false, Target("agent:12", "Game Host"), out _));
        }

        [Fact]
        public void ANearbyStepAfterTheBracketList_TakesFBack()
        {
            _nearby = new List<NearbyInteractable>
            {
                new NearbyInteractable("object:1.0:2.0:0.0", "Chair", 0.6f, x: 1f, y: 2f, z: 0f),
                Person("agent:12", "Game Host", 1.4f),
            };
            NearbyInteractableRing ring = Ring();
            ring.YieldToTarget();
            ring.Next();

            NearbyInteractable? taken = ring.TakeForInteractKey(
                seated: false, Target("agent:12", "Game Host"), out _);

            Assert.Equal("Chair", taken!.Name);
        }

        /// <summary>
        /// A seat or a door is the same thing in both lists when it stands at the same
        /// place: the lists name them by different ids (chair: and object:).
        /// </summary>
        [Fact]
        public void ASeatTargetIsFoundByItsPlace()
        {
            _nearby = new List<NearbyInteractable>
            {
                new NearbyInteractable("object:4.0:9.0:1.0", "Chair", 0.7f, x: 4.0f, y: 9.0f, z: 1.0f),
                new NearbyInteractable("object:10.2:5.1:1.0", "Board game seat", 1.2f, x: 10.2f, y: 5.1f, z: 1.0f),
            };
            NearbyInteractableRing ring = Ring();
            ring.YieldToTarget();

            NearbyInteractable? taken = ring.TakeForInteractKey(
                seated: false,
                new NavTarget("chair:10:5:1", "Board game seat", 10.2f, 5.1f, 1.0f, NavTargetCategories.Objects),
                out _);

            Assert.Equal("Board game seat", taken!.Name);
        }

        [Fact]
        public void ATargetElsewhereIsNotMistakenForANearbyThing()
        {
            _nearby = new List<NearbyInteractable>
            {
                new NearbyInteractable("object:4.0:9.0:1.0", "Chair", 0.7f, x: 4.0f, y: 9.0f, z: 1.0f),
            };
            NearbyInteractableRing ring = Ring();
            ring.YieldToTarget();

            Assert.Null(ring.TakeForInteractKey(
                seated: false,
                new NavTarget("chair:6:9:1", "Chair", 6.0f, 9.0f, 1.0f, NavTargetCategories.Objects),
                out _));
            Assert.Null(ring.TakeForInteractKey(
                seated: false,
                new NavTarget("chair:4:9:4", "Chair", 4.0f, 9.0f, 4.0f, NavTargetCategories.Objects),
                out _));
        }

        /// <summary>
        /// Seated, the game's F only talks (round 89): a person is handed over, anything
        /// else stays chosen and the press is the game's own stand-up.
        /// </summary>
        [Fact]
        public void Seated_OnlyAPersonIsHandedOver_FromEitherList()
        {
            var chair = new NearbyInteractable("object:4.0:9.0:1.0", "Chair", 0.7f, x: 4.0f, y: 9.0f, z: 1.0f);
            _nearby = new List<NearbyInteractable> { chair, Person("agent:12", "Game Host", 1.4f) };

            NearbyInteractableRing ring = Ring();
            ring.Next();
            Assert.Null(ring.TakeForInteractKey(seated: true, null, out string? lost));
            Assert.Null(lost);
            Assert.True(ring.HasChoice);

            ring.YieldToTarget();
            Assert.Null(ring.TakeForInteractKey(
                seated: true,
                new NavTarget("chair:4:9:1", "Chair", 4.0f, 9.0f, 1.0f, NavTargetCategories.Objects),
                out _));
            Assert.Equal("agent:12", ring.TakeForInteractKey(
                seated: true, Target("agent:12", "Game Host"), out _)!.Id);
        }

        [Fact]
        public void ANearbyChoiceThatLeftReach_IsNamedForTheExplanation_AndGone()
        {
            _nearby = new List<NearbyInteractable> { Person("agent:7", "Ransom Broker", 0.9f) };
            NearbyInteractableRing ring = Ring();
            ring.Next();
            _nearby = new List<NearbyInteractable>();

            Assert.Null(ring.TakeForInteractKey(seated: false, null, out string? lost));
            Assert.Equal("Ransom Broker is no longer in reach.", lost);
            Assert.Null(ring.TakeForInteractKey(seated: false, null, out lost));
            Assert.Null(lost);
        }

        /// <summary>
        /// Round 95 (the user's ask): while the player sits, the list offers their own
        /// seat with the game's "Get Up", and F on it is handed over like a person is, so
        /// the game's own handler stands them up whatever the camera looks at.
        /// </summary>
        [Fact]
        public void Seated_TheSeatInUseIsHandedOver()
        {
            var seat = new NearbyInteractable(
                NearbyInteractable.CurrentUseId, "Board game seat", 0f, action: "Get Up", isCurrentUse: true);
            _nearby = new List<NearbyInteractable> { seat, Person("agent:12", "Game Host", 1.4f) };
            NearbyInteractableRing ring = Ring();

            Assert.Equal("Board game seat, Get Up, 1 of 2", ring.Next());
            NearbyInteractable? taken = ring.TakeForInteractKey(seated: true, null, out string? explanation);

            Assert.Same(seat, taken);
            Assert.Null(explanation);
            Assert.False(ring.HasChoice);
        }

        /// <summary>
        /// Standing up by any other way (the game's own F) leaves no stale choice behind:
        /// the seat entry is forgotten, anything else chosen stays.
        /// </summary>
        [Fact]
        public void ForgettingAnEntryDropsOnlyThatChoice()
        {
            _nearby = new List<NearbyInteractable>
            {
                new NearbyInteractable(NearbyInteractable.CurrentUseId, "Chair", 0f, action: "Get Up", isCurrentUse: true),
                Person("agent:12", "Game Host", 1.4f),
            };
            NearbyInteractableRing ring = Ring();
            ring.Next();

            ring.Forget("agent:12");
            Assert.True(ring.HasChoice);

            ring.Forget(NearbyInteractable.CurrentUseId);
            Assert.False(ring.HasChoice);
            Assert.Null(ring.ChosenName);
        }

        /// <summary>
        /// A listed thing F cannot act on right now (a moving horse cannot be dismounted;
        /// a horse beyond the rider's skill cannot be mounted) says why on F, nothing is
        /// handed to the game, and the choice stays for when it becomes possible.
        /// </summary>
        [Fact]
        public void AChoiceThatCannotActNow_SpeaksItsReason_AndStaysChosen()
        {
            _nearby = new List<NearbyInteractable>
            {
                new NearbyInteractable("agent:3", "Sumpter Horse", 0f, action: "stop to dismount", refusal: "Stop to dismount."),
            };
            NearbyInteractableRing ring = Ring();
            Assert.Equal("Sumpter Horse, stop to dismount, 1 of 1", ring.Next());

            Assert.Null(ring.TakeForInteractKey(seated: false, null, out string? explanation));
            Assert.Equal("Stop to dismount.", explanation);
            Assert.True(ring.HasChoice);

            _nearby = new List<NearbyInteractable> { new NearbyInteractable("agent:3", "Sumpter Horse", 0f, action: "Dismount") };
            Assert.Equal("agent:3", ring.TakeForInteractKey(seated: false, null, out explanation)!.Id);
            Assert.Null(explanation);
        }

        [Fact]
        public void ABracketTargetThatCannotActNow_SpeaksItsReason_AndKeepsItsClaim()
        {
            _nearby = new List<NearbyInteractable>
            {
                new NearbyInteractable(
                    "agent:9", "Aserai Horse", 1.2f,
                    action: "Riding Skill Not Adequate To Mount",
                    refusal: "Aserai Horse, Riding Skill Not Adequate To Mount"),
            };
            NearbyInteractableRing ring = Ring();
            ring.YieldToTarget();
            var horse = new NavTarget("agent:9", "Aserai Horse", 0f, 0f, 0f, NavTargetCategories.Mounts);

            Assert.Null(ring.TakeForInteractKey(seated: false, horse, out string? explanation));
            Assert.Equal("Aserai Horse, Riding Skill Not Adequate To Mount", explanation);
            Assert.True(ring.TargetClaims);
        }

        [Fact]
        public void ANearbyChoiceInReach_IsTakenOnce()
        {
            _nearby = new List<NearbyInteractable> { Person("agent:7", "Ransom Broker", 0.9f) };
            NearbyInteractableRing ring = Ring();
            ring.Next();

            Assert.Equal("agent:7", ring.TakeForInteractKey(seated: false, null, out _)!.Id);
            Assert.Null(ring.TakeForInteractKey(seated: false, null, out _));
        }

        private static NearbyInteractable Person(string id, string name, float meters) =>
            new NearbyInteractable(id, name, meters, isPerson: true);

        private static NavTarget Target(string id, string name) =>
            new NavTarget(id, name, 0f, 0f, 0f, NavTargetCategories.Neutral);

        /// <summary>
        /// Round 98, from the field: "Rouncey, Mount, 1 of 2" and "Rouncey, Mount, 2 of 2"
        /// were two horses standing side by side, and nothing said which was which.
        /// Entries that would read the same say where they are, in the bracket list's own
        /// words; an entry that reads like no other stays as short as it was.
        /// </summary>
        [Fact]
        public void EntriesThatReadTheSame_SayWhereTheyAre()
        {
            _nearby = new List<NearbyInteractable>
            {
                new NearbyInteractable("agent:7", "Rouncey", 1.0f, action: "Mount", x: -1f, y: 0.2f, z: 0f),
                new NearbyInteractable("agent:9", "Rouncey", 1.6f, action: "Mount", x: 1.5f, y: 0.5f, z: 0f),
                new NearbyInteractable("agent:3", "Horse Trader", 1.8f, action: "Talk", isPerson: true, x: 0f, y: 1.8f, z: 0f),
            };
            var ring = new NearbyInteractableRing(() => _nearby, () => new NavPlayerState(0f, 0f, 0f, facingX: 0f, facingY: 1f));

            Assert.Equal("Rouncey, Mount, left, 79 degrees, 1 meter, 1 of 3", ring.Next());
            Assert.Equal("Rouncey, Mount, right, 72 degrees, 2 meters, 2 of 3", ring.Next());
            Assert.Equal("Horse Trader, Talk, 3 of 3", ring.Next());
        }

        [Fact]
        public void OnAHorse_TwinsSayWhereTheyAreFromTheHorse()
        {
            // Round 109: every spoken direction of a rider counts from where the horse heads.
            _nearby = new List<NearbyInteractable>
            {
                new NearbyInteractable("agent:7", "Townsman", 1.0f, action: "Talk", isPerson: true, x: 0f, y: 1f, z: 0f),
                new NearbyInteractable("agent:9", "Townsman", 1.5f, action: "Talk", isPerson: true, x: 1.5f, y: 0f, z: 0f),
            };
            var ring = new NearbyInteractableRing(
                () => _nearby,
                () => new NavPlayerState(0f, 0f, 0f, facingX: 0f, facingY: 1f, headingX: 1f, headingY: 0f));

            // The horse heads east: the one to the north is on its left, the one to the east ahead.
            Assert.Equal("Townsman, Talk, left, 90 degrees, 1 meter, 1 of 2", ring.Next());
            Assert.Equal("Townsman, Talk, straight ahead, 2 meters, 2 of 2", ring.Next());
        }

        [Fact]
        public void TwinsWithDifferentReasonsAlreadyDiffer_AndStayShort()
        {
            _nearby = new List<NearbyInteractable>
            {
                new NearbyInteractable("agent:7", "Rouncey", 1.0f, action: "Mount", x: -1f, y: 0.2f, z: 0f),
                new NearbyInteractable("agent:9", "Rouncey", 1.9f, action: AgentActivityWords.TooFarToMountNote, x: 1.9f, y: 0f, z: 0f),
            };
            var ring = new NearbyInteractableRing(() => _nearby, () => new NavPlayerState(0f, 0f, 0f, facingX: 0f, facingY: 1f));

            Assert.Equal("Rouncey, Mount, 1 of 2", ring.Next());
            Assert.Equal("Rouncey, too far to mount, come to its side, 2 of 2", ring.Next());
        }

        [Fact]
        public void WithoutThePlayersPoseOrAPlace_TwinsReadAsBefore()
        {
            _nearby = new List<NearbyInteractable>
            {
                new NearbyInteractable("agent:7", "Rouncey", 1.0f, action: "Mount", x: -1f, y: 0.2f, z: 0f),
                new NearbyInteractable("agent:9", "Rouncey", 1.6f, action: "Mount"),
            };

            Assert.Equal("Rouncey, Mount, 1 of 2", Ring().Next());

            var withPose = new NearbyInteractableRing(() => _nearby, () => new NavPlayerState(0f, 0f, 0f, facingX: 0f, facingY: 1f));
            Assert.Equal("Rouncey, Mount, left, 79 degrees, 1 meter, 1 of 2", withPose.Next());
            Assert.Equal("Rouncey, Mount, 2 of 2", withPose.Next()); // no place known for this one
        }

        [Fact]
        public void ClearDropsTheChoice()
        {
            _nearby = new List<NearbyInteractable> { Thing("host", "Game Host", 1.5f) };
            NearbyInteractableRing ring = Ring();
            ring.Next();

            ring.Clear();

            Assert.False(ring.HasChoice);
            Assert.Null(ring.Selected);
            Assert.Null(ring.ChosenName);
        }
    }
}
