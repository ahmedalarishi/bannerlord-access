using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// The sound check's key through the input seam: F11, anywhere, once per press.
    /// </summary>
    public class SoundCheckHotkeysTests
    {
        private readonly FakeInputSource _input = new FakeInputSource();
        private int _runs;

        private SoundCheckHotkeys Create() => KeyTables.SoundCheck(_input, () => _runs++);

        [Fact]
        public void A_key_that_stays_down_runs_it_once()
        {
            SoundCheckHotkeys keys = Create();
            _input.Press(Key.F11);
            keys.Tick();

            _input.Press();
            _input.Hold(Key.F11);
            keys.Tick();
            keys.Tick();

            Assert.Equal(1, _runs);
        }

        [Fact]
        public void Every_key_alone_with_Shift_with_Ctrl_and_with_both()
        {
            KeySweep.AssertEveryKey(
                // With Ctrl F11 is the options screen's key, and with Ctrl and Shift the hearing quiz's.
                // With Shift it belongs to nothing (round 120).
                new[] { "F11: runs the sound check; Shift: nothing; Ctrl: nothing; Ctrl+Shift: nothing" },
                (key, held) =>
                {
                    var check = new SoundCheckHotkeysTests();
                    SoundCheckHotkeys keys = check.Create();
                    check._input.Hold(held);
                    check._input.Press(key);
                    keys.Tick();
                    check._input.Press();
                    keys.Tick();
                    return check._runs == 1 ? "runs the sound check" : check._runs == 0 ? string.Empty : $"runs it {check._runs} times";
                });
        }
    }
}
