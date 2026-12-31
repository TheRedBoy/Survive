using UnityEngine;

namespace Survive.Shelter
{
    [DisallowMultipleComponent]
    public sealed class ShelterBackdrop : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _dayRenderer;
        [SerializeField] private SpriteRenderer _nightRenderer;
        [SerializeField] private Color _dayTint = new Color(0.95f, 0.96f, 0.98f, 1f);
        [SerializeField] private Color _nightTint = Color.white;
        [SerializeField, Min(0f)] private float _transitionSeconds = 0.35f;
        [SerializeField] private float _curbY = -3.55f;

        private float _targetBlend;
        private float _nightBlend;

        public SpriteRenderer DayRenderer => _dayRenderer;
        public SpriteRenderer NightRenderer => _nightRenderer;
        public float NightBlend => _nightBlend;
        public bool IsNight => _targetBlend > 0.5f;

        public void Configure(SpriteRenderer dayRenderer, SpriteRenderer nightRenderer)
        {
            _dayRenderer = dayRenderer;
            _nightRenderer = nightRenderer;
            ApplyTint();
        }

        public void SetNight(bool night, bool immediate = false)
        {
            _targetBlend = night ? 1f : 0f;
            if (immediate || _transitionSeconds <= 0f)
                _nightBlend = _targetBlend;
            ApplyTint();
        }

        private void Update()
        {
            if (Mathf.Approximately(_nightBlend, _targetBlend))
                return;

            float step = _transitionSeconds > 0f ? Time.unscaledDeltaTime / _transitionSeconds : 1f;
            _nightBlend = Mathf.MoveTowards(_nightBlend, _targetBlend, step);
            ApplyTint();
        }

        public void FitToCamera(Camera camera, float leftAnchorX)
        {
            if (camera == null || _dayRenderer == null || _dayRenderer.sprite == null)
                return;

            Sprite sprite = _dayRenderer.sprite;
            float ppu = sprite.pixelsPerUnit;
            if (ppu <= 0f)
                return;

            float camHalfH = camera.orthographicSize;
            float camHalfW = camHalfH * camera.aspect;
            Vector3 camPos = camera.transform.position;
            float camLeft = camPos.x - camHalfW;
            float camRight = camPos.x + camHalfW;
            float camBottom = camPos.y - camHalfH;
            float camTop = camPos.y + camHalfH;

            float pivotX = Mathf.Min(leftAnchorX, camLeft);
            float spriteWidth = sprite.rect.width / ppu;
            float belowCurb = sprite.pivot.y / ppu;
            float aboveCurb = (sprite.rect.height - sprite.pivot.y) / ppu;

            float scale = 1f;
            if (spriteWidth > 0f)
                scale = Mathf.Max(scale, (camRight - pivotX) / spriteWidth);
            if (aboveCurb > 0f)
                scale = Mathf.Max(scale, (camTop - _curbY) / aboveCurb);
            if (belowCurb > 0f)
                scale = Mathf.Max(scale, (_curbY - camBottom) / belowCurb);

            transform.position = new Vector3(pivotX, _curbY, 0f);
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        private void ApplyTint()
        {
            if (_dayRenderer != null)
                _dayRenderer.color = _dayTint;
            if (_nightRenderer != null)
            {
                Color color = _nightTint;
                color.a *= _nightBlend;
                _nightRenderer.color = color;
            }
        }
    }
}
