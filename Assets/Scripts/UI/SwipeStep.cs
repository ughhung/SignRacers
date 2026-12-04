using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SignRacers.UI
{
    /// <summary>
    /// Put it on a UI object with a (transparent) Image that catches touches. A horizontal swipe raises Stepped(+1) for swipe left
    /// (next) or Stepped(-1) for swipe right (previous). It never moves anything itself: the screen decides what a step means.
    /// </summary>
    public class SwipeStep : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const float MinSwipe = 0.12f; // fraction of the screen width

        public event Action<int> Stepped;

        // The EventSystem only sends drags to objects that handle all three.
        public void OnBeginDrag(PointerEventData e) { }
        public void OnDrag(PointerEventData e) { }

        public void OnEndDrag(PointerEventData e)
        {
            Vector2 move = e.position - e.pressPosition;
            if (Mathf.Abs(move.x) < Screen.width * MinSwipe || Mathf.Abs(move.x) < Mathf.Abs(move.y)) return; // too short, or more up/down
            Stepped?.Invoke(move.x < 0f ? 1 : -1);
        }
    }
}
