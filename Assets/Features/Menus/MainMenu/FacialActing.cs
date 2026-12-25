using System;
using UnityEngine;

namespace Survive.Menus
{
    public enum VoiceEmotion
    {
        Neutral, Determined, Confused, Alarmed, Angry, Frustrated, Urgent,
        Calm, Sad, Scared, Shocked, Crying
    }

    [Serializable]
    public sealed class FacialActing
    {
        [SerializeField, Range(0f, 1f), Tooltip("Fraction of the pose reserved for emphasized syllables.")]
        private float _emphasisWeight = .26f;

        [Header("X lift, Y furrow (0–1), Z asymmetry, W eye widening")]
        [SerializeField] private Vector4 _determined = new Vector4(-.38f, .52f, 0f, -.34f);
        [SerializeField] private Vector4 _confused = new Vector4(.24f, .28f, .9f, .12f);
        [SerializeField] private Vector4 _alarmed = new Vector4(.78f, .18f, .08f, .85f);
        [SerializeField] private Vector4 _angry = new Vector4(-.78f, 1f, -.12f, -.55f);
        [SerializeField] private Vector4 _frustrated = new Vector4(-.32f, .8f, .42f, -.68f);
        [SerializeField] private Vector4 _urgent = new Vector4(.08f, .77f, .12f, .48f);
        [SerializeField] private Vector4 _calm = new Vector4(.12f, 0f, 0f, -.16f);
        [SerializeField] private Vector4 _sad = new Vector4(.35f, .48f, -.1f, -.4f);
        [SerializeField] private Vector4 _scared = new Vector4(.7f, .62f, -.18f, .66f);
        [SerializeField] private Vector4 _shocked = new Vector4(1f, 0f, 0f, 1f);
        [SerializeField] private Vector4 _crying = new Vector4(.5f, .84f, -.15f, -.95f);

        public Vector4 Evaluate(VoiceEmotion emotion, float intensity, float emphasis)
        {
            Vector4 pose = emotion switch
            {
                VoiceEmotion.Determined => _determined,
                VoiceEmotion.Confused => _confused,
                VoiceEmotion.Alarmed => _alarmed,
                VoiceEmotion.Angry => _angry,
                VoiceEmotion.Frustrated => _frustrated,
                VoiceEmotion.Urgent => _urgent,
                VoiceEmotion.Calm => _calm,
                VoiceEmotion.Sad => _sad,
                VoiceEmotion.Scared => _scared,
                VoiceEmotion.Shocked => _shocked,
                VoiceEmotion.Crying => _crying,
                _ => Vector4.zero
            };

            pose.x = Mathf.Clamp(pose.x, -1f, 1f);
            pose.y = Mathf.Clamp01(pose.y);
            pose.z = Mathf.Clamp(pose.z, -1f, 1f);
            pose.w = Mathf.Clamp(pose.w, -1f, 1f);
            float strength = Mathf.Lerp(1f - Mathf.Clamp01(_emphasisWeight), 1f, emphasis);
            return pose * (Mathf.Clamp01(intensity) * strength);
        }
    }
}
