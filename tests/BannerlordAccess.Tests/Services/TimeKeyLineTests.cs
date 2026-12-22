using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The log's line for a time key in a menu that waits (round 158). In a siege time stood
    /// still after an event, and the log did not say what a key did there. The line names each
    /// thing that can keep the key from working: the lock, the wait, the game's state, and the
    /// layer that has the keyboard.
    /// </summary>
    public class TimeKeyLineTests
    {
        private const string Siege = "menu_siege_strategies";

        [Fact]
        public void WhatStayedAsItWas_IsSaidOnce_AndTheTimeModeBeforeAndAfter()
        {
            Assert.Equal(
                "Time key Space (MapTimeTogglePause) in menu 'menu_siege_strategies': mode Stop -> UnstoppablePlay, time locked: no, waiting: yes, game state off: no, keyboard with SceneLayer.",
                TimeKeyLine.Of(
                    "Space", "MapTimeTogglePause",
                    new WaitMenuState(Siege, isWaiting: true, "Stop"), new WaitMenuState(Siege, isWaiting: true, "UnstoppablePlay"), "SceneLayer"));
        }

        /// <summary>A key that changed nothing: the mode on both sides says so.</summary>
        [Fact]
        public void EachThingThatCanStandInTheWay_IsNamed()
        {
            var stuck = new WaitMenuState(Siege, isWaiting: false, "Stop", isTimeLocked: true, isGameStateOff: true);

            Assert.Equal(
                "Time key 2 (MapTimeNormal) in menu 'menu_siege_strategies': mode Stop -> Stop, time locked: yes, waiting: no, game state off: yes, keyboard with MapEscapeMenu.",
                TimeKeyLine.Of("2", "MapTimeNormal", stuck, stuck, "MapEscapeMenu"));
        }

        [Fact]
        public void WhatChangedWithThePress_IsSaidWithBoth_AndSoIsAnotherMenu()
        {
            Assert.Equal(
                "Time key Space (MapTimeTogglePause) in menu 'menu_siege_strategies': mode Stop -> UnstoppableFastForward in menu 'army_wait', "
                + "time locked: yes -> no, waiting: no -> yes, game state off: yes -> no, keyboard with SceneLayer.",
                TimeKeyLine.Of(
                    "Space", "MapTimeTogglePause",
                    new WaitMenuState(Siege, isWaiting: false, "Stop", isTimeLocked: true, isGameStateOff: true),
                    new WaitMenuState("army_wait", isWaiting: true, "UnstoppableFastForward"),
                    "SceneLayer"));
        }

        /// <summary>Space on a row is the row's, and the filter keeps it from the game (the owner's choice): the line says why time did not move.</summary>
        [Fact]
        public void AKeyThatWasKeptForTheRow_IsSaidSo()
        {
            var still = new WaitMenuState(Siege, isWaiting: true, "Stop");

            Assert.Equal(
                "Time key Space (MapTimeTogglePause) in menu 'menu_siege_strategies', kept from the game for the row in focus: "
                + "mode Stop -> Stop, time locked: no, waiting: yes, game state off: no, keyboard with SceneLayer.",
                TimeKeyLine.Of("Space", "MapTimeTogglePause", still, still, "SceneLayer", isKeptForTheRow: true));
        }

        [Fact]
        public void AWaitThatIsOver_IsSaidSo_WithWhatWasBefore()
        {
            Assert.Equal(
                "Time key Space (MapTimeTogglePause) in menu 'menu_siege_strategies': mode Stop, and then no menu that waits, time locked: no, waiting: yes, game state off: no, keyboard with SceneLayer.",
                TimeKeyLine.Of("Space", "MapTimeTogglePause", new WaitMenuState(Siege, isWaiting: true, "Stop"), null, "SceneLayer"));
        }
    }
}
