namespace BannerlordAccess.Input
{
    /// <summary>
    /// What the keys of a scene ask for (round 135, step 6 of the plan). The key table,
    /// SceneHotkeys, decides which key means what; the scene carries it out. So every rule
    /// of a key runs under the offline tests, and the scene only does what it is asked.
    /// </summary>
    internal interface ISceneKeyActions
    {
        /// <summary>Close bracket: the next target of the bracket list.</summary>
        void NextTarget();

        /// <summary>Open bracket: the target before.</summary>
        void PreviousTarget();

        /// <summary>Shift plus close bracket: the next category.</summary>
        void NextCategory();

        /// <summary>Shift plus open bracket: the category before.</summary>
        void PreviousCategory();

        /// <summary>M: turn onto the walking path to the target.</summary>
        void TurnToPath();

        /// <summary>Ctrl plus M: the path beacon on or off.</summary>
        void ToggleBeacon();

        /// <summary>Comma: turn straight at the target.</summary>
        void TurnToTarget();

        /// <summary>Period: the target and its directions again.</summary>
        void RepeatTarget();

        /// <summary>Equals: track the target, or stop.</summary>
        void ToggleTracking();

        /// <summary>Shift plus Equals: choose the tracked target again.</summary>
        void SelectTracked();

        /// <summary>After a key of the bracket list: that list spoke last, so F acts on its target.</summary>
        void BracketListUsed();

        /// <summary>Slash: what is around the player, as sound; with Shift, the enemies only.</summary>
        void Sweep(bool enemiesOnly);

        /// <summary>P: pick up the nearest thing on the ground.</summary>
        void PickUp();

        /// <summary>Q: what the player holds and carries.</summary>
        void ReadEquipment();

        /// <summary>B: draw the next weapon carried.</summary>
        void WieldNextWeapon();

        /// <summary>Apostrophe: the next thing within reach that F can act on.</summary>
        void NextInteractable();

        /// <summary>SemiColon: the thing within reach before.</summary>
        void PreviousInteractable();

        /// <summary>F, the game's interact key: said where the game itself says nothing.</summary>
        void InteractKey();

        /// <summary>X or U, the game's keys for a weapon's other mode.</summary>
        void WeaponModeKey();

        /// <summary>G, the game's key to drop what is in hand.</summary>
        void DropKey();

        /// <summary>Z or CapsLock, the game's keys to crouch and to walk.</summary>
        void StanceKey();

        /// <summary>R, the game's key for the camera's view.</summary>
        void ViewKey();

        /// <summary>F1 to F9, the game's keys of the battle orders.</summary>
        void OrderKey();

        /// <summary>The arrows: turn and tilt the view by so much, and say the tilt where asked.</summary>
        void Look(float bearingDelta, float tiltDelta, bool sayPitch);

        /// <summary>Ctrl plus an arrow: the view level again.</summary>
        void LevelView();

        /// <summary>A key of an action while the player is down.</summary>
        void SayYouAreDown();
    }
}
