// These fakes have the short type names and the member names of the game's option view
// models, because OptionItemReader dispatches on the short type name and reads the members
// by name. Each stands for the game's type of its own name, so its name is held as well.
namespace BannerlordAccess.Tests.Fakes.GameOptions
{
    /// <summary>The game's namespace of its options, which these fakes stand for.</summary>
    internal static class GameOptionTypes
    {
        public const string Namespace = "TaleWorlds.MountAndBlade.ViewModelCollection.GameOptions.";
    }

    [StandsFor(GameOptionTypes.Namespace + nameof(BooleanOptionDataVM))]
    public class BooleanOptionDataVM
    {
        public string Name { get; set; } = string.Empty;

        public bool IsEnabled { get; set; } = true;

        public bool OptionValueAsBoolean { get; set; }
    }

    [StandsFor(GameOptionTypes.Namespace + nameof(NumericOptionDataVM))]
    public class NumericOptionDataVM
    {
        public string Name { get; set; } = string.Empty;

        public bool IsEnabled { get; set; } = true;

        public float OptionValue { get; set; }

        public float Min { get; set; }

        public float Max { get; set; }

        public bool IsDiscrete { get; set; }

        public int DiscreteIncrementInterval { get; set; } = 1;

        public string OptionValueAsString =>
            IsDiscrete ? ((int)OptionValue).ToString() : OptionValue.ToString("0.00");
    }

    [StandsFor(GameOptionTypes.Namespace + nameof(StringOptionDataVM))]
    public class StringOptionDataVM
    {
        public string Name { get; set; } = string.Empty;

        public bool IsEnabled { get; set; } = true;

        public FakeSelector Selector { get; set; } = new FakeSelector();
    }

    [StandsFor(GameOptionTypes.Namespace + nameof(ActionOptionDataVM))]
    public class ActionOptionDataVM
    {
        public string Name { get; set; } = string.Empty;

        public bool IsEnabled { get; set; } = true;

        public string ActionName { get; set; } = string.Empty;

        [OnlyInTheFake]
        public int Executions { get; private set; }

        private void ExecuteAction()
        {
            Executions++; // Private, like the real VM — reached via reflection only.
        }
    }
}
