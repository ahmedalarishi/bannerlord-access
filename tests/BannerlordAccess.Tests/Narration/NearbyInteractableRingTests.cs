using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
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
                peopleOnly: false, Target("agent:12", "Game Host"), out string? lost);

            Assert.Equal("agent:12", taken!.Id);
            Assert.Null(lost);
            Assert.False(ring.HasChoice);
        }

        [Fact]
        public void ATargetOutOfReachLeavesFToTheGame_AndActsOnceItIsInReach()
        {
            NearbyInteractableRing ring = Ring();
            ring.YieldToTarget();
            NavTarget host = Target("agent:12", "Game Host");

            Assert.Null(ring.TakeForInteractKey(peopleOnly: false, host, out string? lost));
            Assert.Null(lost);

            _nearby = new List<NearbyInteractable> { Person("agent:12", "Game Host", 1.4f) };
            Assert.Equal("agent:12", ring.TakeForInteractKey(peopleOnly: false, host, out _)!.Id);
        }

        [Fact]
        public void TheTargetActsOnce_ThenFIsTheGamesAgain()
        {
            _nearby = new List<NearbyInteractable> { Person("agent:12", "Game Host", 1.4f) };
            NearbyInteractableRing ring = Ring();
            ring.YieldToTarget();
            NavTarget host = Target("agent:12", "Game Host");

            Assert.NotNull(ring.TakeForInteractKey(peopleOnly: false, host, out _));
            Assert.Null(ring.TakeForInteractKey(peopleOnly: false, host, out _));
        }

        [Fact]
        public void WithoutABracketGesture_TheSelectedTargetDoesNotAct()
        {
            _nearby = new List<NearbyInteractable> { Person("agent:12", "Game Host", 1.4f) };

            Assert.Null(Ring().TakeForInteractKey(peopleOnly: false, Target("agent:12", "Game Host"), out _));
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
                peopleOnly: false, Target("agent:12", "Game Host"), out _);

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
                peopleOnly: false,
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
                peopleOnly: false,
                new NavTarget("chair:6:9:1", "Chair", 6.0f, 9.0f, 1.0f, NavTargetCategories.Objects),
                out _));
            Assert.Null(ring.TakeForInteractKey(
                peopleOnly: false,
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
            Assert.Null(ring.TakeForInteractKey(peopleOnly: true, null, out string? lost));
            Assert.Null(lost);
            Assert.True(ring.HasChoice);

            ring.YieldToTarget();
            Assert.Null(ring.TakeForInteractKey(
                peopleOnly: true,
                new NavTarget("chair:4:9:1", "Chair", 4.0f, 9.0f, 1.0f, NavTargetCategories.Objects),
                out _));
            Assert.Equal("agent:12", ring.TakeForInteractKey(
                peopleOnly: true, Target("agent:12", "Game Host"), out _)!.Id);
        }

        [Fact]
        public void ANearbyChoiceThatLeftReach_IsNamedForTheExplanation_AndGone()
        {
            _nearby = new List<NearbyInteractable> { Person("agent:7", "Ransom Broker", 0.9f) };
            NearbyInteractableRing ring = Ring();
            ring.Next();
            _nearby = new List<NearbyInteractable>();

            Assert.Null(ring.TakeForInteractKey(peopleOnly: false, null, out string? lost));
            Assert.Equal("Ransom Broker", lost);
            Assert.Null(ring.TakeForInteractKey(peopleOnly: false, null, out lost));
            Assert.Null(lost);
        }

        [Fact]
        public void ANearbyChoiceInReach_IsTakenOnce()
        {
            _nearby = new List<NearbyInteractable> { Person("agent:7", "Ransom Broker", 0.9f) };
            NearbyInteractableRing ring = Ring();
            ring.Next();

            Assert.Equal("agent:7", ring.TakeForInteractKey(peopleOnly: false, null, out _)!.Id);
            Assert.Null(ring.TakeForInteractKey(peopleOnly: false, null, out _));
        }

        private static NearbyInteractable Person(string id, string name, float meters) =>
            new NearbyInteractable(id, name, meters, isPerson: true);

        private static NavTarget Target(string id, string name) =>
            new NavTarget(id, name, 0f, 0f, 0f, NavTargetCategories.Characters);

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
