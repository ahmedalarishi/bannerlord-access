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
        public void F11_runs_the_sound_check()
        {
            SoundCheckHotkeys keys = Create();

            _input.Press(Key.F11);
            keys.Tick();

            Assert.Equal(1, _runs);
        }

        [Fact]
        public void With_Control_held_F11_is_the_options_screens_key_and_not_the_sound_checks()
        {
            SoundCheckHotkeys keys = Create();
            _input.Hold(Key.LeftControl);

            _input.Press(Key.F11);
            keys.Tick();

            Assert.Equal(0, _runs);
        }

        [Theory]
        [InlineData(Key.LeftShift)]
        [InlineData(Key.RightShift)]
        public void With_Shift_held_F11_is_not_the_sound_checks(Key shift)
        {
            // Round 120: Shift plus F11 belongs to nothing since the hearing quiz moved to
            // Ctrl plus Shift plus F11; the sound check stays on F11 alone.
            SoundCheckHotkeys keys = Create();
            _input.Hold(shift);

            _input.Press(Key.F11);
            keys.Tick();

            Assert.Equal(0, _runs);
        }

        [Fact]
        public void With_Control_and_Shift_held_F11_is_the_hearing_quizs_key_and_not_the_sound_checks()
        {
            SoundCheckHotkeys keys = Create();
            _input.Hold(Key.LeftControl, Key.LeftShift);

            _input.Press(Key.F11);
            keys.Tick();

            Assert.Equal(0, _runs);
        }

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
        public void Other_keys_do_nothing()
        {
            SoundCheckHotkeys keys = Create();

            _input.Press(Key.F9, Key.Enter, Key.Space);
            keys.Tick();

            Assert.Equal(0, _runs);
        }

        [Fact]
        public void Every_key_alone_with_Shift_with_Ctrl_and_with_both()
        {
            KeySweep.AssertEveryKey(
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
