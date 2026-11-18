using System.Collections.Generic;
using System.Threading.Tasks;
using Fusion;
using SignRacers.Kart;
using SignRacers.Signs;
using SignRacers.Track;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

namespace SignRacers.Core
{
    /// <summary>
    /// Starts Fusion and spawns a kart for each player that joins.
    /// Put this on an empty GameObject in the scene (it adds the NetworkRunner itself).
    ///   Single = offline practice (no Photon connection, no CCU used)
    ///   Shared = online: every device owns its own kart, Photon Cloud relays everything
    /// When launched from the menu, the menu's choice decides the mode. A private online room uses
    /// its room code as the Photon session name. Creating a room may make a new session;
    /// joining one may not, so a mistyped code fails instead of making an empty room.
    /// Quick Play uses NO session name: Fusion joins any open Quick Play room (tag kind = quick), or creates one.
    /// A host can make their code room public; it is tagged kind = hosted and appears in the menu's Browse list, never in Quick Play.
    /// A host's room also carries its prompt mode (Sign to Race / Tap to Race / Hybrid) as a tag, so the Browse list can show it.
    /// </summary>
    public class GameBootstrap : SimulationBehaviour, IPlayerJoined
    {
        private const int GridSlots = 4;

        [SerializeField] private NetworkPrefabRef kartPrefab;
        [Tooltip("A prefab with NetworkObject + RaceManager. Spawned once per race.")]
        [SerializeField] private NetworkPrefabRef raceManagerPrefab;
        [SerializeField] private GameMode gameMode = GameMode.Single;
        [Tooltip("Used only when this scene is played directly, not from the menu.")]
        [SerializeField] private string sessionName = "SignRacersDev";
        [Tooltip("Exact name of the menu scene. It must be in the Build Profiles scene list.")]
        [SerializeField] private string menuSceneName = "MainMenu";

        [Header("Offline testing (Single mode only)")]
        [FormerlySerializedAs("dummyKartPrefab")]
        [Tooltip("Optional. A kart prefab with Is Bot ticked. Spawned beside you in Single mode only.")]
        [SerializeField] private NetworkPrefabRef botKartPrefab;
        [SerializeField, Range(0, 3)] private int botCount = 3;
        [Tooltip("Each bot's speed is a random number between these two. Around 1 is even with a player who never signs; lower is easier.")]
        [SerializeField] private Vector2 botSkillRange = new Vector2(0.92f, 1.05f);

        [Header("Start grid")]
        [Tooltip("Two columns, left and right of the centre line. This is how far each is from the centre.")]
        [SerializeField] private float gridColumnOffset = 3f;
        [Tooltip("Distance between one row of karts and the next, along the road.")]
        [SerializeField] private float gridRowSpacing = 6f;
        [Tooltip("The right-hand column starts this far behind the left one, so the grid is staggered.")]
        [SerializeField] private float gridStagger = 3f;
        [Tooltip("The second row of karts is moved sideways toward the centre line by this much, so a kart behind you isn't directly behind. 0 = same lanes as the front row. Negative moves the second row outward.")]
        [SerializeField] private float gridRowShift = 0f;
        [Tooltip("How far behind the start line the front kart sits, so nobody starts on top of it.")]
        [SerializeField] private float gridSetback = 2f;
        [Tooltip("Solo only: which grid slot you start in (0 = pole position, 3 = last). The bots take the others.")]
        [SerializeField, Range(0, 3)] private int soloPlayerSlot = 2;
        [Tooltip("On: before every race the starting slots are shuffled, so everyone gets a random place on the grid. Off: online players start in join order and solo uses Solo Player Slot.")]
        [SerializeField] private bool randomizeGrid = true;

        public bool RandomizeGrid => randomizeGrid;

        /// <summary>True from the moment the player leaves a race until the menu loads (the loading cover says "Leaving").</summary>
        public static bool IsLeaving { get; private set; }

        private NetworkRunner runner;
        private bool raceManagerSpawned;
        private bool leaving;

        private async void Start()
        {
            IsLeaving = false;
            bool fromMenu = GameSession.StartedFromMenu;
            bool onlineFromMenu = fromMenu && GameSession.Mode == SessionMode.Multiplayer;
            bool publicRoom = onlineFromMenu && GameSession.IsPublic;

            // When launched from the menu, the menu's choice wins over the inspector.
            if (fromMenu) gameMode = onlineFromMenu ? GameMode.Shared : GameMode.Single;

            // Load the track first, so every kart that appears finds its track ready.
            // Solo: the track chosen on the menu. Everything else starts on the first track (rooms switch tracks themselves).
            int firstTrack = GameSession.StartedFromMenu && GameSession.Mode == SessionMode.Solo ? SoloTrackChoice.TrackId : 0;
            if (!await TrackLoader.Load(TrackCatalog.SceneName(firstTrack)))
            {
                GameSession.LastError = "The track could not be loaded.";
                ReturnToMenu();
                return;
            }

            runner = gameObject.AddComponent<NetworkRunner>();
            runner.ProvideInput = false; // karts auto-steer, so there's no player input to send

            var args = new StartGameArgs
            {
                GameMode = gameMode,
                SessionName = publicRoom ? null : onlineFromMenu ? GameSession.RoomCode : sessionName,
                SceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>(),
            };

            if (onlineFromMenu)
            {
                args.PlayerCount = GameSession.MaxPlayers;
                if (publicRoom)
                {
                    // Quick Play: no name, so Fusion joins any open public room or creates one (its default matchmaking fills the oldest room first).
                    args.IsVisible = true;
                    args.IsOpen = true;
                    args.EnableClientSessionCreation = true;
                    // Tagged, so Quick Play only matches other Quick Play rooms, never a host's room.
                    args.SessionProperties = new Dictionary<string, SessionProperty> { [GameSession.KindKey] = GameSession.KindQuick };
                }
                else
                {
                    args.IsVisible = false; // private: reachable only by its code
                    args.IsOpen = true;
                    args.EnableClientSessionCreation = GameSession.IsCreatingRoom;
                    // A host's room can later be made visible in the Browse list (kind = hosted), which also shows its prompt mode. Joiners just use the code or the list.
                    if (GameSession.IsCreatingRoom)
                        args.SessionProperties = new Dictionary<string, SessionProperty>
                        {
                            [GameSession.KindKey] = GameSession.KindHosted,
                            [PromptModeChoice.SessionKey] = PromptModeChoice.Mode.ToString(),
                        };
                }
            }

            var result = await runner.StartGame(args);

            if (!result.Ok)
            {
                Debug.LogError($"[Bootstrap] Fusion failed to start: {result.ShutdownReason}");
                if (onlineFromMenu)
                {
                    GameSession.LastError = Describe(result.ShutdownReason);
                    ReturnToMenu();
                }
            }
            else
            {
                Debug.Log($"[Bootstrap] Fusion started in {gameMode} mode" + (publicRoom ? " (public room)." : "."));
            }
        }

        /// <summary>Leave the session cleanly and go back to the main menu.</summary>
        public void ReturnToMenu() => Leave(menuSceneName);

        /// <summary>Quick Play: leave this (closed) room and reload the race scene, which joins a fresh public room.</summary>
        public void FindNewGame() => Leave(SceneManager.GetActiveScene().name);

        private async void Leave(string sceneToLoad)
        {
            if (leaving) return;
            leaving = true;
            IsLeaving = true;

            try
            {
                if (runner != null)
                {
                    // false: keep this object, the scene load removes it. If Photon is slow to answer, don't leave the player stuck: go after 3 seconds anyway.
                    var shutdown = runner.Shutdown(false);
                    await Task.WhenAny(shutdown, Task.Delay(3000));
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[Bootstrap] Shutdown reported: {ex.Message}");
            }

            SceneManager.LoadScene(sceneToLoad);
        }

        private static string Describe(ShutdownReason reason)
        {
            switch (reason.ToString())
            {
                case "GameNotFound": return "No open room with that code. Check the code, or the race may have already started.";
                case "GameIsFull": return "That room is full.";
                case "GameClosed": return "That room is closed.";
                default: return $"Couldn't connect ({reason}). Check your internet connection and try again.";
            }
        }

        /// <summary>One RaceManager per race: the owner in Single mode, the master client in Shared mode.</summary>
        private void TrySpawnRaceManager()
        {
            if (raceManagerSpawned || !raceManagerPrefab.IsValid) return;

            bool shouldSpawn = Runner.GameMode == GameMode.Shared
                ? Runner.IsSharedModeMasterClient
                : Runner.IsServer;
            if (!shouldSpawn) return;

            raceManagerSpawned = true;
            Runner.Spawn(raceManagerPrefab, Vector3.zero, Quaternion.identity);
            Debug.Log("[Bootstrap] Spawned the race manager.");
        }

        /// <summary>Lane and starting distance for a grid slot. Slot 0 is pole position (front left), 1 is just behind on the right, 2 is the next row on the left, and so on.</summary>
        public void GridPosition(int slot, out float lane, out float distance)
        {
            slot = ((slot % GridSlots) + GridSlots) % GridSlots;
            int row = slot / 2;
            bool right = slot % 2 == 1;
            lane = right ? gridColumnOffset : -gridColumnOffset;
            if (row % 2 == 1) lane += right ? -gridRowShift : gridRowShift; // odd rows slide toward the centre
            distance = -(gridSetback + row * gridRowSpacing + (right ? gridStagger : 0f));
        }

        public void PlayerJoined(PlayerRef player)
        {
            Debug.Log($"[Bootstrap] Player joined: {player}");
            TrySpawnRaceManager();

            // Who spawns depends on topology: only the host/server in Single/Host modes,
            // but each player spawns their own kart in Shared mode.
            bool shouldSpawn = Runner.GameMode == GameMode.Shared
                ? player == Runner.LocalPlayer
                : Runner.IsServer;

            if (!shouldSpawn) return;

            // Online: PlayerIds start at 1, so player 1 gets grid slot 0, player 2 slot 1, and so on.
            // Solo: you start in the slot chosen in the Inspector, and the bots fill the rest.
            int slot = Runner.GameMode == GameMode.Single ? soloPlayerSlot : player.PlayerId - 1;
            GridPosition(slot, out float lane, out float startDistance);

            Runner.Spawn(kartPrefab, Vector3.zero, Quaternion.identity, player,
                (r, obj) => obj.GetComponent<KartPathFollower>().SetGridSlot(lane, startDistance));
            Debug.Log($"[Bootstrap] Spawned kart for {player} in grid slot {slot} (lane {lane}, {startDistance} from the line).");

            if (Runner.GameMode == GameMode.Single && botKartPrefab.IsValid)
            {
                int count = Mathf.Min(botCount, GridSlots - 1);
                int botSlot = 0;
                for (int i = 0; i < count; i++)
                {
                    if (botSlot == soloPlayerSlot) botSlot++; // skip the slot the player is in
                    GridPosition(botSlot++, out float botLane, out float botStart);
                    string botName = "Bot " + (i + 1);
                    float botSkill = Random.Range(botSkillRange.x, botSkillRange.y);
                    Runner.Spawn(botKartPrefab, Vector3.zero, Quaternion.identity, null,
                        (r, obj) =>
                        {
                            obj.GetComponent<KartPathFollower>().SetGridSlot(botLane, botStart);
                            var driver = obj.gameObject.AddComponent<BotDriver>();
                            driver.Setup(botSkill, botName);
                        });
                }
                Debug.Log($"[Bootstrap] Spawned {count} bot/dummy kart(s).");
            }
        }
    }
}
