using SignRacers.Events;
using SignRacers.Kart;
using SignRacers.Signs;
using SignRacers.Skins;
using SignRacers.UI;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SignRacers.Core
{
    /// <summary>
    /// Testing cheats. Press B (or tap the small CHEAT button, bottom left) to give your kart a
    /// super boost right now, with no item or signing needed. The number keys use a power-up straight away:
    /// 1 = Super Boost, 2 = Slow Others, 3 = Shield, 4 = Shot. 5 = Magnet is different: it gives you a Magnet and starts the real signing
    /// (3 words in a row). While you are signing, the number keys are left alone so they can't clash with the signing test keys.
    /// C (or the second small button, COINS) adds CoinCheatAmount coins to your saved total, so you can test buying skins in the Locker.
    /// Only works in the Editor and in Development Builds. In a normal release build this
    /// component removes itself, so the cheat can't ship by accident.
    /// </summary>
    public class DebugCheats : MonoBehaviour
    {
        [Tooltip("Show the small on-screen CHEAT button (handy on the iPhone, where there's no keyboard).")]
        [SerializeField] private bool showButton = true;

        [Tooltip("How many saved coins the C key / COINS button gives.")]
        [SerializeField] private int coinCheatAmount = 100;

        private static readonly ItemType[] CheatItems = { ItemType.SuperBoost, ItemType.SlowOthers, ItemType.Shield, ItemType.Shot, ItemType.Magnet };

        private GUIStyle buttonStyle;
        private AslPowerupSignSource pendingSigner; // a Magnet whose signing starts next frame
        private int pendingSlot;
        private Vector2Int builtFor;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void Update()
        {
            // Start the Magnet signing one frame after the key press, so that same key press can't also count as an answer.
            if (pendingSigner != null)
            {
                pendingSigner.StartItem(pendingSlot);
                pendingSigner = null;
            }

            if (KeyPressed()) GiveSuperBoost();
            if (CoinKeyPressed()) GiveCoins();
            for (int i = 0; i < CheatItems.Length; i++)
                if (NumberPressed(i)) UseItem(CheatItems[i]);
        }

        private void OnGUI()
        {
            if (!showButton) return;

            var size = new Vector2Int(Screen.width, Screen.height);
            float u = HudLayout.Unit;
            if (buttonStyle == null || builtFor != size)
            {
                builtFor = size;
                buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(0.035f * u), fontStyle = FontStyle.Bold, wordWrap = true };
            }

            Rect s = HudLayout.Safe;
            var rect = new Rect(s.x + 0.03f * u, s.yMax - 0.03f * u - 0.14f * u, 0.3f * u, 0.14f * u);
            if (GUI.Button(rect, "CHEAT\nSUPER BOOST", buttonStyle)) GiveSuperBoost();

            rect.x += rect.width + 0.02f * u; // the coin button sits to the right of the boost button
            if (GUI.Button(rect, "CHEAT\n+" + coinCheatAmount + " COINS", buttonStyle)) GiveCoins();
        }

        private void GiveCoins()
        {
            PlayerSave.AddCoins(coinCheatAmount);
            Debug.Log("[Cheat] +" + coinCheatAmount + " coins (saved total " + PlayerSave.Coins + ").");
        }

        private static void GiveSuperBoost()
        {
            foreach (var kart in KartPathFollower.All)
            {
                if (kart.IsBot || !kart.HasStateAuthority) continue;
                kart.DebugSuperBoost();
                return;
            }
        }

        private void UseItem(ItemType item)
        {
            foreach (var kart in KartPathFollower.All)
            {
                if (kart.IsBot || !kart.HasStateAuthority) continue;
                var signer = kart.GetComponent<AslPowerupSignSource>();
                if (signer != null && signer.IsSigning) return; // mid-signing: the number keys belong to the signing test keys

                if (item == ItemType.Magnet && signer != null)
                {
                    int slot = kart.DebugGiveItem(item);
                    if (slot >= 0) { pendingSigner = signer; pendingSlot = slot; }
                    return;
                }

                kart.DebugApplyItem(item);
                return;
            }
        }

#if ENABLE_INPUT_SYSTEM
        private static bool KeyPressed() => Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame;
        private static bool CoinKeyPressed() => Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame;
        private static bool NumberPressed(int index) =>
            Keyboard.current != null && Keyboard.current[(Key)((int)Key.Digit1 + index)].wasPressedThisFrame;
#else
        private static bool KeyPressed() => Input.GetKeyDown(KeyCode.B);
        private static bool CoinKeyPressed() => Input.GetKeyDown(KeyCode.C);
        private static bool NumberPressed(int index) => Input.GetKeyDown(KeyCode.Alpha1 + index);
#endif
#else
        private void Awake() => Destroy(this); // release builds: no cheats
#endif
    }
}
