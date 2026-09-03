using System.Collections.Generic;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>Mirrors the shape of a game menu ViewModel (list property + item properties) with no game types.</summary>
    public sealed class FakeMenuViewModel
    {
        public List<FakeMenuOption> MenuOptions { get; } = new List<FakeMenuOption>();
    }

    public sealed class FakeMenuOption
    {
        public FakeMenuOption(string nameText)
        {
            NameText = nameText;
        }

        public string NameText { get; set; }

        public string SecondaryText { get; set; } = string.Empty;

        public bool IsDisabled { get; set; }

        public bool IsEnabled { get; set; } = true;

        public bool IsHidden { get; set; }

        public bool IsFavorite { get; set; }

        public int Activations { get; private set; }

        public void ExecuteAction()
        {
            Activations++;
        }
    }
}
