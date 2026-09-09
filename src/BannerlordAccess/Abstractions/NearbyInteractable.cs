namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// One thing the player could interact with right now — a person within talking
    /// distance, a seat or a door within reach — as the nearby-interactables ring
    /// lists it (round 87, user design). Focusable is the game object the F key acts
    /// on (an agent or a usable standing point) and Machine the usable machine that
    /// owns a standing point; both are plain objects here so the pure ring and its
    /// tests never see a game type.
    /// </summary>
    public sealed class NearbyInteractable
    {
        public NearbyInteractable(string id, string name, float meters, object? focusable = null, object? machine = null)
        {
            Id = id;
            Name = name;
            Meters = meters;
            Focusable = focusable;
            Machine = machine;
        }

        public string Id { get; }

        public string Name { get; }

        public float Meters { get; }

        public object? Focusable { get; }

        public object? Machine { get; }
    }
}
