using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.UI
{
    /// <summary>
    /// One row on the Settings page. Drop your icon into "Icon Sprite" (Inspector, on the row).
    /// Until a sprite is there, a coloured badge with a letter is shown instead.
    /// </summary>
    public class SettingsRow : MonoBehaviour
    {
        [Tooltip("Drop the row's icon here (for example icon_tutorial from Assets/Art/UI). Empty = default badge.")]
        [SerializeField] private Sprite iconSprite;
        [SerializeField] private Image icon, badge;
        [SerializeField] private TMP_Text glyph, label, value;

        public TMP_Text Value => value;

        public void SetGlyph(string text)
        {
            if (glyph != null) glyph.text = text;
        }

        private void Awake() => Apply();
        private void OnValidate() => Apply();

        private void Apply()
        {
            bool has = iconSprite != null;
            if (icon != null) { icon.sprite = iconSprite; icon.enabled = has; }
            if (badge != null) badge.enabled = !has;
            if (glyph != null) glyph.enabled = !has;
        }
    }
}
