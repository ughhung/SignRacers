using UnityEngine;
using UnityEngine.EventSystems;

namespace SignRacers.Skins
{
    /// <summary>
    /// Lets the player turn the Locker's kart by dragging anywhere on the screen. Put it on a full-screen transparent
    /// Image that sits BEHIND the buttons, so taps on the buttons still work (the Locker builder makes it: "TouchArea").
    /// Drag sideways to turn the kart. A quick flick keeps it turning for a moment. When nobody is touching it,
    /// it turns slowly by itself, starting a couple of seconds after the last touch.
    /// </summary>
    public class KartDragRotate : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Tooltip("The Turntable. The previewed skin is a child of it.")]
        [SerializeField] private Transform target;
        [Tooltip("Degrees per second of the slow turn when nobody is touching it. 0 = stay still.")]
        [SerializeField] private float idleSpeed = 20f;
        [Tooltip("Degrees the kart turns for each pixel of drag.")]
        [SerializeField] private float degreesPerPixel = 0.2f;
        [Tooltip("How quickly a flick slows down (higher stops sooner).")]
        [SerializeField] private float friction = 4f;
        [Tooltip("Seconds after letting go before the slow turn starts again.")]
        [SerializeField] private float idleDelay = 2f;

        private float flick;       // degrees per second left over from the last drag
        private float idleAfter;   // Time.time when the slow turn may resume
        private bool dragging;

        public void OnBeginDrag(PointerEventData e)
        {
            dragging = true;
            flick = 0f;
        }

        public void OnDrag(PointerEventData e)
        {
            if (target == null) return;
            // Dragging right moves the near side of the kart to the right, which is a negative turn about Y.
            float angle = -e.delta.x * degreesPerPixel;
            target.Rotate(0f, angle, 0f);
            flick = Mathf.Lerp(flick, angle / Mathf.Max(Time.unscaledDeltaTime, 0.001f), 0.5f);
        }

        public void OnEndDrag(PointerEventData e)
        {
            dragging = false;
            idleAfter = Time.time + idleDelay;
        }

        private void Update()
        {
            if (target == null || dragging) return;

            if (Mathf.Abs(flick) > 1f)
            {
                target.Rotate(0f, flick * Time.deltaTime, 0f);
                flick *= Mathf.Exp(-friction * Time.deltaTime);
            }
            else
            {
                flick = 0f;
                if (Time.time >= idleAfter) target.Rotate(0f, idleSpeed * Time.deltaTime, 0f);
            }
        }
    }
}
