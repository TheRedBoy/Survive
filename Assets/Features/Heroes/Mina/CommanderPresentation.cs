using UnityEngine;
using UnityEngine.Rendering;

namespace Survive.Heroes
{
    [DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
    public sealed class CommanderPresentation : MonoBehaviour
    {
        [SerializeField, Min(.01f)] private float _breathPeriod = 3.4f;
        [SerializeField, Min(.01f)] private float _raiseSeconds = .34f;
        [SerializeField, Min(.01f)] private float _speakSeconds = .82f;
        [SerializeField, Min(.01f)] private float _lowerSeconds = .48f;

        private SpriteRenderer _visual;
        private MeshRenderer _body;
        private MinaPose _pose;
        private float _elapsed;
        private float _lift;
        private float _untilLower;

        public bool IsCalling => _untilLower > 0f || _lift > 0f;

        private void Awake()
        {
            _visual = GetComponent<SpriteRenderer>();
            if (!_visual.sprite)
                return;

            _pose = new MinaPose(_visual.sprite);
            var body = new GameObject("Mina Pose") { layer = gameObject.layer };
            body.transform.SetParent(transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = _pose.Mesh;
            _body = body.AddComponent<MeshRenderer>();
            _body.shadowCastingMode = ShadowCastingMode.Off;
            _body.receiveShadows = false;
            _body.sortingLayerID = _visual.sortingLayerID;
            _body.sortingOrder = _visual.sortingOrder;
            _body.sharedMaterial = _visual.sharedMaterial;
            var properties = new MaterialPropertyBlock();
            properties.SetTexture("_MainTex", _visual.sprite.texture);
            properties.SetColor("_RendererColor", _visual.color);
            properties.SetVector("_Flip", new Vector4(_visual.flipX ? -1 : 1, _visual.flipY ? -1 : 1, 1, 1));
            _body.SetPropertyBlock(properties);
        }

        private void OnEnable()
        {
            if (!_body)
                return;

            _visual.enabled = false;
            _body.enabled = true;
            _elapsed = _lift = _untilLower = 0f;
            Advance(0f);
        }

        private void OnDisable()
        {
            if (_body)
                _body.enabled = false;
            if (_visual)
                _visual.enabled = true;
        }

        private void OnDestroy()
        {
            if (_pose == null)
                return;

            if (Application.isPlaying)
            {
                Destroy(_pose.Mesh);
                if (_body)
                    Destroy(_body.gameObject);
            }
            else
            {
                DestroyImmediate(_pose.Mesh);
                if (_body)
                    DestroyImmediate(_body.gameObject);
            }
            _pose = null;
        }

        public void TriggerCommandCall()
        {
            if (isActiveAndEnabled && _pose != null)
                _untilLower = (1f - _lift) * _raiseSeconds + _speakSeconds;
        }

        private void Update()
        {
            if (_pose != null && Time.deltaTime > 0f)
                Advance(Time.deltaTime);
        }

        private void Advance(float seconds)
        {
            _elapsed += seconds;
            // Keep the current arm position on repeat calls and carry any excess time into the descent.
            float raising = Mathf.Min(seconds, _untilLower);
            _untilLower -= raising;
            _lift = Mathf.Min(1f, _lift + raising / _raiseSeconds);
            _lift = Mathf.Max(0f, _lift - (seconds - raising) / _lowerSeconds);

            float lift = Mathf.SmoothStep(0f, 1f, _lift);
            float breath = Mathf.Sin(_elapsed * (2f * Mathf.PI / _breathPeriod));
            float nod = lift * lift * (.7f * Mathf.Sin(_elapsed * 13f) + .3f * Mathf.Sin(_elapsed * 21f));
            _pose.Sample(lift, breath, nod);
        }
    }
}
