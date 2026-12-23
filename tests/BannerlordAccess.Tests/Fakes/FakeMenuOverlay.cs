using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// What the game's panels with portraits share (GameMenuOverlay, v1.5.7): the popup of the
    /// portrait that was chosen, with its actions, and the time that the game holds while it is
    /// open. The settlement's panel and the army's are built on it.
    /// </summary>
    internal abstract class FakeMenuOverlay
    {
        /// <summary>The game's gate on every close, shut until ExecuteOnOverlayOpened opens it.</summary>
        private bool _closedHandled = true;

        public List<object> ContextList { get; } = new List<object>();

        [OnlyInTheFake]
        public int Openings { get; private set; }

        [OnlyInTheFake]
        public int Closings { get; private set; }

        /// <summary>
        /// Whether the game holds its time still for a portrait's popup (v1.5.7): choosing
        /// the portrait holds it, and a close lets it go only through the gate that
        /// ExecuteOnOverlayOpened opens. Every way out of a popup must let it go.
        /// </summary>
        [OnlyInTheFake]
        public bool TimeHeld { get; private set; }

        /// <summary>What the game does with the actions that were taken, and with whom each was, in order.</summary>
        [OnlyInTheFake]
        public List<string> Taken { get; } = new List<string>();

        /// <summary>What the game does as an action is taken, before it closes the popup.</summary>
        [OnlyInTheFake]
        public Action<string>? AsItIsTaken { get; set; }

        /// <summary>Whose popup is open or was last: the game keeps it after the close (v1.5.7, _contextMenuItem).</summary>
        [OnlyInTheFake]
        private FakePortrait? Chosen { get; set; }

        public void ExecuteOnOverlayOpened()
        {
            Openings++;
            _closedHandled = false;
        }

        /// <summary>The game's close (v1.5.7): the time goes through the gate.</summary>
        public virtual void ExecuteOnOverlayClosed()
        {
            Closings++;
            LetTimeGoThroughTheGate();
        }

        /// <summary>
        /// The game's own protected step when a portrait is chosen (v1.5.7): it empties the list
        /// of actions, fills it with that portrait's, and holds the time. Only the popup shows them.
        /// Where the time is held already, the game keeps the hold itself as what to go back to, and
        /// time would never run again: a popup is opened over a closed one only.
        /// </summary>
        internal virtual void ExecuteOnSetAsActiveContextMenuItem(FakePortrait portrait)
        {
            if (TimeHeld)
            {
                throw new InvalidOperationException("A portrait was chosen while the popup of another one still held the time.");
            }

            Chosen = portrait;
            ContextList.Clear();
            foreach (FakePopupAction action in portrait.Actions)
            {
                action.OfferedBy(ExecuteTroopAction);
            }

            ContextList.AddRange(portrait.Actions);
            TimeHeld = true;
        }

        /// <summary>What every action of the popup calls (v1.5.7): the action, then a close through the gate.</summary>
        internal void ExecuteTroopAction(object identifier)
        {
            Taken.Add($"{identifier}: {Chosen!.NameText}, the time {(TimeHeld ? "held" : "running")}");
            AsItIsTaken?.Invoke(identifier.ToString()!);
            LetTimeGoThroughTheGate();
        }

        [OnlyInTheFake]
        private void LetTimeGoThroughTheGate()
        {
            if (!_closedHandled)
            {
                TimeHeld = false;
                _closedHandled = true;
            }
        }
    }

    /// <summary>A person's portrait or a party's, on one of the game's panels.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay.GameMenuPartyItemVM")]
    internal sealed class FakePortrait
    {
        private readonly Action<FakePortrait> _onSetAsContextMenuActiveItem;

        /// <param name="panel">The panel whose popup a click opens. Null on the encounter's, where a click opens the page (v1.5.7).</param>
        public FakePortrait(FakeMenuOverlay? panel, string name, string description, params (int Flag, string Title)[] markers)
        {
            _onSetAsContextMenuActiveItem = panel == null ? _ => { } : (Action<FakePortrait>)panel.ExecuteOnSetAsActiveContextMenuItem;
            NameText = name;
            DescriptionText = description;
            Quests.AddRange(markers.Select(marker => new FakeQuestMarker(marker.Flag, marker.Title)));
        }

        /// <summary>What stands behind the portrait: a party, a settlement or a person, and only the one (v1.5.7). The game asks them for its tooltip.</summary>
        public FakePartyBase? Party { get; set; }

        public object? Settlement { get; set; }

        public FakeCharacterOfAHero? Character { get; set; }

        public string NameText { get; }

        public string DescriptionText { get; }

        /// <summary>The name is red: the person or the party is of a faction at war with the player's. No notable is ever, and no portrait of a place (v1.5.7).</summary>
        public bool IsEnemy { get; set; }

        /// <summary>The name is green: of the player's own faction.</summary>
        public bool IsAlly { get; set; }

        /// <summary>A picture on the portrait, of a person and of a party, except in the army's panel.</summary>
        public bool HasBloodFeud { get; set; }

        /// <summary>The bars of a dungeon on the portrait. The game sets it for a person alone.</summary>
        public bool IsCharacterInPrison { get; set; }

        /// <summary>
        /// Shown in the popup alone. Of a party, how far it is: empty while it is near, as one in the
        /// same settlement is. Of a person, where in the settlement they are, "Location: Tavern"; the
        /// label stands alone where the game knows no place (v1.5.7).
        /// </summary>
        public string LocationText { get; set; } = string.Empty;

        /// <summary>The rank of a notable's power, shown in their popup alone. The game sets it for a notable, and for nobody else (v1.5.7).</summary>
        public string? PowerText { get; set; }

        /// <summary>A party's healthy members as its portrait shows them, "?" where the party hides them; empty for a person.</summary>
        public string PartySizeLbl { get; set; } = string.Empty;

        /// <summary>A party's ships; the portrait shows the count only above 0, and only the naval expansion gives a party any.</summary>
        public int ShipCount { get; set; }

        /// <summary>The frame of the army's leader. Only the army's panel sets and shows it.</summary>
        public bool IsLeader { get; set; }

        /// <summary>False for a party of an army that has not reached it: the army's panel has a picture on it then.</summary>
        public bool IsMergedWithArmy { get; set; } = true;

        public List<object> Quests { get; } = new List<object>();

        [OnlyInTheFake]
        public List<object> Actions { get; } = new List<object>();

        /// <summary>What the settlement's panel lists of this person's quests in their popup.</summary>
        [OnlyInTheFake]
        public List<object> Issues { get; } = new List<object>();

        /// <summary>The pointer over the portrait, which the game sets only where a click opens a page (v1.5.7): a caravan, a garrison, militia and villagers have none.</summary>
        public string? EncyclopediaCursorEffect { get; set; } = "RightClickLink";

        /// <summary>What the game does as the page of the party's leader is opened.</summary>
        [OnlyInTheFake]
        public Action? AsItsPageOpens { get; set; }

        public void ExecuteSetAsContextMenuItem() => _onSetAsContextMenuActiveItem(this);

        /// <summary>The right click on a portrait of the settlement's panel, and the click on one of the encounter's (v1.5.7). The army's panel has neither; its popup opens the same page.</summary>
        public void ExecuteOpenEncyclopedia() => AsItsPageOpens?.Invoke();
    }

    /// <summary>What the game holds a party in: over a portrait it asks the tooltip of the party inside.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.Party.PartyBase")]
    internal sealed class FakePartyBase
    {
        public FakePartyBase(object? mobileParty)
        {
            MobileParty = mobileParty;
        }

        public object? MobileParty { get; }
    }

    /// <summary>The character behind a person's portrait, with the hero inside.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.CharacterObject")]
    internal sealed class FakeCharacterOfAHero
    {
        public FakeCharacterOfAHero(object? heroObject)
        {
            HeroObject = heroObject;
        }

        public object? HeroObject { get; }
    }

    /// <summary>One marker on a portrait: the game keeps one for each kind of quest, with the first such quest's title.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Quests.QuestMarkerVM")]
    internal sealed class FakeQuestMarker
    {
        public FakeQuestMarker(int flag, string title)
        {
            QuestMarkerType = flag;
            QuestTitle = new FakeTextObject(title);
        }

        public int QuestMarkerType { get; }

        public FakeTextObject QuestTitle { get; }

        /// <summary>What the quest is about, which the mouse shows over its line in a person's popup: the task's own description, or the journal's first entry (v1.5.7).</summary>
        public FakeHint QuestHint { get; set; } = new FakeHint();
    }

    /// <summary>
    /// One action of a popup. The popup's list holds the game's base type: a person's
    /// actions and a party's Manage or Donate are its subtype, and Talk to Party Leader is
    /// the base type itself (v1.5.7).
    /// </summary>
    [StandsFor("TaleWorlds.Core.ViewModelCollection.Generic.StringItemWithEnabledAndHintVM")]
    internal sealed class FakePopupAction
    {
        /// <summary>The popup's own call behind the action, set when the popup offers it.</summary>
        private Action<object> _onExecute = _ => { };

        /// <param name="identifier">Which of the game's actions it is, by the name of its value (MenuOverlayContextList). Left out, the text.</param>
        public FakePopupAction(string text, bool enabled = true, string? hint = null, string? identifier = null)
        {
            ActionText = text;
            IsEnabled = enabled;
            Hint = new FakeHint(hint ?? string.Empty);
            Identifier = identifier ?? text;
        }

        public string ActionText { get; }

        public bool IsEnabled { get; }

        /// <summary>The game's reason for a greyed-out action, empty for one that is enabled.</summary>
        public FakeHint Hint { get; }

        /// <summary>The value the game tells its actions apart by.</summary>
        public object Identifier { get; }

        [OnlyInTheFake]
        public int Runs { get; private set; }

        /// <summary>As the game's (v1.5.7): the popup's call runs only while the action is enabled.</summary>
        public void ExecuteAction()
        {
            Runs++;
            if (IsEnabled)
            {
                _onExecute(Identifier);
            }
        }

        [OnlyInTheFake]
        internal void OfferedBy(Action<object> onExecute) => _onExecute = onExecute;
    }
}
