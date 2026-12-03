using UnityEngine;

namespace SignRacers.Audio
{
    /// <summary>
    /// Every sound in the game, in one place. Drag a clip into a slot; a slot left empty is simply silent.
    /// Lives at Assets/Resources/SoundBank.asset (made by Sign Racers > Create Sound Bank).
    /// </summary>
    [CreateAssetMenu(menuName = "Sign Racers/Sound Bank")]
    public class SoundBank : ScriptableObject
    {
        [Header("Music (loops)")]
        public AudioClip menuMusic;
        public AudioClip raceMusic;

        [Header("Race")]
        public AudioClip countdownTick;
        public AudioClip go;

        [Header("Signing")]
        public AudioClip correct;
        public AudioClip wrong;

        [Header("Boosts and items")]
        public AudioClip boost;
        public AudioClip superBoost;
        public AudioClip slowOthers;
        public AudioClip shield;
        public AudioClip shot;
        public AudioClip magnet;
        public AudioClip mysteryBox;
    }
}
