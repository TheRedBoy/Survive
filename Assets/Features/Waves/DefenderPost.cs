using Survive.Domain;
using Survive.Heroes;
using Survive.Shelter;
using UnityEngine;
using UnityEngine.Audio;

namespace Survive.Waves
{
    public sealed class DefenderPost
    {
        private const float EarlyBurstCutDelaySeconds = 0.055f;
        private const float RecordedBurstSpacing = 0.083f;
        private const float ReloadStartDelaySeconds = 0.28f;
        private const float ReloadFinishLeadSeconds = 0.45f;

        private readonly Transform _anchor;
        private readonly SpriteRenderer _flash;
        private AudioSource _fireAudio;
        private AudioSource _foleyAudio;
        private AudioMixerGroup _sfxGroup;
        private WeaponPresentation _presentation;
        private bool _aiming;
        private Sprite[] _frames = System.Array.Empty<Sprite>();
        private float _duration;
        private float _remaining;
        private GameObject _instance;
        private Quaternion _idleRotation;
        private string _dayId;
        private GameObject _dayPrefab;
        private Vector3 _departure;
        private TacticalDefender _fighter;

        private int _singleClipCursor;
        private int _actionClipCursor;
        private int _reloadStartCursor;
        private int _reloadFinishCursor;
        private bool _activeBurstClipPlaying;
        private float _burstCutRemaining;
        private float _actionRemaining;
        private float _reloadStartRemaining;
        private float _reloadFinishRemaining;

        public string SlotId { get; }
        public IDefenderPresentation Hero { get; private set; }
        public Transform AimPivot => Hero?.AimPivot ?? _anchor;
        // Idle breathing and recoil must never change range or target priority.
        public Vector2 ShotOrigin { get; private set; }
        public SpriteRenderer Flash => _flash;
        public AudioSource FireAudio => _fireAudio;
        public AudioSource FoleyAudio => _foleyAudio;
        public WeaponPresentation Presentation => _presentation;
        public string DefenderId { get; private set; }
        public bool Occupied => DefenderId != null && AimPivot != null;
        public StarterDefenderAttack Attack => _fighter?.Attack;
        public WeaponAttack Weapon => _fighter?.Weapon;
        public int? ManualTargetId => _fighter?.ManualTargetId;
        public bool InTransit => _fighter?.InTransit == true;
        internal TacticalDefender Fighter => _fighter;
        internal float ShotCycleRemaining => (Hero as IShotCycle)?.ShotCycleRemaining ?? 0f;

        public float Range(float fallbackRange) => _fighter?.Weapon?.Profile.MaxRange ?? fallbackRange;

        public DefenderPost(Transform anchor, SpriteRenderer flash = null, string slotId = null)
        {
            _anchor = anchor;
            _flash = flash;
            SlotId = slotId;
        }

        internal void ConfigureAudio(AudioMixerGroup sfxGroup)
        {
            _sfxGroup = sfxGroup;
            if (_fireAudio != null)
                _fireAudio.outputAudioMixerGroup = sfxGroup;
            if (_foleyAudio != null)
                _foleyAudio.outputAudioMixerGroup = sfxGroup;
        }

        internal void Assign(string id, GameObject prefab)
        {
            _dayId = id;
            _dayPrefab = prefab;
            if (DefenderId == id)
                return;
            CancelPendingAudio(stopActiveFire: true);
            ClearFlash();
            if (_instance != null)
            {
                _instance.SetActive(false);
                Object.Destroy(_instance);
            }
            Hero = null;
            DefenderId = id;
            _anchor.gameObject.SetActive(id != null);
            ShotOrigin = _anchor.position;
            if (id == null || !prefab)
                return;

            EnsureAudioSources();
            _instance = Object.Instantiate(prefab, _anchor, false);
            _instance.transform.localPosition = Vector3.zero;
            _instance.transform.localRotation = Quaternion.identity;
            Hero = _instance.GetComponent<IDefenderPresentation>();
            ShotOrigin = Hero.AimPivot.position;
            Hero.SetActive(true);
        }

        internal void Begin(float attackInterval, int damage, Sprite[] frames, float duration) =>
            Begin(WeaponProfile.Continuous(DefenderId ?? "fallback", damage, attackInterval,
                    WeaponProfile.MinimumBarricadeReach),
                TacticalDefender.DefaultTransitSecondsPerFloor, frames, duration, null);

        internal void Begin(WeaponProfile weapon, float transitSecondsPerFloor, Sprite[] frames, float duration,
            WeaponPresentation presentation = null)
        {
            CancelPendingAudio(stopActiveFire: true);
            ClearFlash();
            _presentation = presentation;
            _frames = presentation != null && presentation.MuzzleFlashFrames != null && presentation.MuzzleFlashFrames.Length > 0
                ? presentation.MuzzleFlashFrames
                : (frames ?? System.Array.Empty<Sprite>());
            _duration = presentation != null && presentation.MuzzleFlashDuration > 0f
                ? presentation.MuzzleFlashDuration
                : duration;
            if (Occupied)
                EnsureAudioSources();
            _fighter = Occupied ? new TacticalDefender(DefenderId, weapon, transitSecondsPerFloor) : null;
            _idleRotation = _anchor.localRotation;
            _aiming = true;
            ResetAim();
        }

        internal void End()
        {
            // If a multi-round burst audio clip was still mid-burst when combat stopped, cut unfired rounds;
            // otherwise let the final shot's natural tail and Rahman's +0.38s Victory pump rack finish.
            if (_activeBurstClipPlaying)
                StopFireAudio();
            _burstCutRemaining = 0f;
            _reloadStartRemaining = 0f;
            _reloadFinishRemaining = 0f;

            Track(null);
            if (InTransit && _instance)
            {
                _actionRemaining = 0f;
                _instance.transform.localPosition = Vector3.zero;
                _instance.SetActive(true);
            }
            _fighter = null;
            Assign(_dayId, _dayPrefab);
        }

        internal bool MoveTo(DefenderPost destination, int delta, bool usable)
        {
            if (!TacticalDefender.TryMove(ref _fighter, ref destination._fighter, delta, usable)) return false;
            ResetAim();
            destination.ResetAim();
            (_instance, destination._instance) = (destination._instance, _instance);
            (Hero, destination.Hero) = (destination.Hero, Hero);
            (_presentation, destination._presentation) = (destination._presentation, _presentation);
            (_frames, destination._frames) = (destination._frames, _frames);
            (_duration, destination._duration) = (destination._duration, _duration);
            Vector2 offset = ShotOrigin - (Vector2)_anchor.position;
            ShotOrigin = (Vector2)_anchor.position + (destination.ShotOrigin - (Vector2)destination._anchor.position);
            destination.ShotOrigin = (Vector2)destination._anchor.position + offset;
            StartTransit(destination._anchor.position);
            destination.StartTransit(_anchor.position);
            return true;
        }

        private void StartTransit(Vector3 departure)
        {
            CancelPendingAudio(stopActiveFire: true);
            ClearFlash();
            DefenderId = _fighter?.Id;
            _anchor.gameObject.SetActive(DefenderId != null);
            if (DefenderId != null)
                EnsureAudioSources();
            if (!_instance) return;
            _departure = departure;
            _instance.transform.SetParent(_anchor, true);
        }

        internal void AdvanceTransit(float elapsed, float doorDistance)
        {
            if (!InTransit) return;
            _fighter.AdvanceTransit(elapsed);
            if (!_instance) return;
            const float walkSeconds = .55f;
            float sinceStart = _fighter.TransitDuration - _fighter.TransitRemaining;
            bool entering = sinceStart < walkSeconds;
            bool visible = entering || _fighter.TransitRemaining <= walkSeconds;
            if (_instance.activeSelf != visible) _instance.SetActive(visible);
            if (!visible) return;
            float progress = (entering ? sinceStart : _fighter.TransitRemaining) / walkSeconds;
            _instance.transform.position = (entering ? _departure : _anchor.position)
                + Vector3.left * Mathf.SmoothStep(0f, doorDistance, progress);
        }

        internal void CancelUnfiredBurstAudio()
        {
            if (_activeBurstClipPlaying)
                StopFireAudio();
        }

        private void ResetAim(bool finishShot = false)
        {
            if (!_aiming && finishShot) return;
            _aiming = false;
            _anchor.localRotation = _idleRotation;
            if (finishShot) Hero?.ReturnToIdle();
            else Hero?.ResetPose();
        }

        internal void Track(Vector2? target, bool firing = false)
        {
            // Keep the rifle on the visible shot line. A new shot can supersede it.
            if (_remaining > 0f && !firing) return;
            if (!target.HasValue)
            {
                ResetAim(finishShot: true);
                return;
            }

            _aiming = true;
            if (Hero != null)
                Hero.Aim(target.Value);
            else
                _anchor.right = target.Value - (Vector2)_anchor.position;
        }

        public void PlayShot() => PlayShot(wasInBurst: false, plannedBurstRounds: 1, burstContinuing: false,
            startedReload: false, reloadDurationSeconds: 0f);

        internal void PlayShot(bool wasInBurst, int plannedBurstRounds, bool burstContinuing,
            bool startedReload, float reloadDurationSeconds)
        {
            Hero?.PlayShot();
            PlayShotAudio(wasInBurst, plannedBurstRounds, burstContinuing, startedReload, reloadDurationSeconds);

            if (_flash == null || Hero?.Muzzle == null)
                return;

            _flash.transform.SetPositionAndRotation(Hero.Muzzle.position, Hero.Muzzle.rotation);
            if (_frames.Length > 0)
                _flash.sprite = _frames[0];

            _flash.enabled = true;
            _remaining = _duration;
        }

        public void UpdateFlash(float elapsed)
        {
            TickScheduledAudio(elapsed);

            if (_remaining <= 0f)
                return;

            _remaining -= elapsed;
            if (_remaining <= 0f)
            {
                ClearFlash();
                // After the last kill there is no combat tick to return us to idle.
                if (_fighter == null) ResetAim(finishShot: true);
                return;
            }

            if (_frames.Length > 1)
            {
                float progress = 1f - _remaining / _duration;
                int frame = Mathf.Min((int)(progress * _frames.Length), _frames.Length - 1);
                if (_flash.sprite != _frames[frame])
                    _flash.sprite = _frames[frame];
            }
        }

        private void PlayShotAudio(bool wasInBurst, int plannedBurstRounds, bool burstContinuing,
            bool startedReload, float reloadDurationSeconds)
        {
            if (_presentation == null)
                return;

            EnsureAudioSources();
            float pitch = _presentation.RandomPitch();

            if (!wasInBurst)
            {
                _burstCutRemaining = 0f;
                var profile = Weapon?.Profile;
                bool useBurstClip = _presentation.BurstClip != null && plannedBurstRounds == 3 && burstContinuing
                    && profile?.BurstCount == 3 && Mathf.Approximately(profile.IntraBurstInterval, RecordedBurstSpacing);
                if (useBurstClip)
                {
                    _fireAudio.pitch = pitch;
                    _fireAudio.clip = _presentation.BurstClip;
                    _fireAudio.Play();
                    _activeBurstClipPlaying = true;
                }
                else
                {
                    _activeBurstClipPlaying = false;
                    AudioClip single = _presentation.PickSingleShot(ref _singleClipCursor);
                    if (single != null)
                    {
                        _fireAudio.pitch = pitch;
                        _fireAudio.clip = single;
                        _fireAudio.Play();
                    }
                }
            }
            else if (_activeBurstClipPlaying)
            {
                // Round 2 or Round 3 inside arash_ak_shot_02_burst3.wav.
                if (!burstContinuing)
                {
                    int shotsRemainingInBurst = _fighter?.Weapon?.BurstRemaining ?? 0;
                    // If Round 2 terminated early (e.g. target died before Round 3), cut before the +166ms 3rd transient;
                    // if Round 3 just fired normally, clear the flag and let the natural outdoor decay tail finish.
                    if (shotsRemainingInBurst == 0 && _fireAudio != null && _fireAudio.isPlaying && _fireAudio.time < 0.14f)
                        _burstCutRemaining = EarlyBurstCutDelaySeconds;
                    _activeBurstClipPlaying = false;
                }
            }
            else
            {
                // 2-round controlled finisher: Round 2 plays a second single-shot transient without clipping Round 1.
                AudioClip followUp = _presentation.PickSingleShot(ref _singleClipCursor);
                if (followUp != null)
                {
                    _fireAudio.pitch = pitch;
                    _fireAudio.PlayOneShot(followUp);
                }
            }

            if (startedReload && reloadDurationSeconds > 0f)
            {
                float delay = Mathf.Min(ReloadStartDelaySeconds, reloadDurationSeconds * 0.4f);
                _reloadStartRemaining = Mathf.Max(delay, ShotCycleRemaining);
                _reloadFinishRemaining = Mathf.Max(_reloadStartRemaining + 0.1f, reloadDurationSeconds - ReloadFinishLeadSeconds);
            }

            if (!wasInBurst && !burstContinuing && _presentation.ActionClips.Length > 0)
            {
                if (_presentation.ActionDelaySeconds <= 0f)
                    PlayActionClip();
                else
                    _actionRemaining = _presentation.ActionDelaySeconds;
            }
        }

        private void TickScheduledAudio(float elapsed)
        {
            if (_burstCutRemaining > 0f)
            {
                _burstCutRemaining -= elapsed;
                if (_burstCutRemaining <= 0f)
                {
                    _burstCutRemaining = 0f;
                    StopFireAudio();
                }
            }

            if (_actionRemaining > 0f)
            {
                _actionRemaining -= elapsed;
                if (_actionRemaining <= 0f)
                {
                    _actionRemaining = 0f;
                    PlayActionClip();
                }
            }

            if (_reloadStartRemaining > 0f)
            {
                _reloadStartRemaining -= elapsed;
                if (_reloadStartRemaining <= 0f)
                {
                    _reloadStartRemaining = 0f;
                    PlayFoley(_presentation?.PickReloadStart(ref _reloadStartCursor));
                }
            }

            if (_reloadFinishRemaining > 0f)
            {
                _reloadFinishRemaining -= elapsed;
                if (_reloadFinishRemaining <= 0f)
                {
                    _reloadFinishRemaining = 0f;
                    PlayFoley(_presentation?.PickReloadFinish(ref _reloadFinishCursor));
                }
            }
        }

        private void PlayActionClip()
        {
            if (_presentation == null)
                return;
            PlayFoley(_presentation.PickAction(ref _actionClipCursor));
        }

        private void PlayFoley(AudioClip clip)
        {
            if (clip == null)
                return;
            EnsureAudioSources();
            _foleyAudio.pitch = _presentation != null ? _presentation.RandomPitch() : 1f;
            _foleyAudio.clip = clip;
            _foleyAudio.Play();
        }

        private void EnsureAudioSources()
        {
            if (_anchor == null)
                return;

            if (_fireAudio == null)
                _fireAudio = CreateAudioSource("WeaponFireAudio");
            if (_foleyAudio == null)
                _foleyAudio = CreateAudioSource("WeaponFoleyAudio");
        }

        private AudioSource CreateAudioSource(string childName)
        {
            Transform existing = _anchor.Find(childName);
            GameObject host = existing != null ? existing.gameObject : new GameObject(childName);
            if (existing == null)
                host.transform.SetParent(_anchor, false);

            var source = host.GetComponent<AudioSource>();
            if (source == null)
                source = host.AddComponent<AudioSource>();

            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = _sfxGroup;
            return source;
        }

        private void CancelPendingAudio(bool stopActiveFire)
        {
            _burstCutRemaining = 0f;
            _actionRemaining = 0f;
            _reloadStartRemaining = 0f;
            _reloadFinishRemaining = 0f;
            if (stopActiveFire)
                StopFireAudio();
            if (_foleyAudio != null && _foleyAudio.isPlaying)
                _foleyAudio.Stop();
        }

        private void StopFireAudio()
        {
            _activeBurstClipPlaying = false;
            if (_fireAudio != null && _fireAudio.isPlaying)
                _fireAudio.Stop();
        }

        private void ClearFlash()
        {
            _remaining = 0f;
            if (_flash != null)
                _flash.enabled = false;
        }
    }
}
