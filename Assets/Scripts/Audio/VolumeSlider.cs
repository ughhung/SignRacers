using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.Audio
{
    /// <summary>Put on a Slider (0 to 1). It shows and changes the saved music or sound volume.</summary>
    [RequireComponent(typeof(Slider))]
    public class VolumeSlider : MonoBehaviour
    {
        [Tooltip("On = the music volume. Off = the sound effects volume.")]
        [SerializeField] private bool music;

        private void Awake()
        {
            var slider = GetComponent<Slider>();
            slider.SetValueWithoutNotify(music ? AudioManager.MusicVolume : AudioManager.SfxVolume);
            slider.onValueChanged.AddListener(value =>
            {
                if (music) AudioManager.MusicVolume = value;
                else AudioManager.SfxVolume = value;
            });
        }
    }
}
