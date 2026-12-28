using Survive.Waves;
using UnityEngine;

namespace Survive.Shelter
{
    [RequireComponent(typeof(Camera))]
    public sealed class KajFraming : MonoBehaviour
    {
        [Header("Building silhouette in world space")]
        [SerializeField] private Rect _building = new Rect(-8.78f, -3.51f, 7.6f, 8.27f);
        [SerializeField, Range(.1f, 1f)] private float _dayWidth = .56f;
        [SerializeField, Min(0)] private float _streetLength = 10f;
        [SerializeField, Min(0)] private float _transitionSeconds = .3f;

        [Header("Combat snapshot from the design scene builder")]
        [SerializeField] private FirstWaveCombat _combat;
        [SerializeField] private Transform _ground;
        [SerializeField] private Transform _upstairs;
        [SerializeField] private Transform _stop;
        [SerializeField] private Vector2 _aimOffset;
        [SerializeField, Min(0)] private float _range;

        private Camera _camera;
        private Vector3 _startPosition;
        private float _startSize;
        private float _progress;
        private Material _lineMaterial;
        private LineRenderer _groundLine;
        private LineRenderer _upstairsLine;

        public Color GroundColor = new Color(1f, .76f, .26f);
        public Color UpperColor = new Color(.34f, .91f, 1f);
        public bool IsWide { get; private set; }

        public void Configure(FirstWaveCombat combat, Transform ground, Transform upstairs,
            Transform stop, Vector2 aimOffset, float range)
        {
            _combat = combat;
            _ground = ground;
            _upstairs = upstairs;
            _stop = stop;
            _aimOffset = aimOffset;
            _range = range;
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _progress = 1f;
            ApplyFrame();
        }

        public void Show(bool wide, bool ranges)
        {
            if (IsWide != wide)
            {
                IsWide = wide;
                _startPosition = transform.position;
                _startSize = GetComponent<Camera>().orthographicSize;
                _progress = 0f;
            }

            if (ranges && _lineMaterial == null)
            {
                _lineMaterial = new Material(Shader.Find("Sprites/Default"));
                _groundLine = CreateLine("Ground reach", GroundColor);
                _upstairsLine = CreateLine("Upstairs reach", UpperColor);
            }
            if (_lineMaterial == null)
                return;

            Draw(_groundLine, _ground, ranges && _combat.GroundDefenderId != null, -.22f);
            Draw(_upstairsLine, _upstairs, ranges && _combat.UpstairsDefenderId != null, -.06f);
        }

        private void Update()
        {
            _progress = _transitionSeconds > 0f
                ? Mathf.Min(1f, _progress + Time.unscaledDeltaTime / _transitionSeconds)
                : 1f;
            ApplyFrame();
        }

        private void ApplyFrame()
        {
            const float gutter = .02f;
            float minWidth = IsWide
                ? (_combat.Barricade.transform.position.x + _streetLength - _building.xMin) / (1f - gutter)
                : _building.width / (_dayWidth - 2f * gutter);
            float bottom = IsWide ? .10f : .04f;
            float height = Mathf.Max(_building.height / (.88f - bottom), minWidth / _camera.aspect);
            float width = height * _camera.aspect;
            float x = IsWide
                ? _building.xMin + (.5f - gutter) * width
                : _building.center.x + (.5f - _dayWidth * .5f) * width;
            float y = _building.yMin + (.5f - bottom) * height;
            float blend = Mathf.SmoothStep(0f, 1f, _progress);
            transform.position = Vector3.Lerp(_startPosition, new Vector3(x, y, transform.position.z), blend);
            _camera.orthographicSize = Mathf.Lerp(_startSize, height * .5f, blend);
        }

        private LineRenderer CreateLine(string label, Color color)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = _lineMaterial;
            line.sortingOrder = 20;
            line.startColor = line.endColor = color;
            line.widthMultiplier = .045f;
            line.positionCount = 3;
            return line;
        }

        private void Draw(LineRenderer line, Transform pivot, bool occupied, float offset)
        {
            line.enabled = false;
            if (!occupied)
                return;

            // Combat measures pivot to aim point. Project that circle onto the walker's lane.
            Vector3 aim = _stop.TransformPoint(_aimOffset);
            float dy = aim.y - pivot.position.y;
            float horizontalSquared = _range * _range - dy * dy;
            if (horizontalSquared < 0f)
                return;
            float end = pivot.position.x + Mathf.Sqrt(horizontalSquared) - (aim.x - _stop.position.x);
            if (end < _stop.position.x)
                return;

            float y = _stop.position.y + offset;
            line.SetPosition(0, new Vector3(_stop.position.x, y));
            line.SetPosition(1, new Vector3(end, y));
            line.SetPosition(2, new Vector3(end, y + .12f));
            line.enabled = true;
        }

        private void OnDestroy()
        {
            if (_lineMaterial != null)
                Destroy(_lineMaterial);
        }
    }
}
