using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// The buttons of a movie that the game has loaded (round 159). Each is looked for among all
    /// the movie's widgets anew at every call, by the Id in its prefab. An Id that is not there,
    /// after an update of the game, warns once.
    /// </summary>
    internal sealed class MovieButtons : IMovieButtons
    {
        /// <summary>
        /// What a button does at a click of the mouse (ButtonWidget, read from the game's code,
        /// v1.5.7): its own handlers first, such as the title a story notice takes on with it, then
        /// the event its movie ties to the view model. A button that is off does nothing there.
        /// </summary>
        internal const string ItsOwnClick = "HandleClick";

        private readonly GauntletMovieIdentifier _movie;
        private readonly LogService _log;

        internal MovieButtons(GauntletMovieIdentifier movie, LogService log)
        {
            _movie = movie ?? throw new ArgumentNullException(nameof(movie));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public bool LeaveClickOn(string buttonId)
        {
            Widget? button = Find(buttonId);
            if (button == null)
            {
                return false;
            }

            if (!ClickRecord.Leave(button.EventManager, button, _log))
            {
                _log.WarnOnce($"The record of a click could not be left on '{buttonId}' in the movie '{_movie.MovieName}': the game may shut the popup that opens on it at once.");
                return false;
            }

            return true;
        }

        public bool? CanBeClicked(string buttonId)
        {
            Widget? button = Find(buttonId);
            if (button == null)
            {
                return null;
            }

            return ClickReach.Reaches(GatesFrom(button));
        }

        public bool Press(string buttonId)
        {
            if (CanBeClicked(buttonId) != true)
            {
                _log.Debug($"'{buttonId}' in the movie '{_movie.MovieName}' cannot be clicked now, and was not pressed.");
                return false;
            }

            _log.Info($"Pressing '{buttonId}' in the movie '{_movie.MovieName}', as a click does.");
            return ReflectionAccess.InvokeParameterlessMethod(Find(buttonId), ItsOwnClick, _log);
        }

        private Widget? Find(string buttonId)
        {
            Widget? button = _movie.Movie?.RootWidget?.FindChild(buttonId, includeAllChildren: true);
            if (button == null)
            {
                _log.WarnOnce($"The movie '{_movie.MovieName}' has no widget '{buttonId}': the mod can neither press it nor leave a click on it.");
            }

            return button;
        }

        private static IEnumerable<ClickGate> GatesFrom(Widget widget)
        {
            for (Widget? gate = widget; gate != null; gate = gate.ParentWidget)
            {
                yield return new ClickGate(gate.IsEnabled, gate.IsVisible, !gate.DoNotAcceptEvents, !gate.DoNotPassEventsToChildren);
            }
        }
    }
}
