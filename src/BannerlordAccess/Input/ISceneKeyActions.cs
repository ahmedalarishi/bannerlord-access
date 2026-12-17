namespace BannerlordAccess.Input
{
    /// <summary>
    /// What the keys of a scene ask for (round 135, step 6 of the plan). The key table,
    /// SceneHotkeys, says which action of the catalog asks for what; the scene carries it
    /// out. So every rule of a key runs under the offline tests, and the scene only does
    /// what it is asked.
    /// </summary>
    internal interface ISceneKeyActions
    {
        /// <summary>The next target of the bracket list.</summary>
        void NextTarget();

        /// <summary>The target before.</summary>
        void PreviousTarget();

        /// <summary>The next category of the bracket list.</summary>
        void NextCategory();

        /// <summary>The category before.</summary>
        void PreviousCategory();

        /// <summary>Turn onto the walking path to the target.</summary>
        void TurnToPath();

        /// <summary>The path beacon on or off.</summary>
        void ToggleBeacon();

        /// <summary>Turn straight at the target.</summary>
        void TurnToTarget();

        /// <summary>The target and its directions again.</summary>
        void RepeatTarget();

        /// <summary>Track the target, or stop.</summary>
        void ToggleTracking();

        /// <summary>Choose the tracked target again.</summary>
        void SelectTracked();

        /// <summary>After a key of the bracket list: that list spoke last, so F acts on its target.</summary>
        void BracketListUsed();

        /// <summary>What is around the player, as sound: everything, or the enemies only.</summary>
        void Sweep(bool enemiesOnly);

        /// <summary>Pick up the nearest thing on the ground.</summary>
        void PickUp();

        /// <summary>What the player holds and carries.</summary>
        void ReadEquipment();

        /// <summary>Draw the next weapon carried.</summary>
        void WieldNextWeapon();

        /// <summary>The next thing within reach that the game's interact key can act on.</summary>
        void NextInteractable();

        /// <summary>The thing within reach before.</summary>
        void PreviousInteractable();

        /// <summary>The combat mode on or off, by hand.</summary>
        void ToggleCombatMode();

        /// <summary>The game's interact key: said where the game itself says nothing.</summary>
        void InteractKey();

        /// <summary>The game's keys for a weapon's other mode.</summary>
        void WeaponModeKey();

        /// <summary>The game's key to drop what is in hand.</summary>
        void DropKey();

        /// <summary>The game's keys to crouch and to walk.</summary>
        void StanceKey();

        /// <summary>The game's key for the camera's view.</summary>
        void ViewKey();

        /// <summary>The game's keys of the battle orders.</summary>
        void OrderKey();

        /// <summary>Turn and tilt the view by so much, and say the tilt where asked.</summary>
        void Look(float bearingDelta, float tiltDelta, bool sayPitch);

        /// <summary>The view level again.</summary>
        void LevelView();

        /// <summary>A key of an action while the player is down.</summary>
        void SayYouAreDown();
    }
}
