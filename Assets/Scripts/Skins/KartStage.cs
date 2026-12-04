using UnityEngine;

namespace SignRacers.Skins
{
    /// <summary>
    /// A small photo studio for a kart: a turntable with a plinth, a light and a camera (the KartStage prefab, built by
    /// Sign Racers > Build Kart Stage Prefab). Open the prefab to move the camera, change the light or resize the plinth.
    /// The camera starts switched off: whoever uses the stage points it at a Render Texture and switches it on.
    /// </summary>
    public class KartStage : MonoBehaviour
    {
        [Tooltip("The kart skin is placed under this and spun.")]
        [SerializeField] private Transform turntable;
        [SerializeField] private Camera studioCamera;

        public Transform Turntable => turntable;
        public Camera StudioCamera => studioCamera;
    }
}
