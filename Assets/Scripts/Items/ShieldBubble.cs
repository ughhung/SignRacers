using SignRacers.Kart;
using UnityEngine;

namespace SignRacers.Items
{
    /// <summary>
    /// The see-through bubble around a kart while its Shield is up. It lives on a child of the kart prefab
    /// (made by Sign Racers > Add Shield Bubble To Kart Prefab). Everyone sees it, because the shield state is shared.
    /// It pulses gently, and blinks for the last couple of seconds so you know it is about to run out.
    /// Move or resize the ShieldBubble object in the prefab to fit the kart.
    /// </summary>
    public class ShieldBubble : MonoBehaviour
    {
        [SerializeField] private KartPathFollower kart;
        [SerializeField] private Renderer bubble;
        [Tooltip("How much the bubble swells and shrinks (0.04 = 4%).")]
        [SerializeField] private float pulse = 0.04f;
        [Tooltip("The bubble blinks during the last this-many seconds.")]
        [SerializeField] private float blinkSeconds = 2f;

        private Vector3 baseScale;

        private void Awake()
        {
            if (kart == null) kart = GetComponentInParent<KartPathFollower>();
            if (bubble == null) bubble = GetComponent<Renderer>();
            baseScale = transform.localScale;
            if (bubble != null) bubble.enabled = false;
        }

        private void Update()
        {
            if (kart == null || bubble == null) return;

            bool on = kart.IsShielded;
            if (on && kart.ShieldLeft < blinkSeconds) on = Mathf.FloorToInt(Time.time * 8f) % 2 == 0;
            if (bubble.enabled != on) bubble.enabled = on;
            if (on) transform.localScale = baseScale * (1f + pulse * Mathf.Sin(Time.time * 6f));
        }
    }
}
