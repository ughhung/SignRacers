using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SignRacers.Kart
{
    /// <summary>
    /// STAGE 1 TEST KART. A hidden rolling sphere (this object, with a Rigidbody) does the driving; the visible kart
    /// (the Model) just follows it and leans. The kart always accelerates forward by itself: there is no brake and no reverse.
    /// Steer by holding the left or right side of the screen (or the mouse in the editor, or A / D / the arrow keys).
    /// Hold a hard steer for a moment to drift; let go to get a small boost.
    /// Everything you can tune is in the Inspector, and you can change it while the game is running.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class SphereKartController : MonoBehaviour
    {
        [Header("Model (the visible kart, NOT a child of this sphere)")]
        [SerializeField] private Transform model;
        [Tooltip("How far below the sphere's centre the model sits.")]
        [SerializeField] private float modelHeightOffset = -0.5f;

        [Header("Speed")]
        [SerializeField] private float maxSpeed = 35f;
        [Tooltip("How hard the kart pushes forward until it reaches top speed.")]
        [SerializeField] private float acceleration = 20f;
        [Tooltip("Extra braking when the kart is faster than its top speed (for example after a boost ends).")]
        [SerializeField] private float overspeedDrag = 15f;

        [Header("Steering")]
        [Tooltip("Degrees per second the kart turns at full steer.")]
        [SerializeField] private float turnSpeed = 110f;
        [Tooltip("Speed at which the kart turns at full strength. Slower than this, it turns less (so it cannot spin on the spot).")]
        [SerializeField] private float speedForFullTurn = 8f;
        [Tooltip("How quickly the steering follows your finger. Higher is snappier.")]
        [SerializeField] private float steerSmoothing = 10f;

        [Header("Grip")]
        [Tooltip("How fast the kart's direction of travel catches up with the way it points. Higher = grippy, lower = slides.")]
        [SerializeField] private float grip = 7f;
        [SerializeField] private float extraGravity = 2f;

        [Header("Drift")]
        [Tooltip("Drifting is off by default. Tick this to turn it on.")]
        [SerializeField] private bool enableDrift = false;
        [Tooltip("Steer this hard (0 to 1) for a moment to start a drift.")]
        [SerializeField] private float driftSteerThreshold = 0.8f;
        [Tooltip("Seconds of hard steering before the drift starts.")]
        [SerializeField] private float driftStartDelay = 0.3f;
        [Tooltip("Only drift when going at least this fraction of top speed.")]
        [SerializeField, Range(0f, 1f)] private float driftMinSpeed = 0.5f;
        [Tooltip("Grip while drifting. Lower slides more.")]
        [SerializeField] private float driftGrip = 1.8f;
        [Tooltip("The kart turns this much harder while drifting.")]
        [SerializeField] private float driftTurnBonus = 1.3f;
        [Tooltip("Steer less than this to end the drift.")]
        [SerializeField] private float driftExitSteer = 0.35f;
        [Tooltip("A drift must last at least this long to earn a boost when it ends.")]
        [SerializeField] private float driftMinForBoost = 0.6f;
        [SerializeField] private float driftBoostMultiplier = 1.25f;
        [Tooltip("Boost seconds earned per second of drifting (capped at 1.5).")]
        [SerializeField] private float driftBoostPerSecond = 0.5f;

        [Header("Looks")]
        [SerializeField] private float leanDegrees = 12f;
        [SerializeField] private float driftSlideDegrees = 22f;
        [SerializeField] private float modelSmoothing = 14f;

        [Header("Ground")]
        [SerializeField] private float groundRayLength = 1.1f;
        [SerializeField] private LayerMask groundMask = ~0;

        [Header("Debug")]
        [SerializeField] private bool showDebugText = true;
        [Tooltip("If the kart falls below this height, put it back at the start.")]
        [SerializeField] private float respawnBelowY = -30f;
        [Tooltip("Writes the kart's speed, whether it is on the ground, and what it is touching to the Console, 4 times a second for the first 6 seconds of driving.")]
        [SerializeField] private bool logStartup = false;

        private Rigidbody rb;
        private SteeringAssist assist;
        private string touching = "";
        private float touchTime = -10f;
        private float logUntil;
        private float nextLog;
        private bool wasDriving;
        private KartPathFollower owner;
        private Vector3 startPosition;
        private Quaternion startRotation;

        private float heading;      // the direction the kart points, in degrees around the vertical axis
        private float steer;        // smoothed steering, -1 to 1
        private bool grounded;
        private Vector3 groundNormal = Vector3.up;

        private bool drifting;
        private float driftHold;    // seconds of hard steering so far
        private float driftTime;    // seconds drifting so far
        private float driftSide;    // which way the drift goes, -1 or 1

        private float boostUntil;
        private float boostMultiplier = 1f;
        private float leanSmoothed;
        private Vector3 forwardDir = Vector3.forward;

        public float Speed => rb != null ? Vector3.ProjectOnPlane(rb.linearVelocity, groundNormal).magnitude : 0f;
        public bool IsDrifting => drifting;
        public bool IsGrounded => grounded;

        /// <summary>False before the race starts and after the finish: no throttle, and the kart rolls to a stop.</summary>
        public bool DrivingEnabled { get; set; } = true;
        /// <summary>True for bots: the screen and keyboard are ignored.</summary>
        public bool IgnorePlayerInput { get; set; }
        /// <summary>Multiplies top speed and acceleration (boosts, slows, bot skill). 1 is normal.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>The visible kart that follows the ball.</summary>
        public Transform Model => model;

        /// <summary>Extra turn around the up axis, in degrees, applied to the visible model only (the penalty spin). 0 = none.</summary>
        public float SpinDegrees { get; set; }
        private Quaternion baseRotation;
        private bool hasBaseRotation;

        /// <summary>How far below the ball's middle the model sits (negative).</summary>
        public float ModelHeightOffset => modelHeightOffset;

        /// <summary>The layers that count as road (other karts' drawn copies use it to find the road under them).</summary>
        public LayerMask GroundMask => groundMask;

        /// <summary>Like PlaceAt, but also remembers this as the start (used for falling-off-the-world respawns).</summary>
        public void PlaceAtStart(Vector3 position, float headingDegrees)
        {
            startPosition = position;
            startRotation = Quaternion.Euler(0f, headingDegrees, 0f);
            PlaceAt(position, headingDegrees);
        }
        /// <summary>The way the kart points, flat on the ground.</summary>
        public Vector3 Forward => Quaternion.Euler(0f, heading, 0f) * Vector3.forward;

        /// <summary>Put the kart at a spot, stopped, facing the given direction (used by recovery and respawns).</summary>
        public void PlaceAt(Vector3 position, float headingDegrees)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = position;
            transform.position = position;
            heading = headingDegrees;
            steer = 0f;
            drifting = false;
            driftHold = 0f;
            driftTime = 0f;
        }

        /// <summary>A speed boost, for example from signing a word right (used in later stages).</summary>
        public void Boost(float seconds, float multiplier)
        {
            boostUntil = Mathf.Max(boostUntil, Time.time + seconds);
            boostMultiplier = Mathf.Max(boostMultiplier, multiplier);
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            assist = GetComponent<SteeringAssist>();
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.constraints = RigidbodyConstraints.FreezeRotation; // the sphere slides; it doesn't roll
            rb.linearDamping = 0.1f;

            // No friction: the kart's own grip rules decide how it slides, and it glides along walls.
            var material = new PhysicsMaterial("KartSphere")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0.1f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum,
            };
            GetComponent<SphereCollider>().sharedMaterial = material;

            startPosition = transform.position;
            startRotation = transform.rotation;
            heading = transform.eulerAngles.y;
        }

        private void Update()
        {
            if (logStartup) LogStartup();

            float thumb = IgnorePlayerInput ? 0f : ReadSteer();
            // With a SteeringAssist on, the thumb moves a line across the road and the assist does the steering.
            float target = assist != null && assist.isActiveAndEnabled ? assist.Compute(thumb, Forward, Speed, Time.deltaTime) : thumb;
            steer = Mathf.Lerp(steer, target, 1f - Mathf.Exp(-steerSmoothing * Time.deltaTime));

            if (transform.position.y < respawnBelowY) Respawn();
        }

        private void OnCollisionStay(Collision collision)
        {
            touching = collision.collider.name;
            touchTime = Time.time;
        }

        private void LogStartup()
        {
            if (owner == null) owner = GetComponent<KartPathFollower>();
            if (owner != null && owner.IsBot) return;

            if (DrivingEnabled && !wasDriving) { logUntil = Time.time + 6f; nextLog = 0f; }
            wasDriving = DrivingEnabled;
            if (Time.time >= logUntil || Time.time < nextLog) return;

            nextLog = Time.time + 0.25f;
            float along = Vector3.Dot(rb.linearVelocity, forwardDir);
            string hit = Time.time - touchTime < 0.3f ? touching : "nothing";
            Debug.Log($"[KartLog] time {logUntil - Time.time:F1}s left | speed {Speed:F1} | along {along:F1} | " +
                      (grounded ? "on ground" : "IN AIR") + $" | steer {steer:F2} | multiplier {SpeedMultiplier:F2} | touching {hit} | " +
                      $"ground normal ({groundNormal.x:F2}, {groundNormal.y:F2}, {groundNormal.z:F2}) | up-speed {rb.linearVelocity.y:F2} | " +
                      $"fps {1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime):F0} | physics step {Time.fixedDeltaTime:F3} | time scale {Time.timeScale:F2} | driving {DrivingEnabled}");
        }

        private static float ReadSteer()
        {
            float value = SteeringInput.Read();
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                float key = 0f;
                if (keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed) key -= 1f;
                if (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed) key += 1f;
                if (key != 0f) value = key;
            }
#else
            float key = 0f;
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) key -= 1f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) key += 1f;
            if (key != 0f) value = key;
#endif
            return Mathf.Clamp(value, -1f, 1f);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            // ---- Ground ----
            grounded = Physics.Raycast(rb.position, Vector3.down, out RaycastHit hit, groundRayLength, groundMask, QueryTriggerInteraction.Ignore);
            Vector3 targetNormal = grounded ? hit.normal : Vector3.up;
            groundNormal = Vector3.Slerp(groundNormal, targetNormal, 1f - Mathf.Exp(-12f * dt)).normalized;

            rb.AddForce(Physics.gravity * extraGravity, ForceMode.Acceleration);

            forwardDir = Vector3.ProjectOnPlane(Quaternion.Euler(0f, heading, 0f) * Vector3.forward, groundNormal).normalized;
            Vector3 rightDir = Vector3.Cross(groundNormal, forwardDir).normalized;

            Vector3 velocity = rb.linearVelocity;
            float forwardSpeed = Vector3.Dot(velocity, forwardDir);

            if (!grounded)
            {
                // In the air: no steering, no throttle.
                UpdateDrift(dt, forwardSpeed);
                return;
            }

            // ---- Drift ----
            UpdateDrift(dt, forwardSpeed);

            // ---- Steering ----
            float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / Mathf.Max(0.1f, speedForFullTurn));
            float turn = steer * turnSpeed * speedFactor * (drifting ? driftTurnBonus : 1f);
            heading += turn * dt;

            // ---- Throttle (always on) ----
            bool boosted = Time.time < boostUntil;
            if (!boosted) boostMultiplier = 1f;
            float topSpeed = maxSpeed * SpeedMultiplier * (boosted ? boostMultiplier : 1f);

            if (!DrivingEnabled)
            {
                // Before the start and after the finish: no throttle, and roll to a stop.
                Vector3 flat = Vector3.ProjectOnPlane(velocity, groundNormal);
                if (flat.magnitude < 1f) rb.linearVelocity = Vector3.Project(velocity, groundNormal);
                else rb.AddForce(-flat.normalized * overspeedDrag * 2f, ForceMode.Acceleration);
            }
            else if (forwardSpeed < topSpeed)
                rb.AddForce(forwardDir * acceleration * Mathf.Max(1f, SpeedMultiplier) * (boosted ? 1.5f : 1f), ForceMode.Acceleration);
            else
                rb.AddForce(-velocity.normalized * overspeedDrag, ForceMode.Acceleration);

            // ---- Grip: turn the direction of travel toward the way the kart points, keeping its speed ----
            velocity = rb.linearVelocity;
            Vector3 planar = Vector3.ProjectOnPlane(velocity, groundNormal);
            float planarSpeed = planar.magnitude;
            if (planarSpeed > 0.5f)
            {
                float k = Mathf.Clamp01((drifting ? driftGrip : grip) * dt);
                Vector3 direction = Vector3.Slerp(planar.normalized, forwardDir, k);
                planar = direction * planarSpeed;
                rb.linearVelocity = planar + Vector3.Project(velocity, groundNormal);
            }
        }

        private void UpdateDrift(float dt, float forwardSpeed)
        {
            if (!enableDrift)
            {
                drifting = false;
                driftHold = 0f;
                driftTime = 0f;
                return;
            }

            float hardness = Mathf.Abs(steer);
            bool fastEnough = forwardSpeed > maxSpeed * driftMinSpeed && grounded;

            if (!drifting)
            {
                if (fastEnough && hardness >= driftSteerThreshold)
                {
                    driftHold += dt;
                    if (driftHold >= driftStartDelay)
                    {
                        drifting = true;
                        driftTime = 0f;
                        driftSide = Mathf.Sign(steer);
                    }
                }
                else driftHold = 0f;
                return;
            }

            driftTime += dt;
            bool ended = hardness < driftExitSteer || !fastEnough;
            if (ended)
            {
                if (driftTime >= driftMinForBoost)
                    Boost(Mathf.Min(driftTime * driftBoostPerSecond, 1.5f), driftBoostMultiplier);
                drifting = false;
                driftHold = 0f;
                driftTime = 0f;
            }
        }

        private void LateUpdate()
        {
            if (model == null) return;

            model.position = transform.position + Vector3.up * modelHeightOffset;

            Quaternion target = Quaternion.LookRotation(forwardDir, groundNormal);

            // Lean into the steer, and swing the nose out a little while drifting.
            leanSmoothed = Mathf.Lerp(leanSmoothed, steer * leanDegrees, 1f - Mathf.Exp(-8f * Time.deltaTime));
            float slide = drifting ? driftSide * driftSlideDegrees : 0f;
            target *= Quaternion.Euler(0f, slide, -leanSmoothed);

            // Smooth the kart's own heading, then add the spin on top (kept separate so the spin never builds up).
            if (!hasBaseRotation) { baseRotation = model.rotation; hasBaseRotation = true; }
            baseRotation = Quaternion.Slerp(baseRotation, target, 1f - Mathf.Exp(-modelSmoothing * Time.deltaTime));
            model.rotation = baseRotation * Quaternion.Euler(0f, SpinDegrees, 0f);
        }

        private void Respawn()
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = startPosition;
            transform.position = startPosition;
            heading = startRotation.eulerAngles.y;
            steer = 0f;
            drifting = false;
        }

        private void OnGUI()
        {
            if (owner == null) owner = GetComponent<KartPathFollower>();
            if (owner != null && owner.IsBot) return; // bots show no debug text
            if (!showDebugText) return;
            var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Mathf.Min(Screen.width, Screen.height) * 0.035f) };
            style.normal.textColor = Color.white;
            string text = $"speed {Speed:F1}   {(grounded ? "on ground" : "AIR")}   {(drifting ? "DRIFT " + driftTime.ToString("F1") + "s" : "")}   {(Time.time < boostUntil ? "BOOST" : "")}";
            GUI.Label(new Rect(16, 16, Screen.width - 32, 80), text, style);
        }
    }
}
