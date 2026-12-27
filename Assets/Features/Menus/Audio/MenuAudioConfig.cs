using UnityEngine;

namespace Survive.Menus
{
    [CreateAssetMenu(menuName = "Survive/Menu Audio")]
    public sealed class MenuAudioConfig : ScriptableObject
    {
        [SerializeField] private VoiceLine[] _lines;
        [SerializeField] private AudioClip _press;
        [SerializeField] private AudioClip _release;
        [SerializeField] private AudioClip _street;
        [SerializeField] private AudioClip _explosion;
        [SerializeField] private AudioClip _music;

        public VoiceLine[] Lines => _lines;
        public AudioClip Press => _press;
        public AudioClip Release => _release;
        public AudioClip Street => _street;
        public AudioClip Explosion => _explosion;
        public AudioClip Music => _music;
    }
}
