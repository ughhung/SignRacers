using UnityEngine;
using UnityEngine.EventSystems;

namespace SignRacers.UI
{
    /// <summary>
    /// The on-screen steering stick. Drag the knob left or right and the kart's line slides that way; let go and the knob springs back to the middle.
    /// Only the sideways part counts (the knob can move up and down for looks, but that steers nothing).
    /// SphereKartController reads SteerJoystick.Value (-1 = full left, 0 = middle, 1 = full right).
    /// Put it on the round base image (the builder makes it: Sign Racers > Add Steer Joystick To HUD). The base Image must have Raycast Target ticked.
    /// </summary>
    public class SteerJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        /// <summary>The steer the player is asking for, -1 to 1. 0 when nobody is touching the stick.</summary>
        public static float Value { get; private set; }

        [Tooltip("The round knob that moves. It must be a child of this object, centred.")]
        [SerializeField] private RectTransform knob;

        private RectTransform area;
        private int activePointer = int.MinValue;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Value = 0f;

        private void Awake() => area = (RectTransform)transform;

        private void OnDisable() => Release();

        public void OnPointerDown(PointerEventData e)
        {
            if (activePointer != int.MinValue) return; // already held by another finger
            activePointer = e.pointerId;
            Move(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId == activePointer) Move(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId == activePointer) Release();
        }

        private void Move(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out Vector2 local);

            // The point is measured from the base's pivot, which is its bottom-left corner, so measure from its middle instead.
            local -= area.rect.center;

            // The knob can travel until its edge touches the edge of the base.
            float radius = Mathf.Max(1f, (area.rect.width - knob.rect.width) * 0.5f);
            Vector2 offset = Vector2.ClampMagnitude(local, radius);
            knob.anchoredPosition = offset;
            Value = Mathf.Clamp(offset.x / radius, -1f, 1f);
        }

        private void Release()
        {
            activePointer = int.MinValue;
            Value = 0f;
            knob.anchoredPosition = Vector2.zero;
        }
    }
}

namespace SignRacers.Kart
{
    /// <summary>
    /// Where the player's steering comes from: the on-screen steer stick (SteerJoystick above).
    /// -1 is full left, 1 is full right, 0 when the stick is not touched. Touching the rest of the screen no longer steers.
    /// </summary>
    public static class SteeringInput
    {
        public static float Read() => SignRacers.UI.SteerJoystick.Value;
    }
}
