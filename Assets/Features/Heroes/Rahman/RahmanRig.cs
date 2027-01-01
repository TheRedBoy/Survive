using UnityEngine;

namespace Survive.Heroes
{
    [DisallowMultipleComponent]
    public sealed class RahmanRig : MonoBehaviour
    {
        public const float LoopDuration = 8f;

        public const float PreviewShot = 5.875f;
        internal const float PumpStart = 0.38f;
        private const float PumpBack = PumpStart + 0.14f;
        internal const float ShotDuration = PumpBack + 0.16f;
        internal const float RecoveryDuration = 0.28f;

        [SerializeField] private Transform _pelvis;
        [SerializeField] private Transform _torso;
        [SerializeField] private Transform _head;
        [SerializeField] private SpriteRenderer _face;
        [SerializeField] private Sprite _idleHead;
        [SerializeField] private Sprite _firingHead;
        [SerializeField] private Transform _shotgun;
        [SerializeField] private Transform _triggerSocket;
        [SerializeField] private Transform _supportSocket;
        [SerializeField] private Transform _muzzle;
        [SerializeField] private TwoBoneLimb _nearArm;
        [SerializeField] private TwoBoneLimb _farArm;
        [SerializeField] private TwoBoneLimb _nearLeg;
        [SerializeField] private TwoBoneLimb _farLeg;

        [Header("Combat")]
        [SerializeField] private Vector2 _aimLimits = new Vector2(-60f, 10f);
        [SerializeField] private float _restAngle = -26.5f;
        [SerializeField, Min(0f)] private float _kickDistance = 0.032f;
        [SerializeField] private float _torsoKick = 3.4f;
        [SerializeField] private float _headKick = -1.6f;

        [SerializeField, HideInInspector] private Vector3 _pelvisRest;
        [SerializeField, HideInInspector] private Quaternion _torsoRest;
        [SerializeField, HideInInspector] private Quaternion _headRest;
        [SerializeField, HideInInspector] private Vector3 _shotgunRest;
        [SerializeField, HideInInspector] private Quaternion _shotgunRestOrientation;
        [SerializeField, HideInInspector] private Vector3 _nearFootPlant;
        [SerializeField, HideInInspector] private Vector3 _farFootPlant;

        [SerializeField] private Transform _forendSlide;
        [SerializeField, HideInInspector] private Vector3 _slideRest;
        [SerializeField, Min(0f)] private float _slideDistance = 0.045f;

        public Transform ForendSlide => _forendSlide;
        public Transform Shotgun => _shotgun;
        public Transform TriggerSocket => _triggerSocket;
        public Transform SupportSocket => _supportSocket;
        public Transform Muzzle => _muzzle;
        public TwoBoneLimb NearArm => _nearArm;
        public TwoBoneLimb FarArm => _farArm;
        public TwoBoneLimb NearLeg => _nearLeg;
        public TwoBoneLimb FarLeg => _farLeg;

        // The builder calls this once in the fitted, level firing stance. Stored rest
        // transforms make scrubbing independent of which pose the preview sampled last.
        public void Bind(Transform pelvis, Transform torso, Transform head, Transform shotgun,
            Transform triggerSocket, Transform supportSocket, Transform muzzle,
            Transform nearUpper, Transform nearFore, Transform nearHand,
            Transform farUpper, Transform farFore, Transform farHand,
            Transform nearThigh, Transform nearShin, Transform nearBoot,
            Transform farThigh, Transform farShin, Transform farBoot, Transform forendSlide,
            Sprite firingHead)
        {
            _pelvis = pelvis;
            _torso = torso;
            _head = head;
            _face = head.GetComponent<SpriteRenderer>();
            _idleHead = _face.sprite;
            _firingHead = firingHead;
            _shotgun = shotgun;
            _triggerSocket = triggerSocket;
            _supportSocket = supportSocket;
            _muzzle = muzzle;
            _forendSlide = forendSlide;
            _slideRest = forendSlide.localPosition;
            _pelvisRest = pelvis.localPosition;
            _torsoRest = torso.localRotation;
            _headRest = head.localRotation;
            _shotgunRest = shotgun.localPosition;
            _shotgunRestOrientation = Quaternion.Inverse(transform.rotation) * shotgun.rotation;
            _nearArm = new TwoBoneLimb(nearUpper, nearFore, nearHand, shotgun);
            _farArm = new TwoBoneLimb(farUpper, farFore, farHand, shotgun);
            _nearLeg = new TwoBoneLimb(nearThigh, nearShin, nearBoot, transform);
            _farLeg = new TwoBoneLimb(farThigh, farShin, farBoot, transform);
            _nearFootPlant = transform.InverseTransformPoint(nearBoot.position);
            _farFootPlant = transform.InverseTransformPoint(farBoot.position);
        }

        public void SetCombatPose(float aimDegrees, bool aiming, float recoil01, float idleSeconds, float pump01 = 0f)
        {
            ApplyPose(Mathf.Clamp(aimDegrees, _aimLimits.x, _aimLimits.y), aiming ? 0f : 1f,
                Mathf.Clamp01(recoil01), idleSeconds, Mathf.Clamp01(pump01));
        }

        public void SampleLoop(float seconds)
        {
            float t = Mathf.Repeat(seconds, LoopDuration);
            float idle = 1f - Ease(0.65f, 2.4f, t) + Ease(6.65f, 7.95f, t);
            float sweep = 8f * Ease(2.4f, 3.25f, t) - 24f * Ease(3.25f, 4.65f, t)
                + 16f * Ease(4.65f, 5.6f, t);
            float shot = t - PreviewShot;
            float kick = shot < 0f ? Ease(-0.08f, 0f, shot) : Recovery(shot);
            ApplyPose(sweep, idle, kick, t, Stroke(shot));
        }

        private void ApplyPose(float aim, float idle, float kick, float seconds, float pump)
        {
            float breath = idle * Mathf.Sin(Mathf.PI * 0.5f * seconds);
            float pitch = Mathf.Lerp(aim, _restAngle, idle) + 0.65f * breath;
            _pelvis.localPosition = _pelvisRest + Vector3.up * (0.002f * breath - 0.003f * idle);
            _torso.localRotation = _torsoRest * Rotation(_torsoKick * kick + 0.8f * breath);
            _head.localRotation = _headRest * Rotation(_headKick * kick + 0.16f * pitch - 0.3f * breath);

            Sprite expression = idle < 0.5f || kick > 0f ? _firingHead : _idleHead;
            if (_face.sprite != expression)
                _face.sprite = expression;

            // Counter the shoulder rock so the bore stays on the flash line.
            _shotgun.rotation = transform.rotation * _shotgunRestOrientation * Rotation(pitch);
            _shotgun.localPosition = _shotgunRest;
            _shotgun.position -= _shotgun.TransformVector(Vector3.right * (_kickDistance * kick));
            _forendSlide.localPosition = _slideRest + Vector3.left * (_slideDistance * pump);

            _nearArm.Solve(_triggerSocket.position, _triggerSocket.rotation);
            _farArm.Solve(_supportSocket.position, _supportSocket.rotation);
            _nearLeg.Solve(transform.TransformPoint(_nearFootPlant), transform.rotation);
            _farLeg.Solve(transform.TransformPoint(_farFootPlant), transform.rotation);
        }

        internal static float Recovery(float shot) => 1f - Ease(0f, RecoveryDuration, shot);
        internal static float Stroke(float shot) => Ease(PumpStart, PumpBack, shot) - Ease(PumpBack, ShotDuration, shot);
        private static float Ease(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
        private static Quaternion Rotation(float degrees) => Quaternion.AngleAxis(degrees, Vector3.forward);
    }
}
