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
