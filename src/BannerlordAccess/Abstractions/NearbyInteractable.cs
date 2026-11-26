using BannerlordAccess.Services;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// One thing the player could interact with right now — a person within talking
    /// distance, a seat or a door within reach — as the nearby-interactables ring
    /// lists it (round 87, user design). Focusable is the game object the F key acts
    /// on (an agent or a usable standing point) and Machine the usable machine that
    /// owns a standing point; both are plain objects here so the pure ring and its
    /// tests never see a game type. Status ("sitting") and Action — what F does, from
    /// the game's own prompt ("Talk", "Sit"), or why it cannot ("busy, come around to
    /// face them"; round 92) — read only while browsing; explanations use the bare
    /// Name (round 89).
    /// </summary>
    public sealed class NearbyInteractable
    {
        public NearbyInteractable(
            string id,
            string name,
            float meters,
            object? focusable = null,
            object? machine = null,
            string? status = null,
            string? action = null,
            bool isPerson = false,
            float? x = null,
            float? y = null,
            float? z = null)
        {
            Id = id;
            Name = name;
            Meters = meters;
            Focusable = focusable;
            Machine = machine;
            Status = string.IsNullOrWhiteSpace(status) ? null : status;
            Action = string.IsNullOrWhiteSpace(action) ? null : action;
            IsPerson = isPerson;
            X = x;
            Y = y;
            Z = z;
        }

        public string Id { get; }

        public string Name { get; }

        public float Meters { get; }

        public object? Focusable { get; }

        public object? Machine { get; }

        public string? Status { get; }

        public string? Action { get; }

        /// <summary>A person: the only kind of thing the game's F acts on while the player is seated (round 89).</summary>
        public bool IsPerson { get; }

        /// <summary>
        /// Where it stands, when known: a seat or a door is the same thing in the bracket
        /// list and in this one when it stands at the same place (round 94).
        /// </summary>
        public float? X { get; }

        public float? Y { get; }

        public float? Z { get; }

        /// <summary>The browsing line: "Game Host, sitting, Talk" — each part said once.</summary>
        public string DisplayName => FocusPromptComposer.JoinParts(new[] { Name, Status, Action }) ?? Name;
    }
}
