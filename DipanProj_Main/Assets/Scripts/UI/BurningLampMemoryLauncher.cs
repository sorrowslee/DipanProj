using UnityEngine;

namespace Dipan.UI
{
    /// <summary>
    /// 燃燈記憶的開關熱鍵（J）。2026-12-17 作者：先不放遊戲內入口，找一顆沒用到的快捷鍵即可。
    /// 鎖的條件比照 <see cref="StorageBagCoordinator"/>：新手教學強制階段、血統變身表演中、玩家選單鎖、在輸入框打字（PROBLEMS K4）。
    /// 見 readme/BURNING_LAMP_MEMORY.md。
    /// </summary>
    public class BurningLampMemoryLauncher : MonoBehaviour
    {
        public static BurningLampMemoryLauncher Instance { get; private set; }

        public KeyCode memoryKey = KeyCode.J;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void Update()
        {
            var ui = UIManager.Instance;
            if (ui == null) return;
            if (!Input.GetKeyDown(memoryKey)) return;

            // 已經開著：J 一律能關（免得卡在面板上）
            if (ui.IsOpen<BurningLampMemoryPanel>()) { ui.Close<BurningLampMemoryPanel>(); return; }

            if (UIManager.TextInputFocused) return;
            if (TutorialManager.HardLock) return;
            if (Dipan.Gacha.BloodlineSystem.IsPerforming) return;
            if (UIManager.PlayerMenusLocked) return;
            ui.Open<BurningLampMemoryPanel>();
        }
    }

    public static class BurningLampMemoryBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (BurningLampMemoryLauncher.Instance != null) return;
            var go = new GameObject("[BurningLampMemoryLauncher]");
            go.AddComponent<BurningLampMemoryLauncher>();
        }
    }
}
