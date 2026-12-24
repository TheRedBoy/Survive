using System;

namespace Survive.Waves
{
    public enum WaveState
    {
        Ready,
        Active,
        Victory,
        Defeat
    }

    public sealed class WaveLifecycle
    {
        public WaveState State { get; private set; } = WaveState.Ready;

        public bool TryStart()
        {
            if (State != WaveState.Ready)
            {
                return false;
            }

            State = WaveState.Active;
            return true;
        }

        /// <summary>
        /// Returns true only for the call that resolves the active wave.
        /// </summary>
        public bool TryResolve(bool spawningFinished, int livingEnemyCount, bool barricadeDestroyed)
        {
            if (livingEnemyCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(livingEnemyCount));
            }

            if (State != WaveState.Active)
            {
                return false;
            }

            if (barricadeDestroyed)
            {
                State = WaveState.Defeat;
                return true;
            }

            if (spawningFinished && livingEnemyCount == 0)
            {
                State = WaveState.Victory;
                return true;
            }

            return false;
        }
    }
}
