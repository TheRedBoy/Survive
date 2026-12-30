using System;
using Survive.Shared.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Survive.Cutscenes
{
    [RequireComponent(typeof(Camera), typeof(AudioSource))]
    public sealed class ComicCutscenePlayer : MonoBehaviour
    {
        [SerializeField] private ComicPageDefinition _page;
        [SerializeField] private Button _skip;
        private Camera _camera;
        private Canvas _canvas;
        private AudioSource _master;
        private Image[] _dims;
        private CanvasGroup[] _groups;
        private AudioSource[] _voices;
        private Image[] _backgrounds;
        private double _origin;
        private bool _playing;
        private static readonly Color Matte = new Color32(14,16,22,255);
        public event Action Completed;
        public bool IsPlaying => _playing;
        public bool WasSkipped { get; private set; }

        public void Configure(ComicPageDefinition page, Button skip)
        {
            _page = page;
            _skip = skip;
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _camera.backgroundColor = Matte;
            _master = GetComponent<AudioSource>();
            _master.clip = _page.MasterAudioClip;
            if (_skip) _skip.onClick.AddListener(Skip);
            var canvas = new GameObject("Page", typeof(Canvas)).GetComponent<Canvas>();
            _canvas = canvas;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(canvas.gameObject, gameObject.scene);
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = _camera;
            var root = (RectTransform)canvas.transform;
            root.pivot = Vector2.up;
            root.sizeDelta = _page.Pixels;
            root.localScale = Vector3.one / _page.Art.pixelsPerUnit;
            Picture(root, _page.Art, _page.Pixels, (Vector2)_page.Pixels / 2);
            _dims = new Image[_page.Panels.Length];
            for (int i = 0; i < _dims.Length; i++)
            {
                Rect panel = _page.Panels[i];
                _dims[i] = Picture(root, null, panel.size, panel.center);
            }
            _groups = new CanvasGroup[_page.Overlays.Length];
            _voices = new AudioSource[_groups.Length];
            _backgrounds = new Image[_groups.Length];
            for (int i = 0; i < _groups.Length; i++)
            {
                var item = _page.Overlays[i];
                var sprite = item.Background;
                var image = Picture(root, sprite, sprite.rect.size / 2, item.Anchor);
                _backgrounds[i] = image;
                image.rectTransform.pivot = sprite.pivot / sprite.rect.size;
                if (item.BelowShade) image.transform.SetSiblingIndex(1);
                _groups[i] = image.gameObject.AddComponent<CanvasGroup>();
                AddLines(image.rectTransform, item);
                if (!item.VoiceOverride) continue;
                _master.clip = null;
                _voices[i] = gameObject.AddComponent<AudioSource>();
                _voices[i].clip = item.VoiceOverride;
            }
        }

        private void Start()
        {
            if (!_playing) Play();
        }

        private void OnDestroy()
        {
            if (_skip) _skip.onClick.RemoveListener(Skip);
            if (_canvas) Destroy(_canvas.gameObject);
        }

        private static Image Picture(RectTransform parent, Sprite sprite, Vector2 size, Vector2 position)
        {
            var image = new GameObject(sprite ? sprite.name : "Shade", typeof(Image)).GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.localPosition = new Vector3(position.x, -position.y);
            return image;
        }

        private void AddLines(RectTransform parent, ComicPageDefinition.Overlay item)
        {
            string[] lines = PersianTextShaper.Shape(item.Text).Split('\n');
            Vector2 offset = item.TextCenter - item.Anchor;
            for (int i = 0; i < lines.Length; i++)
            {
                var label = new GameObject("Line", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                label.rectTransform.SetParent(parent, false);
                label.rectTransform.sizeDelta = new Vector2(280, 40);
                label.rectTransform.localPosition = new Vector3(offset.x,
                    -offset.y - (i - (lines.Length - 1) * .5f) * item.FontSize * 1.19f);
                label.font = _page.Font;
                label.fontSize = item.FontSize * 1.04f;
                label.alignment = TextAlignmentOptions.Midline;
                label.color = new Color32(24,22,20,255);
                label.enableWordWrapping = false;
                label.raycastTarget = false;
                label.text = lines[i];
            }
        }

        public void Play()
        {
            WasSkipped = false;
            _playing = true;
            if (_skip) _skip.gameObject.SetActive(true);
            Seek(0);
        }

        public void Seek(double timeSeconds)
        {
            double t = Math.Max(0, Math.Min(_page.Duration, timeSeconds));
            EvaluateAtTime(t);
            if (!_playing) return;
            if (t >= _page.Duration) { Finish(skipped: false); return; }
            _origin = AudioSettings.dspTime - t;
            Sync(_master, t);
            for (int i = 0; i < _voices.Length; i++)
                if (_voices[i]) Sync(_voices[i], t - _page.Overlays[i].Timing.Start);
        }

        private static void Sync(AudioSource source, double offset)
        {
            source.Stop();
            if (!source.clip || offset >= source.clip.length) return;
            source.timeSamples = (int)(Math.Max(0, offset) * source.clip.frequency);
            if (offset < 0) source.PlayScheduled(AudioSettings.dspTime - offset);
            else source.Play();
        }

        private void Update()
        {
            if (!_playing) return;
            double time = AudioSettings.dspTime - _origin;
            if (time >= _page.Duration) Finish(skipped: false);
            else EvaluateAtTime(time);
        }

        public void Skip() => Finish(skipped: true);

        private void Finish(bool skipped)
        {
            if (!_playing) return;
            WasSkipped = skipped;
            _playing = false;
            _master.Stop();
            foreach (var voice in _voices) if (voice) voice.Stop();
            EvaluateAtTime(_page.Duration);
            if (_skip) _skip.gameObject.SetActive(false);
            Completed?.Invoke();
        }

        public void EvaluateAtTime(double timeSeconds)
        {
            var timeline = _page.Timeline;
            Vector3 shot = timeline.CameraAt(timeSeconds) + (Vector3)timeline.ShakeAt(timeSeconds);
            float ppu = _page.Art.pixelsPerUnit;
            Vector2 size = _page.Pixels;
            float halfHeight = Mathf.Max(size.y, size.x / _camera.aspect) / (2 * shot.z);
            _camera.orthographicSize = halfHeight / ppu;
            float halfWidth = Mathf.Min(size.x / 2, halfHeight * _camera.aspect);
            halfHeight = Mathf.Min(size.y / 2, halfHeight);
            transform.position = new Vector3(Mathf.Clamp(shot.x, halfWidth, size.x - halfWidth) / ppu,
                -Mathf.Clamp(shot.y, halfHeight, size.y - halfHeight) / ppu, -10);
            for (int i = 0; i < _dims.Length; i++)
            {
                float dim = timeline.Dim(i, timeSeconds);
                Color shade = Matte;
                shade.a = QualitySettings.activeColorSpace == ColorSpace.Linear
                    ? 1 - Mathf.Pow(1 - dim, 2.05f) : dim;
                _dims[i].color = shade;
            }
            for (int i = 0; i < _groups.Length; i++)
            {
                var item = _page.Overlays[i];
                var timing = item.Timing;
                var group = _groups[i];
                group.alpha = timing.Alpha(timeSeconds);
                if (!item.BelowShade)
                {
                    float light = 1 - .88f * timeline.Dim(item.Panel, timeSeconds);
                    _backgrounds[i].color = new Color(light, light, light);
                }
                group.transform.localScale = Vector3.one * timing.Scale(timeSeconds);
                group.transform.localPosition = new Vector3(item.Anchor.x, -item.Anchor.y - timing.OffsetY(timeSeconds));
            }
        }
    }
}
