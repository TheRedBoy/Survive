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
        private BarricadePresentation _gate;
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
        [SerializeField, Min(.01f)] private float _queueSpacing = .74f;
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
        private int[] _arrivalsBySlot = Array.Empty<int>();
        private bool _passThrough;
        private bool _showHealthBars;
        private bool _showDamageNumbers;
        private DamageNumbers _numbers;
        private int _attempt;
        private bool _running;
        private SpawnSchedule _schedule;
        private (Sprite Model, EnemyAnimationSet AnimationSet)[] _groupVisuals;
        private int _spawned;
        private double _waveElapsed;
        private double _warningStarted;
        private float _warningSeconds;

        internal bool IsWarning => _warningSeconds > 0;
        public float WarningProgress => IsWarning
            ? Mathf.Clamp01((float)((Time.unscaledTimeAsDouble - _warningStarted) / _warningSeconds))
            : 1f;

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

        public bool CanSelect(int floor) => _running && !IsWarning && (uint)floor < _posts.Length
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
            _groupVisuals = new (Sprite, EnemyAnimationSet)[groups.Count];
            for (int i = 0; i < groups.Count; i++)
            {
                var group = groups[i];
                _groupVisuals[i] = (group.Enemy.Model, group.Enemy.AnimationSet);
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

        public void ContinueWave(int waveNumber, float warningSeconds = 0)
        {
            if (!_running || !SpawningFinished || LivingEnemyCount != 0)
                throw new InvalidOperationException("Only a cleared wave in an active night can continue.");

            PrepareWave(waveNumber, warningSeconds);
        }

        private void PrepareWave(int waveNumber, float warningSeconds)
        {
            _schedule = CreateSchedule(waveNumber);
            _warningStarted = Time.unscaledTimeAsDouble;
            _warningSeconds = warningSeconds;
            _spawned = 0;
            _waveElapsed = 0;
        }

        public void BeginWave(int waveNumber, float warningSeconds = 0)
        {
            if (_running)
            {
                return;
            }

            PrepareWave(waveNumber, warningSeconds);
            foreach (GameObject clone in _dyingClones)
            {
                if (clone != null)
                {
                    Despawn(clone);
                }
            }
            _dyingClones.Clear();
            _attempt++;
            _numbers?.Clear();
            _showHealthBars = GameplaySettings.ShowHealthBars;
            _showDamageNumbers = GameplaySettings.ShowDamageNumbers;
            _passThrough = GameplaySettings.ZombiePassThrough;
            if (_arrivalsBySlot.Length != _attackSlots.Length)
                _arrivalsBySlot = new int[_attackSlots.Length];
            foreach (var post in _posts)
            {
                HeroDefinition hero = _shelterDefinition != null ? _shelterDefinition.FindHero(post.DefenderId) : null;
                WeaponProfile profile = BuildPostWeapon(post.DefenderId, hero);
                WeaponPresentation presentation = _catalog?.FindWeaponPresentation(profile.Id, profile.WeaponClass);
                float transit = hero != null ? hero.TransitSecondsPerFloor : TacticalDefender.DefaultTransitSecondsPerFloor;
                post.ConfigureAudio(_catalog?.SfxMixerGroup);
                post.Begin(profile, transit, _muzzleFlashFrames, _muzzleFlashDuration, presentation);
            }
            _barricade.RestoreFullHealth();
            _gate = _barricade.GetComponent<BarricadePresentation>();
            _running = true;
        }

        public void Stop()
        {
            if (!_running)
            {
                return;
            }

            _running = false;
            _warningSeconds = 0;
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

        private void OnDestroy() => _numbers?.Dispose();

        private void LateUpdate()
        {
            _numbers?.Animate();
            float elapsed = Time.deltaTime;
            foreach (var post in _posts)
                post.UpdateFlash(elapsed);

            if (!_running || _barricade.IsDestroyed)
            {
                return;
            }

            if (IsWarning)
            {
                if (WarningProgress < 1f) return;
                _warningSeconds = 0;
                // Release time-zero spawns without charging the schedule for the last warning frame.
                elapsed = 0;
            }
            _waveElapsed += elapsed;
            while (_schedule.TryTakeDue(_waveElapsed, out var spawn, out int groupIndex))
                Spawn(spawn, _groupVisuals[groupIndex]);

            // A kill callback can stop combat and start another attempt in this same frame.
            int attempt = _attempt;
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                Enemy enemy = _enemies[i];
                int damage = enemy.WeaponEffects?.Tick(elapsed) ?? 0;
                if (damage == 0) continue;
                ApplyDamage(enemy, damage, false);
                if (enemy.Health > 0) continue;
                KillEnemy(i);
                if (!_running || attempt != _attempt) return;
            }

            RefreshHurtboxes();
            foreach (var post in _posts)
            {
                if (post.InTransit)
                    post.AdvanceTransit(elapsed, _doorDistance);
                else if (_defenderEnabled && post.Occupied)
                    TickDefender(elapsed, post);
                if (!_running || attempt != _attempt) return;
            }

            Array.Clear(_arrivalsBySlot, 0, _arrivalsBySlot.Length);
            for (int i = 0; i < _enemies.Count; i++)
            {
                Enemy enemy = _enemies[i];
                bool arrived = enemy.AttackSlot >= 0 && enemy.Movement.HasArrived;
                int row = arrived ? _arrivalsBySlot[enemy.AttackSlot]++ : 0;
                enemy.HealthBar?.UpdateVisuals(row);
                if (enemy.AttackSlot < 0) continue;
                enemy.Presentation?.SetStrikeTarget(_gate?.StrikeX(enemy.AttackSlot));
                if (!arrived)
                {
                    // Anticipate the first hit during the final approach. Only arrival can deal damage.
                    float speed = enemy.Movement.MoveSpeed * (Abilities?.SpeedMultiplier(enemy.Movement.transform.position.x) ?? 1f);
                    if (speed > 0f)
                    {
                        float distance = Vector2.Distance(enemy.Movement.transform.position, _attackSlots[enemy.AttackSlot].position);
                        enemy.Presentation?.PrepareStrike(Mathf.Max(distance / speed, enemy.AttackCooldown));
                    }
                    continue;
                }
                enemy.AttackCooldown -= elapsed;
                if (enemy.AttackCooldown > 0f)
                {
                    enemy.Presentation?.PrepareStrike(enemy.AttackCooldown);
                    continue;
                }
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
                    movement.HasArrived ? _enemies[i].AttackSlot : -1, aimHeight: _aimHeight,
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

            if (post.ShotCycleRemaining > 0f)
            {
                post.Track(aim);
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
                    ApplyDamage(receiver, damage, false);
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
                if (profile.DamagePerSecond > 0 && profile.DurationSeconds > 0)
                    (receiver.WeaponEffects ??= new WeaponDamageOverTime()).Apply(profile);
                if (profile.Knockback > 0f)
                    receiver.Movement.ApplyKnockback(profile.Knockback, _spawnX);
                return;
            }

            KillEnemy(hit.HitReceiver);
            if (_running) RefreshHurtboxes();
        }

        public void ApplySpotlightDamage(float seconds)
        {
            if (!_running || IsWarning || _barricade.IsDestroyed || Abilities == null) return;
            double damage = Abilities.SpotlightDamage(seconds);
            if (damage <= 0) return;

            int attempt = _attempt;
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                Enemy enemy = _enemies[i];
                if (!Abilities.IsIlluminated(enemy.Movement.transform.position.x)) continue;
                enemy.SpotlightRemainder += damage;
                // Allow for float frame times just below a whole damage point.
                int points = (int)Math.Min(enemy.Health, enemy.SpotlightRemainder + 1e-6);
                if (points == 0) continue;
                enemy.SpotlightRemainder -= points;
                ApplyDamage(enemy, points, true);
                if (enemy.Health > 0) continue;
                KillEnemy(i);
                if (!_running || attempt != _attempt) return;
            }
        }

        private void ApplyDamage(Enemy enemy, int amount, bool spotlight)
        {
            int lost = Mathf.Min(amount, enemy.Health);
            enemy.TakeDamage(lost);
            if (!_showDamageNumbers || lost <= 0) return;

            _numbers ??= new DamageNumbers(gameObject.scene);
            var target = enemy.Movement.transform;
            Vector3 origin = enemy.HealthBar?.Position ?? target.position + Vector3.up * _bodySize.y;
            _numbers.Show(origin, lost, spotlight ? target.GetInstanceID() : 0);
        }

        private void KillEnemy(int index)
        {
            var receiver = _enemies[index];
            _enemies.RemoveAt(index);
            if (!_passThrough) CloseQueueGap(index, receiver.AttackSlot);
            foreach (var other in _posts)
                if (other.ManualTargetId == receiver.Movement.GetInstanceID()) other.Fighter.ClearLock();
            ShowEnemyDeath(receiver);
            if (!ContinueAfterClear && SpawningFinished && _enemies.Count == 0)
                Stop();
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

        private void Spawn(SpawnBatch spawn, (Sprite Model, EnemyAnimationSet AnimationSet) visuals)
        {
            int slot = _passThrough ? _spawned % _attackSlots.Length : FreeSlot();
            Vector3 position = _attackSlots[0].position;
            position.x = _spawnX;
            var movement = Instantiate(_zombieTemplate, position, Quaternion.identity, transform);
            movement.Abilities = Abilities;
            movement.MoveSpeed = spawn.MoveSpeed;
            if (!_passThrough && _enemies.Count > 0)
                movement.Follow(_enemies[_enemies.Count - 1].Movement, _queueSpacing);
            movement.MoveTo(slot >= 0 ? _attackSlots[slot].position : WaitingPosition(_enemies.Count));
            movement.gameObject.SetActive(true);
            var bar = _showHealthBars && _healthBarSprite
                ? new EnemyHealthBar(movement.transform, _healthBarSprite, spawn.Health)
                : null;
            var enemy = new Enemy(movement, spawn.Health, _enemyKillCoins, bar, slot);
            enemy.Presentation?.UseModel(visuals.Model, visuals.AnimationSet);
            _enemies.Add(enemy);
            _spawned++;
        }

        // Living enemies stay in spawn order. The first N reserve the N anchors, even in transit.
        private int FreeSlot()
        {
            if (_enemies.Count >= _attackSlots.Length) return -1;
            for (int slot = 0; slot < _attackSlots.Length; slot++)
            {
                bool taken = false;
                foreach (var enemy in _enemies)
                    if (enemy.AttackSlot == slot) { taken = true; break; }
                if (!taken) return slot;
            }
            return -1;
        }

        private Vector3 WaitingPosition(int index)
        {
            Vector3 rear = _attackSlots[0].position;
            foreach (Transform anchor in _attackSlots)
                rear.x = Mathf.Max(rear.x, anchor.position.x);
            rear.x += (index - _attackSlots.Length + 1) * _queueSpacing;
            return rear;
        }

        private void CloseQueueGap(int index, int freedSlot)
        {
            if (index < _enemies.Count)
                _enemies[index].Movement.Follow(index > 0 ? _enemies[index - 1].Movement : null, _queueSpacing);

            if (freedSlot >= 0 && _enemies.Count >= _attackSlots.Length)
            {
                Enemy promoted = _enemies[_attackSlots.Length - 1];
                if (promoted.Presentation && promoted.Presentation.Visual)
                    promoted.Presentation.Visual.sortingOrder += freedSlot - promoted.AttackSlot;
                promoted.AttackSlot = freedSlot;
                promoted.Movement.MoveTo(_attackSlots[freedSlot].position);
            }

            for (int i = Mathf.Max(index, _attackSlots.Length); i < _enemies.Count; i++)
                _enemies[i].Movement.MoveTo(WaitingPosition(i));
        }

        private sealed class Enemy
        {
            public readonly ZombieMovement Movement;
            public readonly WalkerPresentation Presentation;
            public int AttackSlot;
            public readonly EnemyHealthBar HealthBar;
            public int KillCoins { get; }
            public int Health { get; private set; }
            public float AttackCooldown;
            public double SpotlightRemainder;
            public WeaponDamageOverTime WeaponEffects;

            public Enemy(ZombieMovement movement, int health, int killCoins, EnemyHealthBar healthBar, int attackSlot)
            {
                Movement = movement;
                Presentation = movement.GetComponent<WalkerPresentation>();
                AttackSlot = attackSlot;
                if (Presentation && Presentation.Visual)
                    Presentation.Visual.sortingOrder += attackSlot;
                Health = health;
                HealthBar = healthBar;
                KillCoins = killCoins;
            }

            public void TakeDamage(int amount)
            {
                Health -= amount;
                HealthBar?.SetHealth(Health);
            }
        }
    }
}
