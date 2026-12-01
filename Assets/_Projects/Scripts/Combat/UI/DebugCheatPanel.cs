using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Expedition33.Combat
{
    /// <summary>
    /// In-game cheat / debug panel. Toggle with [F12].
    /// Provides: instant AP fill, force Overcharge, fill Gradient,
    /// toggle God Mode (player ignores all damage), and adjust timing windows.
    /// BattleManager must register itself via Register().
    /// </summary>
    public class DebugCheatPanel : MonoBehaviour
    {
        [Header("Container")]
        [SerializeField] private GameObject _container;

        [Header("Status Labels")]
        [SerializeField] private TMP_Text _statusLabel;

        [Header("Buttons")]
        [SerializeField] private Button _fillAPButton;
        [SerializeField] private Button _fillOverchargeButton;
        [SerializeField] private Button _fillGradientButton;
        [SerializeField] private Button _godModeButton;
        [SerializeField] private Button _widenParryButton;
        [SerializeField] private Button _normalParryButton;
        [SerializeField] private Button _toggleTimingBarButton;
        [SerializeField] private Button _cycleEnemySpeedButton;
        [SerializeField] private Button _closeButton;

        // Internal references injected by BattleManager
        private ActionPointPool _apPool;
        private OverchargeMeter _overchargeMeter;
        private GradientMeter _gradientMeter;
        private CombatActorStats _playerStats;

        private bool _godModeActive;
        private bool _widenedParry;
        private bool _showDebugTimingBar;
        private float _enemyAttackSpeedMultiplier = 1f;
        private bool _isVisible;

        public bool GodModeActive => _godModeActive;
        public bool ShowDebugTimingBar => _showDebugTimingBar;
        public float EnemyAttackSpeedMultiplier => _enemyAttackSpeedMultiplier;

        private void Awake()
        {
            if (_container != null) _container.SetActive(false);

            if (_fillAPButton != null)
                _fillAPButton.onClick.AddListener(CheatFillAP);

            if (_fillOverchargeButton != null)
            {
                _fillOverchargeButton.onClick.AddListener(CheatFillOvercharge);
                _fillOverchargeButton.gameObject.SetActive(false);
            }

            if (_fillGradientButton != null)
                _fillGradientButton.onClick.AddListener(CheatFillGradient);

            if (_godModeButton != null)
                _godModeButton.onClick.AddListener(CheatToggleGodMode);

            if (_widenParryButton != null)
                _widenParryButton.onClick.AddListener(CheatWidenParry);

            if (_normalParryButton != null)
                _normalParryButton.onClick.AddListener(CheatNormalParry);

            if (_toggleTimingBarButton != null)
                _toggleTimingBarButton.onClick.AddListener(ToggleTimingBar);

            if (_cycleEnemySpeedButton != null)
                _cycleEnemySpeedButton.onClick.AddListener(CycleEnemySpeed);

            if (_closeButton != null)
                _closeButton.onClick.AddListener(() => SetVisible(false));
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f12Key.wasPressedThisFrame)
                SetVisible(!_isVisible);
        }

        /// <summary>Register required combat systems from BattleManager.</summary>
        public void Register(
            ActionPointPool apPool,
            GradientMeter gradientMeter,
            CombatActorStats playerStats,
            OverchargeMeter overchargeMeter = null)
        {
            _apPool = apPool;
            _gradientMeter = gradientMeter;
            _playerStats = playerStats;
            RegisterOverchargeMeter(overchargeMeter);
        }

        /// <summary>Register an optional OverchargeMeter for heroes that use Overcharge.</summary>
        public void RegisterOverchargeMeter(OverchargeMeter overchargeMeter)
        {
            _overchargeMeter = overchargeMeter;
            if (_fillOverchargeButton != null)
            {
                _fillOverchargeButton.gameObject.SetActive(_overchargeMeter != null);
            }
        }

        private void SetVisible(bool visible)
        {
            _isVisible = visible;
            if (_container != null)
                _container.SetActive(visible);
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            if (_statusLabel == null) return;
            string godTag = _godModeActive ? "<color=#44FF44>ON</color>" : "<color=#FF4444>OFF</color>";
            string parryTag = _widenedParry ? "<color=#44FF44>WIDE</color>" : "<color=#CCCCCC>NORMAL</color>";
            string barTag = _showDebugTimingBar ? "<color=#44FF44>ON</color>" : "<color=#888888>OFF</color>";
            _statusLabel.text =
                $"GOD MODE: {godTag} | PARRY: {parryTag}\n" +
                $"DEBUG BAR: {barTag} | ENEMY SPD: {_enemyAttackSpeedMultiplier:0.00}x\n" +
                $"<size=13><color=#888888>[F12] toggle panel</color></size>";
        }

        private void CheatFillAP()
        {
            if (_apPool == null) return;
            _apPool.Generate(_apPool.MaxAP);
            Log("Cheat: AP filled to max.");
        }

        private void CheatFillOvercharge()
        {
            if (_overchargeMeter == null) return;
            _overchargeMeter.AddCharge(_overchargeMeter.MaxCharges);
            Log("Cheat: Overcharge filled.");
        }

        private void CheatFillGradient()
        {
            if (_gradientMeter == null) return;
            _gradientMeter.AddCharge(_gradientMeter.MaxCharge);
            Log("Cheat: Gradient bar filled.");
        }

        private void CheatToggleGodMode()
        {
            _godModeActive = !_godModeActive;
            Log($"Cheat: God Mode {(_godModeActive ? "ENABLED" : "DISABLED")}.");
            RefreshStatus();
        }

        private void CheatWidenParry()
        {
            _widenedParry = true;
            Log("Cheat: Parry window widened (2×).");
            RefreshStatus();
        }

        private void CheatNormalParry()
        {
            _widenedParry = false;
            Log("Cheat: Parry window reset to normal.");
            RefreshStatus();
        }

        public void ToggleTimingBar()
        {
            _showDebugTimingBar = !_showDebugTimingBar;
            Log($"Debug: Timing visualizer {(_showDebugTimingBar ? "SHOWN" : "HIDDEN")}.");
            RefreshStatus();
        }

        public void CycleEnemySpeed()
        {
            _enemyAttackSpeedMultiplier = _enemyAttackSpeedMultiplier switch
            {
                < 0.85f => 1.0f,
                < 1.15f => 1.25f,
                _ => 0.75f
            };
            Log($"Debug: Enemy attack speed set to {_enemyAttackSpeedMultiplier:0.00}x.");
            RefreshStatus();
        }

        /// <summary>Returns the debug parry window multiplier (1.0 or 2.0).</summary>
        public float GetDebugParryWindowMultiplier() => _widenedParry ? 2.0f : 1.0f;

        private void Log(string msg)
        {
            Debug.Log($"[DebugCheatPanel] {msg}");
        }
    }
}
