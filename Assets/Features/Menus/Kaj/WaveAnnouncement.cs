using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Survive.Menus
{
    internal sealed class WaveAnnouncement
    {
        private const float FadeInFraction = .1f;
        private const float FadeOutFraction = .15f;
        private readonly RectTransform _strip;
        private readonly CanvasGroup _group;
        private readonly TMP_Text _label;
        private int _wave;

        public WaveAnnouncement(Transform parent, KajTheme theme, TMP_Text phase)
        {
            _strip = CreateRect("Wave announcement", parent, 390, 66);
            _strip.gameObject.SetActive(false);
            _strip.anchorMin = _strip.anchorMax = new Vector2(.5f, .89f);
            _group = _strip.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = _group.interactable = false;
            _strip.gameObject.AddComponent<PanelPlate>().Style(
                theme.Panel, theme.Ink, theme.Brass, 14, theme.Border);

            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    var stripe = CreateRect("Warning stripe", _strip, 7, 28);
                    stripe.anchoredPosition = new Vector2(side * (144 + i * 13), 0);
                    stripe.localRotation = Quaternion.Euler(0, 0, side * 22);
                    var graphic = stripe.gameObject.AddComponent<Image>();
                    graphic.raycastTarget = false;
                    graphic.color = Color.Lerp(theme.Gold, theme.Brass, i * .5f);
                }
            }

            _label = Object.Instantiate(phase, _strip, false);
            _label.name = "Message";
            var rect = _label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(260, 62);
            _label.color = theme.Paper;
            _label.alignment = TextAlignmentOptions.Center;
            _label.raycastTarget = false;
            _label.enableWordWrapping = false;
            _label.enableAutoSizing = true;
            _label.fontSizeMin = 22;
            _label.fontSizeMax = 34 * theme.TypeScale;
        }

        private static RectTransform CreateRect(string name, Transform parent, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        public void Update(int wave, float progress)
        {
            if (progress >= 1f)
            {
                if (_strip.gameObject.activeSelf) _strip.gameObject.SetActive(false);
                return;
            }

            if (wave != _wave)
            {
                _wave = wave;
                _label.text = KajDesk.Fa($"موج {wave} در راه است");
            }

            if (!_strip.gameObject.activeSelf) _strip.gameObject.SetActive(true);
            float enter = Mathf.SmoothStep(0, 1, progress / FadeInFraction);
            float exit = Mathf.SmoothStep(0, 1, (progress - 1 + FadeOutFraction) / FadeOutFraction);
            _group.alpha = enter * (1 - exit);
            _strip.anchoredPosition = new Vector2(0, -36 - 14 * enter + 10 * exit);
        }
    }
}
