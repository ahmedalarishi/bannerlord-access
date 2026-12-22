namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// What the mod's parts ask of the game besides its screens and keys (round 132): an
    /// interface sound of the game's, the encyclopedia's search box and its links, the game's menu
    /// over the map, the order panel of the running scene and the edge of its area, and a text of
    /// the game's by its id.
    /// The game's side does each through the game's own calls; the tests record them.
    /// </summary>
    public interface IGameActions
    {
        /// <summary>The click of the game's buttons, for an activation that no mouse made.</summary>
        void PlayClick();

        /// <summary>One of the game's interface sounds, by its event path.</summary>
        void PlaySound(string eventPath);

        /// <summary>Gives the encyclopedia's own search box the keyboard; false where it cannot.</summary>
        bool FocusSearchField();

        /// <summary>Takes the keyboard back from the encyclopedia's search box.</summary>
        void ReleaseSearchField();

        /// <summary>Opens an encyclopedia page through the game's own jump: the refusal to speak, or null once it opened.</summary>
        string? OpenEncyclopediaLink(string link);

        /// <summary>Opens the game's menu over the map and what lies on it, as Escape does there; false where it did not.</summary>
        bool OpenTheMapsMenu();

        /// <summary>The order panel of the running scene, as the mod's behavior in it reads it; null outside a scene.</summary>
        OrderPanel? ReadOrderPanel();

        /// <summary>Where the player stands to the edge of the running scene's area; null where there is no player in a scene.</summary>
        AreaEdge? ReadAreaEdge();

        /// <summary>The current text of one of the game's texts by its id; null where the game has none.</summary>
        string? FindText(string id);
    }
}
