using System.Collections.Generic;
using System.Globalization;
using BannerlordAccess.Input;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>Writes down what the keys of a scene asked for, in order: a name each, with the numbers of a look.</summary>
    internal sealed class FakeSceneKeyActions : ISceneKeyActions
    {
        public List<string> Done { get; } = new List<string>();

        public void NextTarget() => Done.Add(nameof(NextTarget));

        public void PreviousTarget() => Done.Add(nameof(PreviousTarget));

        public void NextCategory() => Done.Add(nameof(NextCategory));

        public void PreviousCategory() => Done.Add(nameof(PreviousCategory));

        public void TurnToPath() => Done.Add(nameof(TurnToPath));

        public void ToggleBeacon() => Done.Add(nameof(ToggleBeacon));

        public void TurnToTarget() => Done.Add(nameof(TurnToTarget));

        public void RepeatTarget() => Done.Add(nameof(RepeatTarget));

        public void ToggleTracking() => Done.Add(nameof(ToggleTracking));

        public void SelectTracked() => Done.Add(nameof(SelectTracked));

        public void BracketListUsed() => Done.Add(nameof(BracketListUsed));

        public void Sweep(bool enemiesOnly) => Done.Add(enemiesOnly ? "Sweep enemies" : "Sweep everything");

        public void PickUp() => Done.Add(nameof(PickUp));

        public void ReadEquipment() => Done.Add(nameof(ReadEquipment));

        public void WieldNextWeapon() => Done.Add(nameof(WieldNextWeapon));

        public void NextInteractable() => Done.Add(nameof(NextInteractable));

        public void PreviousInteractable() => Done.Add(nameof(PreviousInteractable));

        public void ToggleCombatMode() => Done.Add(nameof(ToggleCombatMode));

        public void InteractKey() => Done.Add(nameof(InteractKey));

        public void WeaponModeKey() => Done.Add(nameof(WeaponModeKey));

        public void DropKey() => Done.Add(nameof(DropKey));

        public void StanceKey() => Done.Add(nameof(StanceKey));

        public void ViewKey() => Done.Add(nameof(ViewKey));

        public void OrderKey() => Done.Add(nameof(OrderKey));

        public void Look(float bearingDelta, float tiltDelta, bool sayPitch)
            => Done.Add(string.Format(CultureInfo.InvariantCulture, "Look({0:F4}, {1:F4}, {2})", bearingDelta, tiltDelta, sayPitch));

        public void LevelView() => Done.Add(nameof(LevelView));

        public void SayYouAreDown() => Done.Add(nameof(SayYouAreDown));
    }
}
