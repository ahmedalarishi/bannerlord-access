using System.Collections.Generic;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>Mirrors CharacterCreationCultureStageVM's narration-relevant shape.</summary>
    public sealed class FakeCultureStage
    {
        public string Title { get; set; } = "Culture";

        public string Description { get; set; } = "Choose your character's culture:";

        public int CurrentStageIndex { get; set; }

        public int TotalStageCount { get; set; } = 10;

        public List<FakeCulture> Cultures { get; } = new List<FakeCulture>();
    }

    /// <summary>Mirrors CharacterCreationCultureVM: NameText, IsSelected, DescriptionText, ExecuteSelectCulture.</summary>
    public sealed class FakeCulture
    {
        public FakeCulture(string name, string description)
        {
            NameText = name;
            DescriptionText = description;
        }

        public string NameText { get; set; }

        public string DescriptionText { get; set; }

        public string EffectText { get; set; } = string.Empty;

        public bool IsSelected { get; set; }

        public void ExecuteSelectCulture()
        {
            IsSelected = true;
        }
    }
}
