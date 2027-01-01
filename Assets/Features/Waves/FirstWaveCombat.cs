using System;
using System.Collections.Generic;
using Survive.Enemies;
using Survive.Domain;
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
        [SerializeField] private Sprite _healthBarSprite;
        private DefenderPost[] _posts = Array.Empty<DefenderPost>();
        private ShelterState _shelter;
        private ShelterDefinition _shelterDefinition;
        private ShelterPresentationCatalog _catalog;
        private float _initialFallbackAttackInterval;
        private int _initialFallbackDamage;
        private float _initialFallbackRange;
        private bool _hasInitialFallback;
        [SerializeField, Min(0)] private float _doorDistance = 5.1f;
        [SerializeField] private Transform[] _attackSlots = Array.Empty<Transform>();
        [SerializeField, Min(.01f)] private float _queueSpacing = .52f;
        [SerializeField] private Vector2 _bodySize = new Vector2(.42f, 1.03f);
        [SerializeField, Range(0, 1)] private float _aimHeight = .81f;
        [SerializeField, Range(0, 90)] private float _steepDegrees = 48f;
        [SerializeField, Min(1)] private float _steepInterval = 1.25f;
        [SerializeField] private Sprite[] _muzzleFlashFrames = Array.Empty<Sprite>();
        [SerializeField, Min(0.01f)] private float _muzzleFlashDuration = 0.08f;
        [SerializeField] private bool _defenderEnabled = true;
        [SerializeField, Min(0.01f)] private float _defenderRange = 6f;
        [SerializeField, Min(0.01f)] private float _defenderAttackInterval = 0.45f;
        [SerializeField, Min(1)] private int _defenderDamage = 10;
        [SerializeField] private float _spawnX = 8.3f;
        [SerializeField] private WaveCampaign _campaign;
#if UNITY_EDITOR
        // Existing scene fixtures tune a single group without modifying the shared campaign.
        [SerializeField, HideInInspector] private int _enemyCount;
        [SerializeField, HideInInspector] private int _waveTwoEnemyCount;
        [SerializeField, HideInInspector] private float _spawnInterval = -1f;
        [SerializeField, HideInInspector] private int _enemyHealth;
#endif
        [SerializeField, Min(0)] private int _enemyKillCoins = 20;
        [SerializeField, Min(0.01f)] private float _enemyAttackInterval = .85f;
        [SerializeField, Min(1)] private int _enemyDamage = 4;

        private readonly List<Enemy> _enemies = new List<Enemy>();
        private readonly List<GameObject> _dyingClones = new List<GameObject>();
        private readonly List<EnemyHurtbox> _boxes = new List<EnemyHurtbox>();
        private BarricadeQueue _queue;
        private int _attempt;
        private bool _running;
        private SpawnSchedule _schedule;
        private int _spawned;
        private double _waveElapsed;

        public IReadOnlyList<DefenderPost> Posts => _posts;
        public NightAbilities Abilities { get; set; }
        public IReadOnlyList<Transform> AttackSlots => _attackSlots;
        public Vector2 AimOffset => Vector2.up * (_bodySize.y * _aimHeight);
        public float Range => _defenderRange;
        public float PostRange(int floor) => (uint)floor < _posts.Length ? _posts[floor].Range(_defenderRange) : _defenderRange;
        public BarricadeHealth Barricade => _barricade;
        public WaveCampaign Campaign => _campaign;
        public bool ContinueAfterClear { get; set; }
        public bool SpawningFinished => _schedule != null && _spawned >= _schedule.Total;
        public int LivingEnemyCount => _enemies.Count;

        public event Action<int> EnemyKilled;

        private void Awake()
        {
            _initialFallbackAttackInterval = _defenderAttackInterval;
            _initialFallbackDamage = _defenderDamage;
            _initialFallbackRange = _defenderRange;
            _hasInitialFallback = true;
        }

        public bool CanSelect(int floor) => _running && (uint)floor < _posts.Length
            && _posts[floor].Occupied && !_posts[floor].InTransit;

        public bool CanMove(int from, int to) => CanSelect(from) && (uint)to < _posts.Length &&
            TacticalDefender.CanMove(_posts[from].Fighter, _posts[to].Fighter, to - from,
                _shelter?.GetSlot(_posts[to].SlotId)?.CanAssignDefender == true);

        public bool TryMove(int from, int to) =>
            CanMove(from, to) && _posts[from].MoveTo(_posts[to], to - from, true);

        public Vector2 EnemyAim(int index) => (Vector2)_enemies[index].Movement.transform.position + AimOffset;

        public int EnemyAt(Vector2 world)
        {
            int best = -1;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < _enemies.Count; i++)
            {
                var center = (Vector2)_enemies[i].Movement.transform.position + Vector2.up * (_bodySize.y * .5f);
                Vector2 delta = world - center;
                if (Mathf.Abs(delta.x) > _bodySize.x * .8f || Mathf.Abs(delta.y) > _bodySize.y * .6f ||
                    delta.sqrMagnitude >= nearest) continue;
                nearest = delta.sqrMagnitude;
                best = i;
            }
            return best;
        }

        public bool TryLock(int floor, int enemyIndex)
        {
            if (!CanSelect(floor) || (uint)enemyIndex >= _enemies.Count) return false;
            RefreshHurtboxes();
            var post = _posts[floor];
            return post.Fighter.TryLock(post.ShotOrigin.x, post.ShotOrigin.y, post.Range(_defenderRange), _boxes[enemyIndex]);
        }

        public bool ClearLock(int floor)
        {
            if (!CanSelect(floor)) return false;
            _posts[floor].Fighter.ClearLock();
            return true;
        }

        public bool TrySightline(int floor, out Vector2 origin, out Vector2 aim, out ShotHit hit, out bool blocked)
        {
            aim = origin = default;
            hit = default;
            blocked = false;
            if (!CanSelect(floor)) return false;
            RefreshHurtboxes();
            var post = _posts[floor];
            origin = post.ShotOrigin;
            int index = ResolveShot(post, out aim, out hit);
            blocked = index >= 0 && hit.HitReceiver != index;
            return index >= 0;
        }

        public void ConfigurePosts(ShelterState shelter, ShelterPresentationCatalog catalog, RoomSlotView[] rooms)
        {
            if (_running) return;
            _shelter = shelter;
            _catalog = catalog;
            _shelterDefinition = catalog?.Shelter;
            if (_posts.Length == 0)
            {
                var ready = new List<DefenderPost>(rooms.Length);
                foreach (var room in rooms)
                    if (room.PostAnchor)
                        ready.Add(new DefenderPost(room.PostAnchor, room.Flash, room.SlotId));
                _posts = ready.ToArray();
            }

            foreach (var post in _posts)
            {
                post.ConfigureAudio(catalog?.SfxMixerGroup);
                string id = shelter.GetSlot(post.SlotId).DefenderId;
                post.Assign(id, id == null ? null : catalog.DefenderPrefab(id));
            }
        }

        public void Begin()
        {
            BeginWave(1);
        }

        public string WaveValidationError(int waveNumber)
        {
            if (!_campaign) return "Missing wave campaign.";
            var wave = _campaign.ForWave(waveNumber);
            return wave ? wave.ValidationError() : $"Missing wave {waveNumber}.";
        }

        private SpawnSchedule CreateSchedule(int waveNumber)
        {
            string error = WaveValidationError(waveNumber);
            if (error != null) throw new InvalidOperationException(error);
            var groups = _campaign.ForWave(waveNumber).Groups;
            var batches = new SpawnBatch[groups.Count];
            for (int i = 0; i < groups.Count; i++)
            {
                var group = groups[i];
                int count = group.Count;
                float interval = group.Interval;
                int health = group.Health;
#if UNITY_EDITOR
                if (groups.Count == 1)
                {
                    int countOverride = waveNumber <= 1 ? _enemyCount : _waveTwoEnemyCount;
                    if (countOverride > 0) count = countOverride;
                    if (_spawnInterval >= 0) interval = _spawnInterval;
                    if (_enemyHealth > 0) health = _enemyHealth;
                }
#endif
                batches[i] = new SpawnBatch(count, group.Start, interval, health, group.MoveSpeed);
            }
            return new SpawnSchedule(batches);
        }

        public void ContinueWave(int waveNumber)
        {
            if (!_running || !SpawningFinished || LivingEnemyCount != 0)
                throw new InvalidOperationException("Only a cleared wave in an active night can continue.");

            _schedule = CreateSchedule(waveNumber);
            _spawned = 0;
            _waveElapsed = 0;
        }

        public void BeginWave(int waveNumber)
        {
            if (_running)
            {
                return;
            }

            _schedule = CreateSchedule(waveNumber);
            foreach (GameObject clone in _dyingClones)
            {
                if (clone != null)
                {
                    Despawn(clone);
                }
            }
            _dyingClones.Clear();
            _attempt++;
            _queue = new BarricadeQueue(_attackSlots.Length);
            foreach (var post in _posts)
            {
                HeroDefinition hero = _shelterDefinition != null ? _shelterDefinition.FindHero(post.DefenderId) : null;
                WeaponProfile profile = BuildPostWeapon(post.DefenderId, hero);
                WeaponPresentation presentation = _catalog?.FindWeaponPresentation(profile.Id, profile.WeaponClass);
                float transit = hero != null ? hero.TransitSecondsPerFloor : TacticalDefender.DefaultTransitSecondsPerFloor;
                post.ConfigureAudio(_catalog?.SfxMixerGroup);
                post.Begin(profile, transit, _muzzleFlashFrames, _muzzleFlashDuration, presentation);
            }
            _spawned = 0;
            _waveElapsed = 0;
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
            foreach (var post in _posts)
                post.End();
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
            foreach (var post in _posts)
                post.UpdateFlash(elapsed);

            if (!_running || _barricade.IsDestroyed)
            {
                return;
            }

            _waveElapsed += elapsed;
            int previousCount = _spawned;
            while (_schedule.TryTakeDue(_waveElapsed, out var spawn))
                Spawn(spawn);
            if (_spawned != previousCount) UpdateDestinations();

            // A kill callback can stop combat and start another attempt in this same frame.
            int attempt = _attempt;
            RefreshHurtboxes();
            foreach (var post in _posts)
            {
                if (post.InTransit)
                    post.AdvanceTransit(elapsed, _doorDistance);
                else if (_defenderEnabled && post.Occupied)
                    TickDefender(elapsed, post);
                if (!_running || attempt != _attempt) return;
            }

            for (int i = 0; i < _enemies.Count; i++)
            {
                Enemy enemy = _enemies[i];
                enemy.HealthBar?.UpdateTrail();
                if (!enemy.Movement.HasArrived || _queue.SlotIndex(i) < 0) continue;
                enemy.AttackCooldown -= elapsed;
                if (enemy.AttackCooldown > 0f) continue;
                enemy.Presentation?.PlayStrike();
                _barricade.TakeDamage(_enemyDamage);
                if (!_running || attempt != _attempt) return;
                if (_barricade.IsDestroyed)
                {
                    Stop();
                    return;
                }
                enemy.AttackCooldown += _enemyAttackInterval;
            }
        }

        private void RefreshHurtboxes()
        {
            _boxes.Clear();
            float half = _bodySize.x * .5f;
            for (int i = 0; i < _enemies.Count; i++)
            {
                var movement = _enemies[i].Movement;
                var p = movement.transform.position;
                _boxes.Add(new EnemyHurtbox(p.x - half, p.x + half, p.y, p.y + _bodySize.y,
                    movement.HasArrived ? _queue.SlotIndex(i) : -1, aimHeight: _aimHeight,
                    enemyId: movement.GetInstanceID()));
            }
        }

        private WeaponProfile BuildPostWeapon(string defenderId, HeroDefinition hero)
        {
            if (hero == null || hero.DefaultWeapon == null)
            {
                return WeaponProfile.Continuous(
                    defenderId ?? "fallback", _defenderDamage, _defenderAttackInterval, _defenderRange,
                    _steepDegrees, _steepInterval);
            }

            WeaponProfile profile = hero.DefaultWeapon.CreateProfile();
            if (_hasInitialFallback)
            {
                if (!Mathf.Approximately(_defenderAttackInterval, _initialFallbackAttackInterval))
                    profile = profile.WithFireInterval(_defenderAttackInterval);
                if (_defenderDamage != _initialFallbackDamage)
                    profile = profile.WithDamage(_defenderDamage);
                if (!Mathf.Approximately(_defenderRange, _initialFallbackRange))
                    profile = profile.WithMaxRange(_defenderRange);
            }

            return profile;
        }

        private int ResolveShot(DefenderPost post, out Vector2 aim, out ShotHit hit)
        {
            var origin = post.ShotOrigin;
            int index = post.Fighter.Select(origin.x, origin.y, post.Range(_defenderRange), _boxes);
            aim = index < 0 ? default : new Vector2(_boxes[index].AimPoint.X, _boxes[index].AimPoint.Y);
            hit = index < 0 ? default : ShotResolver.Resolve(origin.x, origin.y, index, _boxes);
            return index;
        }

        private void TickDefender(float elapsed, DefenderPost post)
        {
            var origin = post.ShotOrigin;
            int index = ResolveShot(post, out var aim, out var hit);
            if (index < 0)
            {
                if (post.Weapon.BurstRemaining > 0)
                    post.CancelUnfiredBurstAudio();
                post.Track(null);
                post.Weapon.Tick(elapsed, 0f, null);
                return;
            }

            var target = _boxes[index];
            var receiver = _enemies[hit.HitReceiver];
            WeaponProfile profile = post.Weapon.Profile;
            float distance = Vector2.Distance(origin, aim);
            float steep = TargetingRules.IntervalMultiplier(
                origin.x, origin.y, target, profile.SteepAngleDegrees, profile.SteepAngleIntervalMultiplier);

            bool wasInBurst = post.Weapon.BurstRemaining > 0;
            bool wasReloading = post.Weapon.IsReloading;
            int effectiveDamage = profile.EffectiveDamage(distance);
            int roundsToKill = Mathf.Max(1, (receiver.Health + effectiveDamage - 1) / effectiveDamage);
            int roundsAvailable = profile.MagazineSize > 0 ? post.Weapon.AmmoRemaining : profile.BurstCount;
            int plannedBurstRounds = Mathf.Clamp(Mathf.Min(roundsToKill, roundsAvailable), 1, profile.BurstCount);

            bool fired = post.Weapon.Tick(
                elapsed,
                distance,
                damage =>
                {
                    receiver.ApplyDamage(damage);
                    return receiver.Health;
                },
                steep);
            post.Track(aim, fired);
            if (!fired) return;

            bool burstContinuing = post.Weapon.BurstRemaining > 0;
            bool startedReload = !wasReloading && post.Weapon.IsReloading;
            post.PlayShot(wasInBurst, plannedBurstRounds, burstContinuing, startedReload, profile.ReloadSeconds);
            if (receiver.Health > 0)
            {
                if (profile.Knockback > 0f)
                    receiver.Movement.ApplyKnockback(profile.Knockback, _spawnX);
                return;
            }

            _enemies.RemoveAt(hit.HitReceiver);
            foreach (var other in _posts)
                if (other.ManualTargetId == receiver.Movement.GetInstanceID()) other.Fighter.ClearLock();
            _queue.RemoveAt(hit.HitReceiver);
            ShowEnemyDeath(receiver);
            if (!ContinueAfterClear && SpawningFinished && _enemies.Count == 0)
                Stop();
            else
            {
                UpdateDestinations();
                RefreshHurtboxes();
            }
            EnemyKilled?.Invoke(receiver.KillCoins);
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

        private void Spawn(SpawnBatch spawn)
        {
            Vector3 position = _attackSlots[0].position;
            position.x = _spawnX;
            var movement = Instantiate(_zombieTemplate, position, Quaternion.identity, transform);
            movement.Abilities = Abilities;
            movement.MoveSpeed = spawn.MoveSpeed;
            movement.gameObject.SetActive(true);
            var bar = _healthBarSprite
                ? new EnemyHealthBar(movement.transform, _healthBarSprite, spawn.Health)
                : null;
            _enemies.Add(new Enemy(movement, spawn.Health, _enemyKillCoins, bar));
            _queue.Add();
            _spawned++;
        }

        private void UpdateDestinations()
        {
            Vector3 rear = _attackSlots[0].position;
            foreach (Transform anchor in _attackSlots)
                rear.x = Mathf.Max(rear.x, anchor.position.x);

            for (int i = 0; i < _enemies.Count; i++)
            {
                int slot = _queue.SlotIndex(i);
                Vector3 goal = slot >= 0 ? _attackSlots[slot].position :
                    rear + Vector3.right * ((_queue.QueueIndex(i) + 1) * _queueSpacing);
                var enemy = _enemies[i];
                enemy.Movement.MoveTo(goal);
                if (enemy.Visual)
                    enemy.Visual.sortingOrder = enemy.BaseOrder + (slot >= 0 ? slot : -1);
            }
        }

        private sealed class Enemy
        {
            public readonly ZombieMovement Movement;
            public readonly WalkerPresentation Presentation;
            public readonly SpriteRenderer Visual;
            public readonly int BaseOrder;
            public readonly Action<int> ApplyDamage;
            public readonly EnemyHealthBar HealthBar;
            public int KillCoins { get; }
            public int Health { get; private set; }
            public float AttackCooldown;

            public Enemy(ZombieMovement movement, int health, int killCoins, EnemyHealthBar healthBar)
            {
                Movement = movement;
                Presentation = movement.GetComponent<WalkerPresentation>();
                Visual = Presentation ? Presentation.Visual : null;
                BaseOrder = Visual ? Visual.sortingOrder : 0;
                Health = health;
                HealthBar = healthBar;
                KillCoins = killCoins;
                ApplyDamage = TakeDamage;
            }

            private void TakeDamage(int amount)
            {
                Health -= amount;
                HealthBar?.SetHealth(Health);
            }
        }
    }
}
