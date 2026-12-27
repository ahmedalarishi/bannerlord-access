namespace BannerlordAccess.Services
{
    /// <summary>
    /// When the mod switches to first person by itself (round 110; the option
    /// StartInFirstPerson, on from the start).
    ///
    /// The game keeps which view is on in a static flag that starts false at every
    /// launch (Mission.CameraIsFirstPerson, decompiled v1.5.7), and it has no option for
    /// the start: its whole list of options was checked. A switch by the game's key
    /// holds until the game closes.
    ///
    /// So one switch per session is all it takes: at the start of the first scene, once
    /// the game would let the view be switched (its key does nothing during a battle's
    /// deployment and in cut scenes). After that the view is the player's. An option
    /// switched on in the middle of a scene takes hold at the start of the next one, as
    /// its name says: it is about how a scene starts.
    ///
    /// A scene that is there for one talk only is passed over (round 147): the game shows it in
    /// first person by itself and puts the old view back as the talk ends. Taken for the first
    /// scene it would use up the switch, and the scene after it would stay in third person.
    ///
    /// One of these lives as long as the game runs; each scene tells it when it begins.
    /// </summary>
    internal sealed class FirstPersonStart
    {
        private bool _switchedThisSession;
        private bool _decidedThisScene = true;

        /// <summary>True from a scene's beginning until its start is decided: only then is there anything to ask.</summary>
        public bool IsWaiting => !_decidedThisScene;

        /// <summary>A scene begins: its start is still to be decided.</summary>
        /// <param name="forOneTalk">The scene is there for one talk only (SceneKind): the game has decided its view.</param>
        public void BeginScene(bool forOneTalk = false)
        {
            _decidedThisScene = forOneTalk;
        }

        /// <summary>
        /// Asked every frame of a scene with the player in it. True exactly once in a
        /// session: at the first moment of a scene's start at which the view can be
        /// switched, with the option on.
        /// </summary>
        /// <param name="viewCanChange">Whether the game's own view key would act at this moment.</param>
        public bool ShouldSwitchNow(bool optionOn, bool viewCanChange)
        {
            if (_decidedThisScene || !viewCanChange)
            {
                return false;
            }

            _decidedThisScene = true;
            if (_switchedThisSession || !optionOn)
            {
                return false;
            }

            _switchedThisSession = true;
            return true;
        }
    }
}
