using System;
using System.Globalization;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Keeps the filter in front of the game's keys in its place (round 148, stage four of
    /// docs/INPUT-SYSTEM.md): puts it in while the modes are wanted, takes it out when they
    /// are not, and tells the modes whether a key can be kept from the game at all.
    ///
    /// Whether the filter is in place is judged by one thing: that the game asks it. With each
    /// reading of its keyboard the game begins a frame, and the claims count those. A filter
    /// that is not asked is as good as none, whatever the reason: another mod stands there, or
    /// a new version of the game asks elsewhere. Then the modes are not available, every key
    /// acts as it does without them, and the log names what stands there. The place is not
    /// fought for.
    ///
    /// A failure in here ends the filter and is logged; it never reaches the mod's own keys,
    /// which are read in the same frame after this.
    ///
    /// The log gets what the filter costs: how long one question takes without it and with it,
    /// and how many the game asks in a frame, outside a scene and in each scene.
    /// </summary>
    internal sealed class KeyFilterKeeper
    {
        /// <summary>How many of the mod's frames may pass without a frame of the game's reaching the filter before it counts as gone.</summary>
        internal const int SilentFramesUntilGone = 10;

        /// <summary>The log's line once the filter is in place. The check start looks for it.</summary>
        internal const string InPlaceLine = "The filter in front of the game's keys is in place.";

        /// <summary>How the log's lines about what the game asked begin. The check start prints them.</summary>
        internal const string AskedLine = "What the game asked of its keys,";

        private readonly IKeyboardFilter _filter;
        private readonly KeyClaims _claims;
        private readonly KeyModes _modes;
        private readonly LogService _log;

        /// <summary>The filter was put in and not taken out since.</summary>
        private bool _isIn;

        /// <summary>It failed. It is tried again only when the player switches the modes off and on.</summary>
        private bool _failed;

        private long _framesSeen;
        private int _silentFrames;

        /// <summary>What the claims' count is of now: the frames of a scene, or those outside one. Null while nothing is counted.</summary>
        private bool? _countsAScene;

        internal KeyFilterKeeper(IKeyboardFilter filter, KeyClaims claims, KeyModes modes, LogService log)
        {
            _filter = filter ?? throw new ArgumentNullException(nameof(filter));
            _claims = claims ?? throw new ArgumentNullException(nameof(claims));
            _modes = modes ?? throw new ArgumentNullException(nameof(modes));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>The player wants the modes. A change holds from the next frame on.</summary>
        internal bool IsWanted { get; set; }

        /// <summary>The mod's turn in a frame, before it reads its own keys.</summary>
        /// <param name="inScene">A scene of the game runs: the log counts its frames apart.</param>
        internal void Tick(bool inScene)
        {
            try
            {
                if (!IsWanted)
                {
                    _failed = false;
                    Leave(KeyModeUse.SwitchedOff);
                }
                else if (_failed || _claims.IsBroken)
                {
                    Leave(KeyModeUse.NotAvailable);
                }
                else if (!_isIn)
                {
                    PutIn();
                }
                else
                {
                    Watch(inScene);
                }
            }
            catch (Exception exception)
            {
                _failed = true;
                _log.Error("The filter in front of the game's keys could not be kept in its place. Every key acts as it does without it.", exception);
            }
        }

        /// <summary>The mod's end: the filter is taken out for good, and the last count written.</summary>
        internal void Close()
        {
            IsWanted = false;
            Tick(inScene: false);
        }

        private void PutIn()
        {
            _filter.PutIn(_claims);
            _isIn = true;
            _framesSeen = _claims.Frames;
            _silentFrames = 0;
        }

        private void Watch(bool inScene)
        {
            if (_claims.Frames == _framesSeen)
            {
                _silentFrames++;
                if (_silentFrames == SilentFramesUntilGone)
                {
                    EndTheCount();
                    _modes.Use = KeyModeUse.NotAvailable;
                    _log.WarnOnce("The game does not ask the filter in front of its keys: every key acts as it does without it. "
                        + $"What stands there now: {_filter.StandingThere}.");
                }

                return;
            }

            _framesSeen = _claims.Frames;
            _silentFrames = 0;
            if (_modes.Use != KeyModeUse.InUse)
            {
                (double without, double with) = _filter.TimeOfAQuestion();
                _modes.Use = KeyModeUse.InUse;
                _log.Info(string.Format(
                    CultureInfo.InvariantCulture,
                    InPlaceLine + " One question takes {0:0.000} microseconds without it and {1:0.000} with it.",
                    without,
                    with));
            }
            else if (_countsAScene != inScene)
            {
                // Also one frame after the filter was found in place, so that what the
                // measurement asked counts for nothing.
                EndTheCount();
                _countsAScene = inScene;
            }
        }

        private void Leave(KeyModeUse use)
        {
            _modes.Use = use;
            if (!_isIn)
            {
                return;
            }

            // First, so that a failure here is not met again in every frame.
            _isIn = false;
            EndTheCount();
            _filter.TakeOut();
        }

        /// <summary>The stretch that was counted is over: its line goes into the log, and the claims begin to count anew.</summary>
        private void EndTheCount()
        {
            KeyTally tally = _claims.TakeTally();
            if (_countsAScene != null && tally.Frames > 0)
            {
                string kept = tally.Kept.Count == 0 ? "none" : string.Join(", ", tally.Kept.Select(key => $"{UsKeyNames.Of(key.Key)} {key.Presses}"));
                _log.Info($"{AskedLine} {(_countsAScene == true ? "in a scene" : "outside a scene")}: "
                    + $"{Math.Round((double)tally.Questions / tally.Frames)} questions a frame, {tally.MostInAFrame} at most, "
                    + $"over {tally.Frames} frames. Kept from it: {kept}.");
            }

            _countsAScene = null;
        }
    }
}
