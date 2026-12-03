using SignRacers.Events;
using SignRacers.Kart;
using SignRacers.Race;
using UnityEngine;

namespace SignRacers.Audio
{
    /// <summary>
    /// The one audio player. It is created before the first scene and never destroyed, so music carries on across scene changes.
    /// Menu music plays everywhere (menu, locker, lobby, vote, review) except the race itself, which has its own music.
    /// Switching music fades out, then in. Music and sound volumes are saved on the device.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const string MusicKey = "SignRacers.MusicVolume", SfxKey = "SignRacers.SfxVolume";
        private const float FadeSeconds = 0.6f;

        public static AudioManager Instance { get; private set; }
        public static SoundBank Bank { get; private set; }

        private static float musicVolume = -1f, sfxVolume = -1f;

        public static float MusicVolume
        {
            get { if (musicVolume < 0f) musicVolume = PlayerPrefs.GetFloat(MusicKey, 0.7f); return musicVolume; }
            set { musicVolume = value; PlayerPrefs.SetFloat(MusicKey, value); }
        }

        public static float SfxVolume
        {
            get { if (sfxVolume < 0f) sfxVolume = PlayerPrefs.GetFloat(SfxKey, 1f); return sfxVolume; }
            set { sfxVolume = value; PlayerPrefs.SetFloat(SfxKey, value); }
        }

        private AudioSource music, sfx;
        private RaceState lastState;
        private int lastNumber;
        private int lastItems;
        private float fade = 1f; // 0 = music faded out, 1 = full

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            Bank = Resources.Load<SoundBank>("SoundBank");
            if (Bank == null) return; // no bank made yet: the game is simply silent
            var go = new GameObject("AudioManager", typeof(AudioManager));
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            Instance = this;
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
        }

        /// <summary>Plays a one-shot sound at the saved sound volume. An empty slot (null) is silent.</summary>
        public static void Sfx(AudioClip clip)
        {
            if (Instance != null && clip != null) Instance.sfx.PlayOneShot(clip, SfxVolume);
        }

        private static bool RaceMusicWanted()
        {
            var race = RaceManager.Instance;
            if (race == null) return false;
            switch (race.State)
            {
                case RaceState.Waiting:
                case RaceState.Countdown:
                case RaceState.Racing:
                case RaceState.Finished:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Countdown tick on each number, and GO when the countdown ends.</summary>
        private void PlayRaceCues(RaceManager race)
        {
            if (race.State == RaceState.Countdown)
            {
                int number = race.CountdownNumber;
                if (number > 0 && number != lastNumber) Sfx(Bank.countdownTick);
                lastNumber = number;
            }
            else lastNumber = 0;

            if (lastState == RaceState.Countdown && race.State == RaceState.Racing) Sfx(Bank.go);
            lastState = race.State;
        }

        /// <summary>The sound for an item the local player has just used.</summary>
        public static void ItemUsed(ItemType item)
        {
            if (Bank == null) return;
            switch (item)
            {
                case ItemType.SuperBoost: Sfx(Bank.superBoost); break;
                case ItemType.SlowOthers: Sfx(Bank.slowOthers); break;
                case ItemType.Shield: Sfx(Bank.shield); break;
                case ItemType.Shot: Sfx(Bank.shot); break;
                case ItemType.Magnet: Sfx(Bank.magnet); break;
            }
        }

        /// <summary>Mystery box pickup: the local kart's item count went up.</summary>
        private void PlayPickupCue()
        {
            int items = 0;
            foreach (var kart in KartPathFollower.All)
            {
                if (kart.IsBot || !kart.HasStateAuthority) continue;
                items = kart.ItemCount;
                break;
            }
            if (items > lastItems) Sfx(Bank.mysteryBox);
            lastItems = items;
        }

        private void Update()
        {
            if (RaceManager.Instance != null)
            {
                PlayRaceCues(RaceManager.Instance);
                PlayPickupCue();
            }
            AudioClip wanted = RaceMusicWanted() ? Bank.raceMusic : Bank.menuMusic;

            if (music.clip != wanted)
            {
                fade = Mathf.MoveTowards(fade, 0f, Time.unscaledDeltaTime / FadeSeconds);
                if (fade <= 0f)
                {
                    music.clip = wanted;
                    if (wanted != null) music.Play(); else music.Stop();
                }
            }
            else fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime / FadeSeconds);

            music.volume = fade * MusicVolume;
        }
    }
}
