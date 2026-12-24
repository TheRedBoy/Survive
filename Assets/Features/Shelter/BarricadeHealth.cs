using System;
using UnityEngine;

namespace Survive.Shelter
{
    [DisallowMultipleComponent]
    public sealed class BarricadeHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] private int _maxHealth = 100;
        private int _barbedWireHealthBonus;
        private int? _currentHealth;

        public event Action Destroyed;

        public int MaxHealth => (int)Math.Min(int.MaxValue, (long)Mathf.Max(1, _maxHealth) + _barbedWireHealthBonus);
        public int CurrentHealth => _currentHealth ?? MaxHealth;
        public bool IsDestroyed => CurrentHealth == 0;
        public bool CanRepair => !IsDestroyed && CurrentHealth < MaxHealth;

        public void SetBarbedWireHealthBonus(int bonus)
        {
            bonus = Mathf.Max(0, bonus);
            if (_barbedWireHealthBonus == bonus)
            {
                return;
            }

            int currentHealth = CurrentHealth;
            _barbedWireHealthBonus = bonus;
            _currentHealth = Mathf.Min(currentHealth, MaxHealth);
        }

        public bool TryRepair(int amount)
        {
            if (amount <= 0 || !CanRepair)
            {
                return false;
            }

            int currentHealth = CurrentHealth;
            _currentHealth = currentHealth + Mathf.Min(amount, MaxHealth - currentHealth);
            return true;
        }

        public void RestoreFullHealth()
        {
            _currentHealth = null;
        }

        public void TakeDamage(int amount)
        {
            int currentHealth = CurrentHealth;
            if (amount <= 0 || currentHealth == 0)
            {
                return;
            }

            _currentHealth = Mathf.Max(0, currentHealth - amount);
            if (IsDestroyed)
            {
                Destroyed?.Invoke();
            }
        }
    }
}
