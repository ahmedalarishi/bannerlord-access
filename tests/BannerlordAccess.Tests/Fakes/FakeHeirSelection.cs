using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The choice of an heir as the game's window keeps it (HeirSelectionPopupVM and its prefab,
    /// read from the game's code, v1.5.7): the heirs as a list of buttons, of which one is always
    /// chosen, the one it shows beside them, and the button that asks once more.
    /// </summary>
    [StandsFor(HeirTypes.Popup + "HeirSelectionPopupVM")]
    internal sealed class FakeHeirSelection
    {
        public FakeHeirSelection(params FakeHeir[] heirs)
        {
            HeirApparents = heirs.ToList();
            CurrentSelectedHero = HeirApparents[0];
            CurrentSelectedHero.IsSelected = true;
        }

        public string TitleText { get; set; } = "Assign As Clan & Faction Leader";

        /// <summary>The game sets the colon and a space behind each of the names.</summary>
        public string AgeLabel { get; set; } = "Age: ";

        public string CultureLabel { get; set; } = "Culture: ";

        public string OccupationLabel { get; set; } = "Occupation: ";

        public string ButtonOkLabel { get; set; } = "Select As Main Character";

        public List<FakeHeir> HeirApparents { get; }

        /// <summary>The one the window shows. It follows the choice in the game's next frame (<see cref="Update"/>).</summary>
        public FakeHeir CurrentSelectedHero { get; private set; }

        /// <summary>Whom the game asked about, in order: "You will play on as Ira. Are you sure?"</summary>
        [OnlyInTheFake]
        public List<string> AskedAbout { get; } = new List<string>();

        /// <summary>The game's look at the buttons, once in every frame.</summary>
        public void Update()
        {
            foreach (FakeHeir heir in HeirApparents)
            {
                if (heir.IsSelected && heir != CurrentSelectedHero)
                {
                    CurrentSelectedHero.IsSelected = false;
                    CurrentSelectedHero = heir;
                }
            }
        }

        public void ExecuteSelectHeir() => AskedAbout.Add(CurrentSelectedHero.Name);
    }

    /// <summary>The namespace of the window's view models.</summary>
    internal static class HeirTypes
    {
        public const string Popup = "TaleWorlds.CampaignSystem.ViewModelCollection.Map.HeirSelectionPopup.";
    }

    /// <summary>One of the heirs (HeirSelectionPopupHeroVM, read from the game's code, v1.5.7).</summary>
    [StandsFor(HeirTypes.Popup + "HeirSelectionPopupHeroVM")]
    internal sealed class FakeHeir
    {
        public FakeHeir(string name, string relation, int age)
        {
            Name = name;
            RelationToMainHero = relation;
            Age = age;
        }

        public string Name { get; }

        /// <summary>What the heir is to the one who died: "Daughter of Derthert".</summary>
        public string RelationToMainHero { get; }

        public int Age { get; }

        public string Culture { get; set; } = "Vlandia";

        public string Occupation { get; set; } = "Lord";

        public List<FakeEncyclopediaTrait> Traits { get; } = new List<FakeEncyclopediaTrait>();

        public List<FakeAttributeWithSkills> Attributes { get; } = new List<FakeAttributeWithSkills>();

        public List<FakeEncyclopediaSkill> OtherSkills { get; } = new List<FakeEncyclopediaSkill>();

        /// <summary>The screen hides the other skills while this is down.</summary>
        public bool HasOtherSkills { get; set; }

        /// <summary>The button's mark. A click on one takes it off every other at once.</summary>
        public bool IsSelected { get; set; }
    }
}
