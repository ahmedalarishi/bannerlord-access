using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>What the mod asks of the game besides its screens and keys, recorded; the game's texts are set by the tests.</summary>
    public sealed class FakeGameActions : IGameActions
    {
        /// <summary>The game's texts by their ids.</summary>
        public readonly Dictionary<string, string> Texts = new Dictionary<string, string>();

        /// <summary>Every interface sound asked for, the click as "click".</summary>
        public readonly List<string> Sounds = new List<string>();

        /// <summary>Every encyclopedia link asked to open.</summary>
        public readonly List<string> Links = new List<string>();

        /// <summary>How often the game's menu was asked to open over the map.</summary>
        public int MenusOpened { get; private set; }

        /// <summary>The order panel of the scene; null outside one.</summary>
        public OrderPanel? OrderPanel { get; set; }

        /// <summary>Where the player stands to the edge of the scene's area; null where there is no player in one.</summary>
        public AreaEdge? AreaEdge { get; set; }

        public bool SearchFieldFocused { get; private set; }

        public void PlayClick() => Sounds.Add("click");

        public void PlaySound(string eventPath) => Sounds.Add(eventPath);

        public bool FocusSearchField()
        {
            SearchFieldFocused = true;
            return true;
        }

        public void ReleaseSearchField() => SearchFieldFocused = false;

        public string? OpenEncyclopediaLink(string link)
        {
            Links.Add(link);
            return null;
        }

        public bool OpenTheMapsMenu()
        {
            MenusOpened++;
            return true;
        }

        public OrderPanel? ReadOrderPanel() => OrderPanel;

        public AreaEdge? ReadAreaEdge() => AreaEdge;

        public string? FindText(string id) => Texts.TryGetValue(id, out string? text) ? text : null;
    }
}
