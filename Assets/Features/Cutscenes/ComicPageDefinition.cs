using System;
using TMPro;
using UnityEngine;

namespace Survive.Cutscenes
{
    [CreateAssetMenu(menuName = "Survive/Comic Page")]
    public sealed class ComicPageDefinition : ScriptableObject
    {
        public Sprite Art;
        public Vector2Int Pixels;
        public double Duration;
        public AudioClip MasterAudioClip;
        public TMP_FontAsset Font;
        public ComicTimeline Timeline;
        public Rect[] Panels;
        public Overlay[] Overlays;

        [Serializable]
        public sealed class Overlay
        {
            public int Panel;
            public bool BelowShade;
            public Sprite Background;
            public Vector2 Anchor;
            public Vector2 TextCenter;
            public float FontSize;
            [TextArea] public string Text;
            public OverlayTiming Timing;
            public AudioClip VoiceOverride;
        }
    }
}
