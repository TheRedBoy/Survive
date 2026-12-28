using System;
using System.IO;

namespace Survive.Waves
{
    // Always capture current progress at write time, including on retry.
    public sealed class ProgressWriter
    {
        private const float RetrySeconds = 2f;
        private readonly Action _save;
        private float _nextWrite;

        public bool Failed { get; private set; }
        public event Action<string> WriteFailed;

        public ProgressWriter(Action save)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
        }

        public bool IsDue(float now) => Failed && now >= _nextWrite;

        public void SaveNow(float now)
        {
            try
            {
                _save();
                Failed = false;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                || exception is InvalidOperationException)
            {
                bool report = !Failed;
                Failed = true;
                _nextWrite = now + RetrySeconds;
                if (report)
                    WriteFailed?.Invoke(exception.Message);
            }
        }
    }
}
