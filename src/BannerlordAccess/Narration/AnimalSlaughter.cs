using System;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// U on an animal in the inventory (round 165, the owner's choice): the button "Slaughter" of
    /// its row. The game does it at one click and takes nothing back, so the first press reads
    /// what the game warns of over the button, and the next one on the same row does it. A horse
    /// is none of this class's animals, though the game would slaughter one too: U puts it on.
    ///
    /// Switched off, on the owner's word (<see cref="ModSettings.AnimalSlaughterKey"/>): what the
    /// last sentence below says of a slaughter is not how it should go for a player. It is decided
    /// how it should (round 168), and not built: U only marks an animal, Enter slaughters it with
    /// everything else that Enter confirms, and Escape forgets the mark.
    ///
    /// Whether it can be done the game works out as the mouse comes over a row, and a press of the
    /// button asks no more than that (SPItemVM.UpdateCanBeSlaughtered and
    /// SPInventoryVM.ProcessItemSlaughter, read from the game's code, v1.5.7). No mouse presses
    /// without coming over the row first, and this key does. So it has that worked out anew at
    /// every press. In a trade the old answer would let the player keep for nothing what they had
    /// just bought: a slaughter makes all that was done before it the state that Escape goes back to.
    /// </summary>
    internal sealed class AnimalSlaughter : ScreenRows
    {
        private readonly object _viewModel;

        /// <summary>How many the player was asked about last, on which row, and how many things the player had then.</summary>
        private readonly HeardChoice _heard = new HeardChoice();

        /// <param name="viewModel">The inventory screen's, which knows whether Shift or Ctrl is held and what was moved.</param>
        /// <param name="log">Where a failed read or press is told.</param>
        internal AnimalSlaughter(object viewModel, LogService log)
            : base(log)
        {
            _viewModel = viewModel;
        }

        /// <summary>Whether U on this row is about slaughtering: the item is an animal by the game's own type, which a mount or a pack horse is not.</summary>
        internal bool Concerns(object item) => Text(item, "TypeName") == "Animal";

        /// <summary>The cursor came to a row, or something was moved: the next U asks again.</summary>
        internal void Forget() => _heard.Forget();

        /// <summary>U: slaughters as many as it was asked about right before, on this row, and asks otherwise. Where it cannot be done it says why.</summary>
        internal string Press(object item, bool theirSide)
        {
            (int count, string keys) = AtOnePress(item);
            (int, int) question = (count, AllOfYours());
            bool wasAsked = question.Equals(_heard.On(item));
            _heard.Forget();
            Run(item, "UpdateCanBeSlaughtered");
            if (!Is(item, "CanBeSlaughtered"))
            {
                return theirSide ? SlaughterWords.NotYours : WhyNot();
            }

            if (wasAsked)
            {
                return Slaughter(item);
            }

            _heard.Keep(item, question);
            return SlaughterWords.Ask(Tooltip(item, "SlaughterHint"), count, keys);
        }

        /// <summary>
        /// How many things are on your side. The question is good for the screen as it stood: the
        /// game's own keys, A and D, and the mouse move things while the cursor stays on its row,
        /// and a slaughter would make final what they did.
        /// </summary>
        private int AllOfYours() => List(_viewModel, "RightItemListVM").Sum(row => Number(row, "ItemCount"));

        /// <summary>
        /// How many the game takes at this press, and what has to be pressed for so many: five with
        /// Shift, else all with Ctrl, and never more than there are (SPInventoryVM.SlaughterItem,
        /// read from the game's code, v1.5.7).
        /// </summary>
        private (int Count, string Keys) AtOnePress(object item)
        {
            int there = Number(item, "ItemCount");
            (int count, string keys) = Is(_viewModel, "IsFiveStackModifierActive") ? (Math.Min(5, there), "Shift plus {U}")
                : Is(_viewModel, "IsEntireStackModifierActive") ? (there, "Ctrl plus {U}")
                : (1, "{U}");
            return count > 1 ? (count, keys) : (1, "{U}");
        }

        private string Slaughter(object item)
        {
            string name = Text(item, "ItemDescription");
            int gone = Gone(() => Number(item, "ItemCount"), () => Run(item, "ExecuteSlaughterItem"));
            if (gone > 0)
            {
                return MoveWords.Did("Slaughtered", gone, name);
            }

            Log.Warn($"The game says that '{name}' can be slaughtered, and a press of its button slaughtered none.");
            return QuestionWords.DidNotWork;
        }

        /// <summary>
        /// Why the game says no: the screen is for storing alone, or something was moved that is
        /// not settled yet, anything in a trade and some of the same kind elsewhere. The screen
        /// has no button then, and no word (InventoryLogic.CanSlaughterItem and
        /// InventoryItemTuple.xml, read from the game's code and files, v1.5.7).
        /// </summary>
        private string WhyNot() =>
            !Is(_viewModel, "_inventoryLogic.IsSpecialActionsPermitted") ? SlaughterWords.NotHere
            : Is(_viewModel, "_inventoryLogic._transactionHistory.IsEmpty") ? SlaughterWords.NotNow
            : SlaughterWords.ConfirmFirst;
    }
}
