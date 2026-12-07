using System;
using System.Collections.Generic;
using System.IO;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>A log file whose next lines take as long to write as the test says, and no time after that.</summary>
    public sealed class FakeSlowWriter : StringWriter
    {
        private readonly FakeCostClock _clock;
        private readonly Queue<double> _milliseconds = new Queue<double>();

        public FakeSlowWriter(FakeCostClock clock)
        {
            _clock = clock;
        }

        public readonly List<string> Lines = new List<string>();

        /// <summary>Runs inside the write, with the line.</summary>
        public Action<string>? WhileWriting;

        public void NextLinesTake(params double[] milliseconds)
        {
            foreach (double next in milliseconds)
            {
                _milliseconds.Enqueue(next);
            }
        }

        public override void WriteLine(string? value)
        {
            base.WriteLine(value); // Throws once the writer is closed, as a file does.
            Lines.Add(value ?? "");
            WhileWriting?.Invoke(value ?? "");
            _clock.Milliseconds += _milliseconds.Count > 0 ? _milliseconds.Dequeue() : 0;
        }
    }
}
