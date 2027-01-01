using UnityEngine;

namespace Survive.Heroes
{
    public interface IShotCycle
    {
        float ShotCycleRemaining { get; }
    }

    public interface IDefenderPresentation
    {
        Transform AimPivot { get; }
        Transform Muzzle { get; }
        void SetActive(bool active);
        void ResetPose();
        void Aim(Vector2 worldTarget);
        void PlayShot();
        void PlayPump();
        void ReturnToIdle();
    }
}
