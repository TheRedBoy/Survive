using System;
using System.IO;

namespace Survive.Waves
{
    // Always capture current progress at write time, including on retry.
    public sealed class ProgressWriter
    {
        private const float RetrySeconds = 2f;
        private readonly Action _save;
        private readonly float _checkpointSeconds;
        private float _nextWrite;

        public bool Pending { get; private set; }

        public bool Failed { get; private set; }
        public event Action<string> WriteFailed;

        public ProgressWriter(Action save, float checkpointSeconds = 3f)
        {
            if (!(checkpointSeconds > 0) || float.IsInfinity(checkpointSeconds))
                throw new ArgumentOutOfRangeException(nameof(checkpointSeconds));
            _checkpointSeconds = checkpointSeconds;
            _save = save ?? throw new ArgumentNullException(nameof(save));
        }

        public void MarkDirty(float now)
        {
            // Later kills must never postpone the first pending reward or a retry.
            if (Pending)
                return;
            Pending = true;
            _nextWrite = now + _checkpointSeconds;
        }

        public bool IsDue(float now) => Pending && now >= _nextWrite;

        public void SaveNow(float now)
        {
            try
            {
                _save();
                Pending = false;
                Failed = false;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                || exception is InvalidOperationException)
            {
                bool report = !Failed;
                Pending = true;
                Failed = true;
                _nextWrite = now + RetrySeconds;
                if (report)
                    WriteFailed?.Invoke(exception.Message);
            }
        }
    }
}
