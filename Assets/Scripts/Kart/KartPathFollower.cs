using System.Collections.Generic;
using Fusion;
using SignRacers.Race;
using SignRacers.Track;
using UnityEngine;
using UnityEngine.Serialization;
using SignRacers.Items;
using SignRacers.Signs;

namespace SignRacers.Kart
{
    /// <summary>
    /// The networked kart. Its entire shared state is:
    ///   Distance                           - how far along the track it is
    ///   LaneOffset                         - how far across the road it is
    ///   Boost / SuperBoost / Penalty / Slowed timers
    ///   Slots + ItemCount                  - a 2-slot item inventory (slot 0 = oldest)
    /// Position/rotation are derived from those every frame in Render(), so there is no
    /// NetworkTransform and very little data to sync.
    /// Only the state authority (the owner in Shared mode, the local player in Single mode)
    /// listens to the SignEventSource and writes this state. To affect ANOTHER kart, we
    /// send an RPC asking that kart's owner to apply the effect to itself.
    /// The kart this device owns is driven by the physics kart (SphereKartController); Distance and LaneOffset
    /// are copied from where it is on the road. Every other copy is drawn from those two numbers.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class KartPathFollower : NetworkBehaviour
    {
        public const int MaxItems = 2;
        private const float FullLeanLaneSpeed = 6f;   // sideways speed (units per second) that gives the full lean

        /// <summary>Every kart currently spawned on this device.</summary>
        public static readonly List<KartPathFollower> All = new List<KartPathFollower>();

        [Header("Speed effects")]
        [Tooltip("Speed multiplier while boosted, on top of the physics kart's Max Speed.")]
        [FormerlySerializedAs("physicsBoostMultiplier")]
        [SerializeField] private float boostSpeedFactor = 1.4f;
        [Tooltip("Speed multiplier while super boosted.")]
        [FormerlySerializedAs("physicsSuperBoostMultiplier")]
        [SerializeField] private float superBoostSpeedFactor = 1.8f;
        [SerializeField] private float penaltyMultiplier = 0.4f;
        [SerializeField] private float slowedMultiplier = 0.5f;

        [Header("Durations (seconds)")]
        [SerializeField] private float boostDuration = 1.5f;
        [SerializeField] private float superBoostDuration = 2.5f;
        [SerializeField] private float penaltyDuration = 1.5f;
        [SerializeField] private float slowedDuration = 3f;

        [Header("Shield")]
        [Tooltip("How long a Shield lasts if nothing hits you first.")]
        [SerializeField] private float shieldDuration = 8f;

        [Header("Shot and Magnet")]
        [Tooltip("The Shot only hits a kart this far ahead (metres along the track). 0 = any distance.")]
        [SerializeField] private float shotRange = 120f;
        [Tooltip("How long the Magnet boost lasts.")]
        [SerializeField] private float magnetDuration = 4f;
        [Tooltip("Speed multiplier while the Magnet boost is on.")]
        [SerializeField] private float magnetSpeedFactor = 2.2f;

        [Header("Visuals (other players' karts)")]
        [Tooltip("How far the kart leans into a steer, in degrees.")]
        [SerializeField] private float maxLeanDegrees = 15f;
        [Tooltip("How quickly the lean follows the steer. Higher is snappier.")]
        [SerializeField] private float leanSmoothing = 8f;

        [Header("Setup")]
        [Tooltip("Bots are AI karts. They collect items and use a BotSignSource, but the camera and HUD ignore them.")]
        [FormerlySerializedAs("isDummy")]
        [SerializeField] private bool isBot;

        [Networked] public float Distance { get; set; }
        [Networked] public float LaneOffset { get; set; }
        [Networked] public NetworkBool Finished { get; set; }
        [Networked] public NetworkBool SignReady { get; set; }
        [Networked] public float FinishTime { get; set; }
        [Networked] private TickTimer BoostTimer { get; set; }
        [Networked] private TickTimer SuperBoostTimer { get; set; }
        [Networked] private TickTimer PenaltyTimer { get; set; }
        [Networked] private TickTimer SlowedTimer { get; set; }
        [Networked] private TickTimer ShieldTimer { get; set; }
        [Networked] public int ItemCount { get; set; }
        [Networked, Capacity(2)] private NetworkArray<int> Slots => default;
        [Networked] private TickTimer MagnetTimer { get; set; }

        private TrackPath trackCache;
        /// <summary>The loaded track. Looked up again whenever the track scene has been swapped.</summary>
        private TrackPath track
        {
            get
            {
                if (trackCache == null) trackCache = FindFirstObjectByType<TrackPath>();
                return trackCache;
            }
        }

        // Drawing position, smoothed between simulation ticks so motion is fluid at any frame rate.
        private float visualDistance;
        private bool visualInitialized;
        private float localSpeed;       // the owner's speed this tick
        private float estimatedSpeed;   // everyone else's speed, worked out from how Distance changes
        private float lastSeenDistance;
        private float lastSeenTime;
        private SignEventSource source;

        // Lane bookkeeping and lean: the lane the kart was placed in (so a new race can put it back),
        // the lane as drawn (smoothed between network ticks), and the lean angle in degrees.
        private float spawnLane;
        private float spawnDistance; // where on the track it started (negative = behind the start line), so a new race can put it back
        private float visualLane;
        private bool laneVisualInitialized;
        private float leanDegrees;

        // Physics kart (only used when physicsActive)
        private bool physicsActive;
        private SphereKartController kartBody;
        private KartTrackProgress kartProgress;
        private WrongWayGuard kartGuard;
        private SteeringAssist kartAssist;

        // Other players' karts: a hidden solid ball that follows where the kart is drawn, so the kart this
        // device drives can really bump into it. It only exists on this device and is never networked.
        private Rigidbody proxyBody;
        private Vector3 proxyTarget;
        private bool proxyHasTarget;
        private static readonly RaycastHit[] GroundHits = new RaycastHit[8];
        private float ballRadius = 0.85f;   // the kart ball's radius: its middle sits this high above the road, exactly like the kart this device drives

        public bool IsBot => isBot;

        /// <summary>Name shown in the results for a bot ("Bot 1"). Set when the bot is created.</summary>
        public string BotName { get; set; } = "Bot";

        /// <summary>Multiplies this kart's speed. 1 normally. A bot's driver changes it to catch up or ease off. Only used by the owner.</summary>
        public float SpeedScale { get; set; } = 1f;

        /// <summary>A physics bot's chosen line, measured from the middle of the road (positive = right). Set by its BotDriver.</summary>
        public void SetBotLine(float lane)
        {
            if (kartAssist != null) kartAssist.BotLine = lane;
        }

        /// <summary>A bot takes a boost, as if it had signed a word correctly.</summary>
        public void BotBoost()
        {
            if (HasStateAuthority) HandleBoost();
        }

        /// <summary>A bot uses its oldest item, if it has one.</summary>
        public void BotUseItem()
        {
            if (HasStateAuthority && ItemCount > 0) HandleItemUse(0);
        }

        /// <summary>Which way the track points at the kart's position (unaffected by spin-outs). Used by the chase camera.</summary>
        public Vector3 TrackForward { get; private set; } = Vector3.forward;
        /// <summary>False before this kart has spawned and after it has been removed (for example after leaving a room). Networked values can only be read while true.</summary>
        private bool Live => Object != null && Object.IsValid;

        public bool IsFinished => Live && Finished;

        /// <summary>Has this player's camera come up? Bots have no camera, so they always count as ready.</summary>
        public bool IsSignReady => isBot || (Live && SignReady);

        /// <summary>Called by the kart's owner: true once its camera and the room's track are both ready.</summary>
        public void SetSignReady(bool ready)
        {
            if (HasStateAuthority && SignReady != ready) SignReady = ready;
        }

        /// <summary>Called by the kart's owner once its camera is ready.</summary>
        public void MarkSignReady()
        {
            if (HasStateAuthority) SignReady = true;
        }

        /// <summary>Whole laps completed so far.</summary>
        public int LapsCompleted =>
            Live && track != null && track.IsValid ? Mathf.Max(0, Mathf.FloorToInt(Distance / track.TotalLength)) : 0; // a kart on the grid is behind the line (negative distance): still lap 1

        /// <summary>The lap to show on the HUD (1-based, capped at the race length).</summary>
        public int CurrentLap
        {
            get
            {
                int lap = LapsCompleted + 1;
                var race = RaceManager.Instance;
                return race != null ? Mathf.Min(lap, race.TotalLaps) : lap;
            }
        }

        /// <summary>Set before spawning (see GameBootstrap) so karts drive side by side instead of overlapping.</summary>
        public void SetLaneOffset(float offset)
        {
            spawnLane = offset;
            LaneOffset = offset;
        }

        /// <summary>
        /// Set before spawning: this kart's place on the start grid. startDistance is 0 on the start line and
        /// negative behind it (for example -6 is six units back). A new race puts the kart back here.
        /// </summary>
        public void SetGridSlot(float offset, float startDistance)
        {
            spawnLane = offset;
            LaneOffset = offset;
            spawnDistance = startDistance;
            Distance = startDistance;
        }
        public bool IsBoosted => Live && IsActive(BoostTimer);
        public bool IsSuperBoosted => Live && IsActive(SuperBoostTimer);
        public bool IsPenalized => Live && IsActive(PenaltyTimer);
        public bool IsSlowed => Live && IsActive(SlowedTimer);

        // Seconds left and total seconds of each effect, for the effect chips (0 left when off). Live first: a networked timer can't be read before Spawned().
        public float BoostLeft => Live ? Left(BoostTimer) : 0f;
        public float SuperBoostLeft => Live ? Left(SuperBoostTimer) : 0f;
        public float PenaltyLeft => Live ? Left(PenaltyTimer) : 0f;
        public float SlowedLeft => Live ? Left(SlowedTimer) : 0f;
        public float ShieldLeft => Live ? Left(ShieldTimer) : 0f;
        public float BoostTotal => boostDuration;
        public float SuperBoostTotal => superBoostDuration;
        public float PenaltyTotal => penaltyDuration;
        public float SlowedTotal => slowedDuration;
        public float ShieldTotal => shieldDuration;
        public float MagnetLeft => Live ? Left(MagnetTimer) : 0f;
        public float MagnetTotal => magnetDuration;
        public bool IsShielded => Live && IsActive(ShieldTimer);

        // Slow Others, seen from the kart that used it (local only, nothing is networked): counts down as long as the slow lasts on the others.
        private float slowOthersUntil;
        public float SlowOthersLeft => Mathf.Max(0f, slowOthersUntil - Time.time);
        public float SlowOthersTotal => slowedDuration;

        // The Shot, seen from the kart that fired it (local only, nothing is networked): shows a short SHOT HIT / BLOCKED / FIZZLED pill.
        public enum ShotOutcome { Hit, Blocked, Fizzled }
        private const float ShotMessageSeconds = 1.5f;
        private float shotMessageUntil;
        public ShotOutcome LastShot { get; private set; }
        public float ShotMessageLeft => Mathf.Max(0f, shotMessageUntil - Time.time);
        public float ShotMessageTotal => ShotMessageSeconds;

        public ItemType GetItem(int slot) =>
            Live && slot >= 0 && slot < ItemCount ? (ItemType)Slots[slot] : ItemType.None;

        private bool IsActive(TickTimer timer) =>
            Object != null && Object.IsValid && Runner != null && !timer.ExpiredOrNotRunning(Runner);

        private float Left(TickTimer timer) => IsActive(timer) ? timer.RemainingTime(Runner) ?? 0f : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        public override void Spawned()
        {
            All.Add(this);
            SetUpPhysics();


            if (HasStateAuthority)
            {
                source = GetComponent<SignEventSource>();
                if (source == null)
                {
                    if (!isBot) Debug.LogWarning("[Kart] No SignEventSource on this kart, it will never boost.", this);
                    return;
                }
                source.OnBoostTriggered += HandleBoost;
                source.OnPenaltyTriggered += HandlePenalty;
                source.OnItemUseTriggered += HandleItemUse;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            All.Remove(this);
            DestroyProxy();

            if (source == null) return;
            source.OnBoostTriggered -= HandleBoost;
            source.OnPenaltyTriggered -= HandlePenalty;
            source.OnItemUseTriggered -= HandleItemUse;
            source = null;
        }

        // ---- Sign events (state authority only) ----

        private void HandleBoost() => BoostTimer = TickTimer.CreateFromSeconds(Runner, boostDuration);
        private void HandlePenalty() => PenaltyTimer = TickTimer.CreateFromSeconds(Runner, penaltyDuration);

        private void HandleItemUse(int slot)
        {
            if (!TakeItem(slot, out ItemType item)) return;
            ApplyItem(item);
        }

        /// <summary>
        /// Throws away the item in a slot with no effect. Used when the player signs an
        /// item's word wrong: the item is lost. Only the state authority may call this.
        /// </summary>
        public void DiscardItem(int slot)
        {
            if (!Live || !HasStateAuthority) return;
            if (TakeItem(slot, out ItemType item)) Debug.Log($"[Kart] Lost item after a wrong sign: {item}");
        }

        /// <summary>Removes the item from a slot and shifts the later ones down.</summary>
        private bool TakeItem(int slot, out ItemType item)
        {
            item = ItemType.None;
            if (slot < 0 || slot >= ItemCount)
            {
                Debug.Log($"[Kart] Item slot {slot} is empty, nothing to use.");
                return false;
            }

            item = (ItemType)Slots[slot];
            for (int i = slot; i < MaxItems - 1; i++) Slots.Set(i, Slots[i + 1]);
            Slots.Set(MaxItems - 1, 0);
            ItemCount--;
            return true;
        }

        private void ApplyItem(ItemType item)
        {
            Debug.Log($"[Kart] Used item: {item}");
            switch (item)
            {
                case ItemType.SuperBoost:
                    SuperBoostTimer = TickTimer.CreateFromSeconds(Runner, superBoostDuration);
                    break;

                case ItemType.SlowOthers:
                    slowOthersUntil = Time.time + slowedDuration;
                    foreach (var other in All)
                    {
                        if (other == this) continue;
                        other.RPC_ApplySlow(); // ask the other kart's owner to slow itself
                    }
                    break;

                case ItemType.Shield:
                    ShieldTimer = TickTimer.CreateFromSeconds(Runner, shieldDuration);
                    break;

                case ItemType.Magnet:
                    MagnetTimer = TickTimer.CreateFromSeconds(Runner, magnetDuration);
                    break;

                case ItemType.Shot:
                    FireShot();
                    break;
            }
        }

        /// <summary>Spins out the nearest kart ahead of this one. With nobody ahead (in range) the shot fizzles and the item is gone.</summary>
        private void FireShot()
        {
            KartPathFollower target = null;
            float best = float.MaxValue;
            foreach (var other in All)
            {
                if (other == this || other.IsFinished) continue;
                float gap = other.Distance - Distance;
                if (gap <= 0f || (shotRange > 0f && gap > shotRange) || gap >= best) continue;
                best = gap;
                target = other;
            }

            if (target == null)
            {
                Debug.Log("[Kart] The shot fizzled: nobody ahead in range.");
                ShowShot(ShotOutcome.Fizzled);
                return;
            }

            ShowShot(target.IsShielded ? ShotOutcome.Blocked : ShotOutcome.Hit); // the shield state is networked, so this is what the target shows now
            target.RPC_ApplySpin(); // ask the target's owner to spin it out
        }

        private void ShowShot(ShotOutcome outcome)
        {
            LastShot = outcome;
            shotMessageUntil = Time.time + ShotMessageSeconds;
        }

        /// <summary>A Shield soaks up one hit, then pops. True if this hit was blocked.</summary>
        private bool BlockedByShield()
        {
            if (!IsActive(ShieldTimer)) return false;
            ShieldTimer = default;
            return true;
        }

        /// <summary>Called by a mystery box. Returns false if the inventory is full.</summary>
        public bool TryAddItem(ItemType item)
        {
            if (!HasStateAuthority || ItemCount >= MaxItems || item == ItemType.None) return false;
            Slots.Set(ItemCount, (int)item);
            ItemCount++;
            return true;
        }

        /// <summary>Testing cheat (see DebugCheats): start a super boost right now, no item or signing needed.</summary>
        public void DebugSuperBoost()
        {
            if (!HasStateAuthority) return;
            SuperBoostTimer = TickTimer.CreateFromSeconds(Runner, superBoostDuration);
        }

        /// <summary>Testing cheat (see DebugCheats): use an item right now, with no pickup, slot or signing needed.</summary>
        public void DebugApplyItem(ItemType item)
        {
            if (Live && HasStateAuthority) ApplyItem(item);
        }

        /// <summary>Testing cheat (see DebugCheats): puts an item in the inventory (replacing the oldest if full) and returns its slot.</summary>
        public int DebugGiveItem(ItemType item)
        {
            if (!Live || !HasStateAuthority) return -1;
            if (ItemCount >= MaxItems) TakeItem(0, out _);
            return TryAddItem(item) ? ItemCount - 1 : -1;
        }

        /// <summary>A shot hit this kart: the same spin-out and slowdown as a wrong sign, unless a Shield blocks it.</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ApplySpin()
        {
            if (BlockedByShield()) return;
            PenaltyTimer = TickTimer.CreateFromSeconds(Runner, penaltyDuration);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ApplySlow()
        {
            if (BlockedByShield()) return;
            SlowedTimer = TickTimer.CreateFromSeconds(Runner, slowedDuration);
        }

        /// <summary>
        /// Sent by the RaceManager before a race: this kart's grid slot for the coming race (see SetGridSlot).
        /// The kart is moved there straight away.
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_SetGridSlot(float lane, float startDistance)
        {
            spawnLane = lane;
            spawnDistance = startDistance;
            LaneOffset = lane;
            Distance = startDistance;
            if (physicsActive) PlaceOnGrid();
        }

        /// <summary>Sent by the RaceManager on "race again": back to the start line, clean slate.</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ResetForNewRace()
        {
            Distance = spawnDistance; // back to its grid slot, not the start line itself
            Finished = false;
            FinishTime = 0f;
            BoostTimer = default;
            SuperBoostTimer = default;
            PenaltyTimer = default;
            SlowedTimer = default;
            ShieldTimer = default;
            MagnetTimer = default;
            slowOthersUntil = 0f;
            shotMessageUntil = 0f;
            ItemCount = 0;
            LaneOffset = spawnLane; // back to the lane it started in, not wherever the player steered to
            for (int i = 0; i < MaxItems; i++) Slots.Set(i, 0);
            if (physicsActive) PlaceOnGrid();
        }

        // ---- Physics kart ----

        /// <summary>Turns the physics parts on for the kart this device owns. Every other kart is drawn from its networked Distance and LaneOffset.</summary>
        private void SetUpPhysics()
        {
            kartBody = GetComponent<SphereKartController>();
            kartProgress = GetComponent<KartTrackProgress>();
            kartGuard = GetComponent<WrongWayGuard>();
            kartAssist = GetComponent<SteeringAssist>();
            var body = GetComponent<Rigidbody>();
            var ball = GetComponent<SphereCollider>();
            if (ball != null) ballRadius = ball.radius;

            bool hasPhysics = kartBody != null && kartProgress != null;
            physicsActive = hasPhysics && HasStateAuthority;

            if (!hasPhysics && HasStateAuthority)
                Debug.LogWarning("[Kart] The physics components are missing from this prefab. Run Sign Racers > Add Physics To Kart Prefab.", this);

            if (kartBody != null) kartBody.enabled = physicsActive;
            if (kartProgress != null) kartProgress.enabled = physicsActive;
            if (kartGuard != null) kartGuard.enabled = physicsActive;
            if (kartAssist != null) kartAssist.enabled = physicsActive;
            if (body != null) body.isKinematic = !physicsActive;

            // A kart we don't drive has no collider of its own on this device. Instead it gets a separate solid
            // ball that follows it (see CreateProxy), so the kart we drive bumps into it for real.
            if (ball != null)
            {
                ball.enabled = physicsActive;
                if (!physicsActive && hasPhysics) CreateProxy(ball.radius);
            }

            if (!physicsActive) return;

            // Bots ignore the screen and pick their own line on the road.
            if (isBot)
            {
                kartBody.IgnorePlayerInput = true;
                if (kartAssist != null) kartAssist.BotControlled = true;
            }
            PlaceOnGrid();
        }

        private void CreateProxy(float radius)
        {
            if (proxyBody != null) return;

            var holder = new GameObject("KartCollisionProxy");
            holder.layer = gameObject.layer;
            holder.transform.position = transform.position;

            proxyBody = holder.AddComponent<Rigidbody>();
            proxyBody.isKinematic = true;
            proxyBody.interpolation = RigidbodyInterpolation.Interpolate;
            proxyBody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var ball = holder.AddComponent<SphereCollider>();
            ball.radius = radius;
            ball.sharedMaterial = new PhysicsMaterial("KartProxy")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            proxyHasTarget = false;
        }

        private void DestroyProxy()
        {
            if (proxyBody != null) Destroy(proxyBody.gameObject);
            proxyBody = null;
        }

        private void OnDestroy() => DestroyProxy();

        /// <summary>Moves the proxy ball to where this kart is drawn, through the physics step, so it pushes our kart with the right speed.</summary>
        private void FixedUpdate()
        {
            if (proxyBody == null || !proxyHasTarget) return;

            if ((proxyBody.position - proxyTarget).sqrMagnitude > 25f)
                proxyBody.position = proxyTarget;   // a restart or a big jump: teleport instead of shoving
            else
                proxyBody.MovePosition(proxyTarget);
        }

        /// <summary>Puts the physics kart on its start-grid slot, facing along the road, and forgets where it was.</summary>
        private void PlaceOnGrid()
        {
            if (!HasStateAuthority || track == null || !track.IsValid) return;

            Vector3 center = track.GetPosition(spawnDistance, out Vector3 forward);
            forward.y = 0f;
            forward = forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 position = center + right * spawnLane + Vector3.up * 1.2f;
            float heading = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;

            kartBody.PlaceAtStart(position, heading);
            kartProgress.ResetTracking();
            if (kartAssist != null) kartAssist.SetLine(spawnLane);
            if (kartGuard != null) kartGuard.ResetSafeSpots(position);

            Distance = spawnDistance;
            LaneOffset = spawnLane;
        }

        /// <summary>Each tick, for a physics kart: tell it how fast it may go, and copy where it is on the track into the shared state.</summary>
        private void PhysicsTick()
        {
            kartBody.DrivingEnabled = !Finished && RaceManager.AllowsDriving;

            float multiplier = SpeedScale;
            if (!BoostTimer.ExpiredOrNotRunning(Runner)) multiplier *= boostSpeedFactor;
            if (!SuperBoostTimer.ExpiredOrNotRunning(Runner)) multiplier *= superBoostSpeedFactor;
            if (!MagnetTimer.ExpiredOrNotRunning(Runner)) multiplier *= magnetSpeedFactor;
            if (!PenaltyTimer.ExpiredOrNotRunning(Runner)) multiplier *= penaltyMultiplier;
            if (!SlowedTimer.ExpiredOrNotRunning(Runner)) multiplier *= slowedMultiplier;
            kartBody.SpeedMultiplier = multiplier;

            localSpeed = kartBody.Speed;

            if (!kartProgress.IsTracking) return;

            // Standings and laps use the furthest point reached, so driving backward never loses a place.
            Distance = kartProgress.BestTotalDistance;
            LaneOffset = kartProgress.Lateral;

            var race = RaceManager.Instance;
            if (!Finished && race != null && track != null && track.IsValid)
            {
                float raceLength = race.TotalLaps * track.TotalLength;
                if (Distance >= raceLength)
                {
                    Distance = raceLength;
                    Finished = true;
                    FinishTime = race.RaceTime;
                }
            }
        }

        // ---- Simulation ----

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;
            localSpeed = 0f;
            if (physicsActive) PhysicsTick();
        }

        /// <summary>
        /// Moves the drawn position forward every frame at the kart's current speed, and gently
        /// pulls it toward the networked Distance. The networked value only changes on simulation
        /// ticks, so drawing it directly makes the kart advance in small steps (visible as jitter
        /// when the frame rate is higher than the tick rate).
        /// </summary>
        private void UpdateVisualDistance()
        {
            float networked = Distance;
            float now = Time.time;

            // Snap on the first frame, and after big jumps (a restart sends the kart back to the start).
            if (!visualInitialized || Mathf.Abs(networked - visualDistance) > 5f)
            {
                visualDistance = networked;
                visualInitialized = true;
                lastSeenDistance = networked;
                lastSeenTime = now;
                estimatedSpeed = 0f;
                return;
            }

            float speed;
            if (HasStateAuthority)
            {
                speed = localSpeed;
            }
            else
            {
                // Someone else's kart: measure its speed from how fast its Distance changes.
                if (!Mathf.Approximately(networked, lastSeenDistance))
                {
                    float elapsed = now - lastSeenTime;
                    if (elapsed > 0.0001f)
                    {
                        float measured = Mathf.Max(0f, (networked - lastSeenDistance) / elapsed);
                        estimatedSpeed = Mathf.Lerp(estimatedSpeed, measured, 0.3f);
                    }
                    lastSeenDistance = networked;
                    lastSeenTime = now;
                }
                else if (now - lastSeenTime > 0.2f)
                {
                    estimatedSpeed = 0f; // it has stopped
                }
                speed = estimatedSpeed;
            }

            float dt = Time.deltaTime;
            visualDistance += speed * dt;
            visualDistance = Mathf.Lerp(visualDistance, networked, 1f - Mathf.Exp(-15f * dt));
        }

        // Render() runs every frame and reads interpolated networked values,
        // so movement looks smooth on every device regardless of tick rate.
        public override void Render()
        {
            if (physicsActive)
            {
                // The physics kart moves and tilts itself. We only keep the camera's "which way is the road" up to date.
                if (kartProgress != null && kartProgress.IsTracking) TrackForward = kartProgress.TrackForward;

                // Penalty: one full spin of the visible kart while the penalty is active.
                float spin = 0f;
                float? left = PenaltyTimer.RemainingTime(Runner);
                if (left.HasValue && left.Value > 0f) spin = 360f * (1f - left.Value / penaltyDuration);
                kartBody.SpinDegrees = spin;
                return;
            }

            if (track == null || !track.IsValid) return;

            UpdateVisualDistance();
            Vector3 pos = track.GetPosition(visualDistance, out Vector3 forward);
            TrackForward = forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            float lateralSpeed = UpdateVisualLane();
            // A kart built for physics has its root at the middle of the ball, so sit it one radius above the road.
            float rise = ballRadius;
            transform.position = pos + right * visualLane + Vector3.up * rise;
            // Sit on the real road, not the spline's height (ramps and the road floor can be higher or lower).
            // Colliders on a rigidbody are other karts' proxy balls, so they are skipped.
            if (kartBody != null)
            {
                int count = Physics.RaycastNonAlloc(transform.position + Vector3.up * 2f, Vector3.down, GroundHits, 6f, kartBody.GroundMask, QueryTriggerInteraction.Ignore);
                float roadY = float.NegativeInfinity;
                for (int i = 0; i < count; i++)
                    if (GroundHits[i].collider.attachedRigidbody == null && GroundHits[i].point.y > roadY) roadY = GroundHits[i].point.y;
                if (roadY > float.NegativeInfinity) transform.position = new Vector3(transform.position.x, roadY + rise, transform.position.z);
            }
            proxyTarget = transform.position;
            proxyHasTarget = true;

            Quaternion rot = Quaternion.LookRotation(forward, Vector3.up);

            // Placeholder penalty visual: one full spin while the penalty is active.
            float? remaining = PenaltyTimer.RemainingTime(Runner);
            if (remaining.HasValue && remaining.Value > 0f)
            {
                float progress = 1f - (remaining.Value / penaltyDuration);
                rot *= Quaternion.Euler(0f, 360f * progress, 0f);
            }

            // Lean into the steer: tilt the kart toward the way it is sliding across the road.
            // Negative because a positive roll tips the top of the kart to the left.
            rot *= Quaternion.Euler(0f, 0f, -UpdateLean(lateralSpeed));

            transform.rotation = rot;

            // The visible model hangs below the ball's middle in world space, exactly as it does on the kart this device drives.
            if (kartBody != null && kartBody.Model != null)
                kartBody.Model.position = transform.position + Vector3.up * kartBody.ModelHeightOffset;
        }

        /// <summary>
        /// Eases the drawn lane toward the networked LaneOffset every frame, so a steer moves smoothly
        /// instead of stepping on each network tick. Returns how fast the drawn lane is sliding, in units per second.
        /// Big jumps (for example a race restart) snap straight to the new lane.
        /// </summary>
        private float UpdateVisualLane()
        {
            float dt = Time.deltaTime;
            if (!laneVisualInitialized || Mathf.Abs(LaneOffset - visualLane) > 5f)
            {
                visualLane = LaneOffset;
                laneVisualInitialized = true;
                return 0f;
            }

            float previous = visualLane;
            visualLane = Mathf.Lerp(visualLane, LaneOffset, 1f - Mathf.Exp(-15f * dt));
            return dt > 0f ? (visualLane - previous) / dt : 0f;
        }

        /// <summary>
        /// How far to lean this frame, in degrees (positive = leaning right). It is worked out from how fast
        /// the drawn lane is sliding, so it works for every kart, including other players', and it stays smooth
        /// because the lane it reads from is already smoothed.
        /// </summary>
        private float UpdateLean(float lateralSpeed)
        {
            float dt = Time.deltaTime;

            // Full lean at full steer speed.
            float steer = Mathf.Clamp(lateralSpeed / FullLeanLaneSpeed, -1f, 1f);
            leanDegrees = Mathf.Lerp(leanDegrees, steer * maxLeanDegrees, 1f - Mathf.Exp(-leanSmoothing * dt));
            return leanDegrees;
        }
    }
}
