using System;
using System.Collections.Generic;
using Survive.Enemies;
using Survive.Heroes;
using Survive.Shelter;
using UnityEngine;

namespace Survive.Waves
{
    [DisallowMultipleComponent]
    public sealed class FirstWaveCombat : MonoBehaviour
    {
        [SerializeField] private BarricadeHealth _barricade;
        [SerializeField] private ZombieMovement _zombieTemplate;
        [SerializeField] private Transform _defenderAimPivot;
        [SerializeField] private Hero02Presentation _defenderPresentation;
        [SerializeField] private Transform _floor2DefenderAimPivot;
        [SerializeField] private Hero02Presentation _floor2DefenderPresentation;
        [SerializeField] private Transform _weaponMuzzle;
        [SerializeField] private SpriteRenderer _muzzleFlash;
        [SerializeField] private Sprite[] _muzzleFlashFrames = Array.Empty<Sprite>();
        [SerializeField, Min(0.01f)] private float _muzzleFlashDuration = 0.08f;
        [SerializeField] private Vector2 _enemyAimOffset = new Vector2(0.025f, 0.62f);
        [SerializeField] private Vector2 _enemyVisualAimOffset;
        [SerializeField] private bool _defenderEnabled = true;
        [SerializeField, Min(0.01f)] private float _defenderRange = 6f;
        [SerializeField, Min(0.01f)] private float _defenderAttackInterval = 0.45f;
        [SerializeField, Min(1)] private int _defenderDamage = 10;
        [SerializeField] private float _spawnX = 8.3f;
        [SerializeField, Min(1)] private int _enemyCount = 5;
        [SerializeField, Min(1)] private int _waveTwoEnemyCount = 6;
        [SerializeField, Min(0.01f)] private float _spawnInterval = 1.4f;
        [SerializeField, Min(1)] private int _enemyHealth = 40;
        [SerializeField, Min(0)] private int _enemyKillCoins = 20;
        [SerializeField, Min(0.01f)] private float _enemyAttackInterval = 0.9f;
        [SerializeField, Min(1)] private int _enemyDamage = 8;

        private readonly List<Enemy> _enemies = new List<Enemy>();
        private readonly List<GameObject> _dyingClones = new List<GameObject>();
        private StarterDefenderAttack _defenderAttack;
        private StarterDefenderAttack _floor2DefenderAttack;
        private Quaternion _idleAimRotation;
        private Quaternion _floor2IdleAimRotation;
        private bool _floor2DefenderAssigned;
        private bool _running;
        private int? _attemptEnemyCount;
        private int _spawned;
        private float _spawnCooldown;
        private float _muzzleFlashRemaining;

        public BarricadeHealth Barricade => _barricade;
        public bool SpawningFinished => _spawned >= (_attemptEnemyCount ?? _enemyCount);
        public int LivingEnemyCount => _enemies.Count;

        public event Action<int> EnemyKilled;

        public void SetFloor2DefenderAssigned(bool assigned)
        {
            _floor2DefenderAssigned = assigned;
            if (_floor2DefenderPresentation != null)
            {
                _floor2DefenderPresentation.gameObject.SetActive(assigned);
            }
            else if (_floor2DefenderAimPivot != null)
            {
                _floor2DefenderAimPivot.gameObject.SetActive(assigned);
            }
        }

        public void Begin()
        {
            BeginWave(1);
        }

        public void BeginWave(int waveNumber)
        {
            if (_running)
            {
                return;
            }

            foreach (GameObject clone in _dyingClones)
            {
                if (clone != null)
                {
                    Despawn(clone);
                }
            }
            _dyingClones.Clear();
            _defenderPresentation?.ResetPose();
            if (_floor2DefenderAssigned && _floor2DefenderPresentation != null &&
                _floor2DefenderPresentation.gameObject.activeInHierarchy)
            {
                _floor2DefenderPresentation.ResetPose();
            }
            ClearMuzzleFlash();
            _defenderAttack = new StarterDefenderAttack(_defenderAttackInterval, _defenderDamage);
            if (_floor2DefenderAimPivot != null)
            {
                _floor2DefenderAttack = new StarterDefenderAttack(_defenderAttackInterval, _defenderDamage);
                _floor2IdleAimRotation = _floor2DefenderAimPivot.localRotation;
            }
            _idleAimRotation = _defenderAimPivot.localRotation;
            _attemptEnemyCount = waveNumber <= 1 ? _enemyCount : _waveTwoEnemyCount;
            _spawned = 0;
            _spawnCooldown = 0f;
            _barricade.RestoreFullHealth();
            _running = true;
        }

        public void Stop()
        {
            if (!_running)
            {
                return;
            }

            _running = false;
            SetAim(null, _defenderAimPivot, _defenderPresentation, _idleAimRotation);
            if (_floor2DefenderAimPivot != null)
            {
                SetAim(null, _floor2DefenderAimPivot, _floor2DefenderPresentation, _floor2IdleAimRotation);
            }
            foreach (Enemy enemy in _enemies)
            {
                Despawn(enemy.Movement.gameObject);
            }
            _enemies.Clear();
        }

        private void Despawn(GameObject clone)
        {
            // Destroy is deferred, so hide the clone before another attempt can begin.
            clone.SetActive(false);
            Destroy(clone);
        }

        private void LateUpdate()
        {
            float elapsed = Time.deltaTime;
            UpdateMuzzleFlash(elapsed);

            if (!_running || _barricade.IsDestroyed)
            {
                return;
            }

            _spawnCooldown -= elapsed;
            if (!SpawningFinished && _spawnCooldown <= 0f)
            {
                Spawn();
                _spawnCooldown += _spawnInterval;
            }

            StarterDefenderAttack attack = _defenderAttack;
            TickDefender(elapsed, attack, _defenderAimPivot, _defenderPresentation,
                _idleAimRotation, _defenderEnabled, true);
            if (!_running || attack != _defenderAttack)
            {
                return;
            }

            if (_floor2DefenderAssigned && _floor2DefenderAimPivot != null)
            {
                TickDefender(elapsed, _floor2DefenderAttack, _floor2DefenderAimPivot,
                    _floor2DefenderPresentation, _floor2IdleAimRotation, true, false);
                if (!_running || attack != _defenderAttack)
                {
                    return;
                }
            }

            TickEnemies(elapsed, attack);
        }

        private void TickDefender(float elapsed, StarterDefenderAttack attack, Transform aimPivot,
            Hero02Presentation presentation, Quaternion idleRotation, bool enabled, bool showMuzzleFlash)
        {
            Enemy target = enabled ? FindClosestEnemy(aimPivot) : null;
            SetAim(target, aimPivot, presentation, idleRotation);
            int previousHealth = target?.Health ?? 0;
            attack.Tick(elapsed, target?.ApplyDamage);
            if (target != null && target.Health < previousHealth)
            {
                presentation?.PlayShot();
                if (showMuzzleFlash)
                {
                    ShowMuzzleFlash();
                }
            }
            if (target != null && target.Health <= 0 && _enemies.Remove(target))
            {
                ShowEnemyDeath(target);
                if (SpawningFinished && _enemies.Count == 0)
                {
                    Stop();
                }
                else
                {
                    SetAim(FindClosestEnemy(aimPivot), aimPivot, presentation, idleRotation);
                }
                EnemyKilled?.Invoke(target.KillCoins);
            }
        }

        private void TickEnemies(float elapsed, StarterDefenderAttack attemptAttack)
        {
            foreach (Enemy enemy in _enemies)
            {
                if (!enemy.Movement.HasArrived)
                {
                    continue;
                }

                enemy.AttackCooldown -= elapsed;
                if (enemy.AttackCooldown <= 0f)
                {
                    enemy.Presentation?.PlayStrike();
                    _barricade.TakeDamage(_enemyDamage);
                    if (!_running || attemptAttack != _defenderAttack)
                    {
                        return;
                    }
                    if (_barricade.IsDestroyed)
                    {
                        Stop();
                        return;
                    }
                    enemy.AttackCooldown += _enemyAttackInterval;
                }
            }
        }

        private void ShowMuzzleFlash()
        {
            if (_muzzleFlash == null || _weaponMuzzle == null)
            {
                return;
            }

            _muzzleFlash.transform.SetPositionAndRotation(_weaponMuzzle.position, _weaponMuzzle.rotation);
            if (_muzzleFlashFrames.Length > 0)
            {
                _muzzleFlash.sprite = _muzzleFlashFrames[0];
            }
            _muzzleFlash.enabled = true;
            _muzzleFlashRemaining = _muzzleFlashDuration;
        }

        private void UpdateMuzzleFlash(float elapsed)
        {
            if (_muzzleFlashRemaining <= 0f)
            {
                return;
            }

            _muzzleFlashRemaining -= elapsed;
            if (_muzzleFlashRemaining <= 0f)
            {
                ClearMuzzleFlash();
            }
            else if (_muzzleFlashFrames.Length > 1 && _muzzleFlash != null)
            {
                float progress = 1f - _muzzleFlashRemaining / _muzzleFlashDuration;
                int frame = Mathf.Min((int)(progress * _muzzleFlashFrames.Length), _muzzleFlashFrames.Length - 1);
                if (_muzzleFlash.sprite != _muzzleFlashFrames[frame])
                {
                    _muzzleFlash.sprite = _muzzleFlashFrames[frame];
                }
            }
        }

        private void ClearMuzzleFlash()
        {
            _muzzleFlashRemaining = 0f;
            if (_muzzleFlash != null)
            {
                _muzzleFlash.enabled = false;
            }
        }

        private void ShowEnemyDeath(Enemy enemy)
        {
            GameObject clone = enemy.Movement.gameObject;
            if (enemy.Presentation == null)
            {
                Despawn(clone);
                return;
            }

            enemy.Movement.enabled = false;
            enemy.Presentation.PlayDeath();
            _dyingClones.Add(clone);
            Destroy(clone, enemy.Presentation.DeathDuration);
        }

        private void Spawn()
        {
            Transform stopPoint = _zombieTemplate.transform;
            Vector3 position = stopPoint.position;
            position.x = _spawnX;
            ZombieMovement movement = Instantiate(_zombieTemplate, position, stopPoint.rotation, transform);
            movement.SetStopPoint(stopPoint);
            movement.gameObject.SetActive(true);
            _enemies.Add(new Enemy(movement, _enemyHealth, _enemyKillCoins));
            _spawned++;
        }

        private Enemy FindClosestEnemy(Transform aimPivot)
        {
            if (!aimPivot.gameObject.activeInHierarchy)
            {
                return null;
            }

            Enemy closest = null;
            float closestDistanceSquared = _defenderRange * _defenderRange;
            foreach (Enemy enemy in _enemies)
            {
                Vector2 aimPoint = enemy.Movement.transform.TransformPoint(_enemyAimOffset);
                float distanceSquared = (aimPoint - (Vector2)aimPivot.position).sqrMagnitude;
                if (distanceSquared <= closestDistanceSquared)
                {
                    closestDistanceSquared = distanceSquared;
                    closest = enemy;
                }
            }

            return closest;
        }

        private void SetAim(Enemy target, Transform aimPivot, Hero02Presentation presentation,
            Quaternion idleRotation)
        {
            presentation?.SetAiming(target != null);
            if (target == null)
            {
                aimPivot.localRotation = idleRotation;
                if (presentation != null)
                {
                    presentation.AimPivot.localRotation = Quaternion.identity;
                }
                return;
            }

            PointTowards(aimPivot, target.Movement.transform.TransformPoint(_enemyAimOffset));
            if (presentation != null)
            {
                // The raised post and mounted weapon change the visible ray without moving the combat range origin.
                PointTowards(presentation.AimPivot,
                    target.Movement.transform.TransformPoint(_enemyVisualAimOffset));
            }
        }

        private static void PointTowards(Transform pivot, Vector2 targetPoint)
        {
            Vector2 direction = targetPoint - (Vector2)pivot.position;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            pivot.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private sealed class Enemy
        {
            public readonly ZombieMovement Movement;
            public readonly WalkerPresentation Presentation;
            public readonly Action<int> ApplyDamage;
            public int KillCoins { get; }
            public int Health { get; private set; }
            public float AttackCooldown;

            public Enemy(ZombieMovement movement, int health, int killCoins)
            {
                Movement = movement;
                Presentation = movement.GetComponent<WalkerPresentation>();
                Health = health;
                KillCoins = killCoins;
                ApplyDamage = TakeDamage;
            }

            private void TakeDamage(int amount)
            {
                Health -= amount;
            }
        }
    }
}
