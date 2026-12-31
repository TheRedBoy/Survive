using Survive.Waves;
using UnityEngine;

namespace Survive.Shelter
{
    [RequireComponent(typeof(Camera))]
    public sealed class KajFraming : MonoBehaviour
    {
        private Rect _building;
        [SerializeField, Range(.1f, 1f)] private float _dayWidth = .56f;
        [SerializeField, Min(0)] private float _streetLength = 8.5f;
        [SerializeField, Min(0)] private float _transitionSeconds = .3f;

        [SerializeField] private ShelterShellView _shell;
        [SerializeField] private FirstWaveCombat _combat;
        [SerializeField] private float _laneOffset = -.22f;
        [SerializeField] private float _laneSpacing = .12f;
        private Camera _camera;
        private Vector3 _startPosition;
        private float _startSize;
        private float _progress;
        private Material _lineMaterial;
        private LineRenderer[] _lines;

        public Color GroundColor = new Color(1f, .76f, .26f);
        public Color UpperColor = new Color(.34f, .91f, 1f);
        public bool IsWide { get; private set; }

        public void Configure(FirstWaveCombat combat, ShelterShellView shell)
        {
            _combat = combat;
            _shell = shell;
        }

        private void Awake()
        {
            var bounds = _shell.Bounds;
            _building = new Rect(bounds.min, bounds.size);
            _camera = GetComponent<Camera>();
            _progress = 1f;
            _shell?.Backdrop?.SetNight(false, immediate: true);
            ApplyFrame();
        }

        public void SetNight(bool night, bool immediate = false) =>
            _shell?.Backdrop?.SetNight(night, immediate);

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
                _lines = new LineRenderer[_combat.Posts.Count];
                for (int i = 0; i < _lines.Length; i++)
                    _lines[i] = CreateLine(_combat.Posts[i].SlotId, i == 0 ? GroundColor : UpperColor);
            }
            if (_lines == null) return;
            for (int i = 0; i < _lines.Length; i++)
            {
                var post = _combat.Posts[i];
                Draw(_lines[i], post.ShotOrigin, ranges && post.Occupied, _laneOffset + i * _laneSpacing);
            }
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
            const float dayGutter = .02f;
            float minWidth = IsWide
                ? (_combat.Barricade.transform.position.x + _streetLength - _building.xMin)
                : _building.width / (_dayWidth - 2f * dayGutter);
            float bottom = IsWide ? .10f : .04f;
            float height = Mathf.Max(_building.height / (.88f - bottom), minWidth / _camera.aspect);
            float width = height * _camera.aspect;
            float x = IsWide
                ? _building.xMin + .5f * width
                : _building.center.x + (.5f - _dayWidth * .5f) * width;
            float y = _building.yMin + (.5f - bottom) * height;
            float blend = Mathf.SmoothStep(0f, 1f, _progress);
            transform.position = Vector3.Lerp(_startPosition, new Vector3(x, y, transform.position.z), blend);
            _camera.orthographicSize = Mathf.Lerp(_startSize, height * .5f, blend);
            _shell?.Backdrop?.FitToCamera(_camera, _building.xMin);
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

        private void Draw(LineRenderer line, Vector2 pivot, bool occupied, float offset)
        {
            line.enabled = false;
            if (!occupied)
                return;

            // Combat measures pivot to aim point. Project that circle onto the walker's lane.
            var stop = _combat.AttackSlots[0];
            Vector3 aim = stop.position + (Vector3)_combat.AimOffset;
            float dy = aim.y - pivot.y;
            float horizontalSquared = _combat.Range * _combat.Range - dy * dy;
            if (horizontalSquared < 0f)
                return;
            float end = pivot.x + Mathf.Sqrt(horizontalSquared) - (aim.x - stop.position.x);
            if (end < stop.position.x)
                return;

            float y = stop.position.y + offset;
            line.SetPosition(0, new Vector3(stop.position.x, y));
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
