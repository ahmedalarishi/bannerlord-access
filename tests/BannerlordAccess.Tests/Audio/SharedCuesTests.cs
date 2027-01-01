using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Audio;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The bank of cue sounds that the tests share is only read (<see cref="SharedCues"/>). A test
    /// that changed one of its numbers or sounds would change what the tests after it measure,
    /// and which those are is another lot in every run. So these look at the bank when the
    /// others are done.
    /// </summary>
    [Collection(CountedLastCollection.Name)]
    public class SharedCuesTests
    {
        [Fact]
        public void No_test_has_changed_a_number_that_the_shared_cues_are_made_and_placed_by()
        {
            AssertAsMade(new CueCoding(), SharedCues.Bank.Coding, "the coding");
            foreach (KeyValuePair<string, CueSpec> cue in CueSounds.All)
            {
                AssertAsMade(cue.Value, SharedCues.Bank.Cue(cue.Key).Recipe, $"the recipe of the {cue.Key}");
            }
        }

        /// <summary>Held against the same cues made anew, at their own pitch and as made ahead: the versions that the most tests take.</summary>
        [Fact]
        public void No_test_has_changed_a_shared_sound()
        {
            CueBank anew = SharedCues.NothingMadeYet();
            foreach (string name in CueSounds.All.Select(cue => cue.Key))
            {
                foreach (CueGlide glide in new[] { CueGlide.Falling, CueGlide.Level, CueGlide.Rising })
                {
                    IEnumerable<short> asMade = anew.Cue(name).Samples(glide, 0);
                    Assert.True(asMade.SequenceEqual(SharedCues.Bank.Cue(name).Samples(glide, 0)), $"A test has written into the shared {name}, {glide}. It needs a copy of its own.");
                }
            }
        }

        private static void AssertAsMade(object anew, object shared, string whose)
        {
            foreach (PropertyInfo number in anew.GetType().GetProperties())
            {
                object? before = ToCompare(number.GetValue(anew)), now = ToCompare(number.GetValue(shared));
                Assert.True(Equals(before, now), $"A test has set {number.Name} of {whose} from {before} to {now}. It needs one of its own.");
            }
        }

        /// <summary>The notes of a chord as words: two lists are not equal because they hold the same.</summary>
        private static object? ToCompare(object? value)
        {
            return value is IEnumerable<ChordNote> notes ? string.Join(", ", notes.Select(note => $"{note.Multiple} at {note.Strength}")) : value;
        }
    }
}
