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
        [SerializeField] private Transform _floor2WeaponMuzzle;
        [SerializeField] private SpriteRenderer _floor2MuzzleFlash;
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
        private DefenderPost _ground;
        private DefenderPost _upstairs;
        private bool _running;
        private int? _attemptEnemyCount;
        private int _spawned;
        private float _spawnCooldown;

        public string GroundDefenderId => _ground?.DefenderId;
        public string UpstairsDefenderId => _upstairs?.DefenderId;

        public BarricadeHealth Barricade => _barricade;
        public bool SpawningFinished => _spawned >= (_attemptEnemyCount ?? _enemyCount);
        public int LivingEnemyCount => _enemies.Count;

        public event Action<int> EnemyKilled;

        public void ConfigurePosts(string groundDefenderId, string upstairsDefenderId)
        {
            if (_running)
                return;

            _ground ??= new DefenderPost(_defenderAimPivot, _defenderPresentation, _weaponMuzzle,
                _muzzleFlash, _muzzleFlashFrames, _muzzleFlashDuration);
            _upstairs ??= new DefenderPost(_floor2DefenderAimPivot, _floor2DefenderPresentation,
                _floor2WeaponMuzzle, _floor2MuzzleFlash, _muzzleFlashFrames, _muzzleFlashDuration);
            _ground.Assign(groundDefenderId);
            _upstairs.Assign(upstairsDefenderId);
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
            if (_ground == null)
                ConfigurePosts("starter", null);

            _ground.Begin(_defenderAttackInterval, _defenderDamage);
            _upstairs.Begin(_defenderAttackInterval, _defenderDamage);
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
            _ground.ResetAim();
            _upstairs.ResetAim();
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
            _ground?.UpdateFlash(elapsed);
            _upstairs?.UpdateFlash(elapsed);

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

            // A kill callback can stop combat and start another attempt in this same frame.
            StarterDefenderAttack attempt = _ground.Attack;
            TickDefender(elapsed, _ground, _defenderEnabled);
            if (!_running || attempt != _ground.Attack)
                return;

            TickDefender(elapsed, _upstairs, true);
            if (_running && attempt == _ground.Attack)
                TickEnemies(elapsed, attempt);
        }

        private void TickDefender(float elapsed, DefenderPost post, bool enabled)
        {
            if (!post.Occupied)
                return;

            Enemy target = enabled ? FindClosestEnemy(post.AimPivot) : null;
            post.Aim(target?.Movement.transform, _enemyAimOffset, _enemyVisualAimOffset);
            int previousHealth = target?.Health ?? 0;
            post.Attack.Tick(elapsed, target?.ApplyDamage);
            if (target != null && target.Health < previousHealth)
                post.PlayShot();

            if (target != null && target.Health <= 0 && _enemies.Remove(target))
            {
                ShowEnemyDeath(target);
                if (SpawningFinished && _enemies.Count == 0)
                {
                    Stop();
                }
                else
                {
                    post.Aim(FindClosestEnemy(post.AimPivot)?.Movement.transform,
                        _enemyAimOffset, _enemyVisualAimOffset);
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
                    if (!_running || attemptAttack != _ground.Attack)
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
