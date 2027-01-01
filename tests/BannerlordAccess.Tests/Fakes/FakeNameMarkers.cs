using System.Collections.Generic;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The game's name markers (round 156): the list it keeps of what it names over people,
    /// doors and workshops when the player holds Alt, kept whether Alt is held or not.
    /// </summary>
    [StandsFor("SandBox.ViewModelCollection.Missions.NameMarker.MissionNameMarkerVM")]
    public sealed class FakeNameMarkersVM
    {
        public List<object?> Targets { get; } = new List<object?>();
    }

    /// <summary>A marker over a person: its target is the person.</summary>
    [StandsFor("SandBox.ViewModelCollection.Missions.NameMarker.Targets.MissionAgentMarkerTargetVM")]
    public sealed class FakeAgentMarkerVM
    {
        public FakeAgentMarkerVM(object target)
        {
            Target = target;
        }

        public object Target { get; }
    }

    /// <summary>A marker over a door that leads elsewhere: its target is the door.</summary>
    [StandsFor("SandBox.ViewModelCollection.Missions.NameMarker.Targets.MissionPassageUsePointNameMarkerTargetVM")]
    public sealed class FakePassageMarkerVM
    {
        public object Target { get; } = new object();
    }

    /// <summary>A marker over a workshop: its target is the workshop, which stands nowhere, so the marker keeps the place of its sign.</summary>
    [StandsFor("SandBox.ViewModelCollection.Missions.NameMarker.Targets.MissionWorkshopNameMarkerTargetVM")]
    public sealed class FakeWorkshopMarkerVM
    {
#pragma warning disable IDE0052 // read by its name through reflection, as the game's own is
        private readonly object _signPosition;
#pragma warning restore IDE0052

        public FakeWorkshopMarkerVM(object signPosition)
        {
            _signPosition = signPosition;
        }

        public object Target { get; } = new object();
    }

    /// <summary>A marker at a place and over nothing: the game's generic marker has no target at all.</summary>
    [StandsFor("SandBox.ViewModelCollection.Missions.NameMarker.Targets.MissionGenericMarkerTargetVM")]
    public sealed class FakeGenericMarkerVM
    {
#pragma warning disable IDE0052 // read by its name through reflection, as the game's own is
        private readonly object? _position;
#pragma warning restore IDE0052

        public FakeGenericMarkerVM(object? position = null)
        {
            _position = position;
        }

        public string Name { get; set; } = "A place";
    }
}
