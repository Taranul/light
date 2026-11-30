using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Expedition33.Combat
{
    public class CombatHUD : MonoBehaviour
    {
        [Header("Player Status")]
        [SerializeField] private Image _playerHpFill;
        [SerializeField] private TMP_Text _playerHpText;
        [SerializeField] private TMP_Text _playerNameText;
        [SerializeField] private Transform _playerApPipsContainer;
        [SerializeField] private TMP_Text _playerApText;
        [SerializeField] private TMP_Text _playerOverchargeText;
        [SerializeField] private TMP_Text _playerStanceText;
        [SerializeField] private TMP_Text _playerStatusText;

        [Header("Enemy Status")]
        [SerializeField] private Image _enemyHpFill;
        [SerializeField] private TMP_Text _enemyHpText;
        [SerializeField] private TMP_Text _enemyNameText;
        [SerializeField] private TMP_Text _enemyStatusText;

        [Header("Turn Timeline")]
        [SerializeField] private TurnTimelineUI _turnTimelineUI;

        [Header("Action Command Menu")]
        [SerializeField] private GameObject _commandMenuRoot;
        [SerializeField] private Button _attackButton;
        [SerializeField] private Button _skillsButton;
        [SerializeField] private Button _freeAimButton;
        [SerializeField] private Button _gradientButton;
        [SerializeField] private Button _stanceButton;

        [Header("Skill Submenu")]
        [SerializeField] private GameObject _skillMenuRoot;
        [SerializeField] private Transform _skillButtonsContainer;
        [SerializeField] private Button _skillBackBtn;

        [Header("Gradient Meter")]
        [SerializeField] private Image _gradientFill;
        [SerializeField] private TMP_Text _gradientText;

        public event Action OnAttackSelected;
        public event Action OnSkillsMenuRequested;
        public event Action<SkillDefinitionSO> OnSkillSelected;
        public event Action OnFreeAimSelected;
        public event Action OnGradientSelected;
        public event Action OnStanceToggleRequested;

        private ActionPointPool _trackedApPool;
        private List<SkillDefinitionSO> _availableSkills;
        private readonly List<Image> _apPipImages = new();
        private bool _isGradientReady;
        private bool _isFreeAimEnabled;
        private int _freeAimApCost = 1;

        private void Awake()
        {
            if (_attackButton != null)
            {
                _attackButton.onClick.AddListener(() => OnAttackSelected?.Invoke());
            }

            if (_skillsButton != null)
            {
                _skillsButton.onClick.AddListener(() =>
                {
                    OnSkillsMenuRequested?.Invoke();
                    ShowSkillMenu(true);
                });
            }

            if (_freeAimButton != null)
            {
                _freeAimButton.onClick.AddListener(() => OnFreeAimSelected?.Invoke());
            }

            if (_gradientButton != null)
            {
                _gradientButton.onClick.AddListener(() => OnGradientSelected?.Invoke());
            }

            if (_stanceButton != null)
            {
                _stanceButton.onClick.AddListener(() => OnStanceToggleRequested?.Invoke());
            }

            if (_skillBackBtn != null)
            {
                _skillBackBtn.onClick.AddListener(() => ShowSkillMenu(false));
            }

            if (_turnTimelineUI == null)
            {
                _turnTimelineUI = GetComponentInChildren<TurnTimelineUI>(true);
            }

            CacheApPips();
            SetOverchargeVisible(false);
            SetFreeAimVisible(false);
            SetCommandMenuVisible(false);
            ShowSkillMenu(false);
        }

        private void CacheApPips()
        {
            _apPipImages.Clear();
            if (_playerApPipsContainer != null)
            {
                foreach (Transform child in _playerApPipsContainer)
                {
                    var img = child.GetComponent<Image>();
                    if (img != null)
                    {
                        _apPipImages.Add(img);
                    }
                }
            }
        }

        public void SetupPlayerStatus(CombatActorStats stats, ActionPointPool apPool, List<SkillDefinitionSO> skills)
        {
            if (stats != null)
            {
                if (_playerNameText != null)
                    _playerNameText.text = stats.Name.ToUpper();

                UpdatePlayerHealth(stats.CurrentHealth, stats.MaxHealth);
                stats.OnHealthChanged += UpdatePlayerHealth;
            }

            if (apPool != null)
            {
                _trackedApPool = apPool;
                UpdatePlayerAP(apPool.CurrentAP, apPool.MaxAP);
                apPool.OnAPChanged += UpdatePlayerAP;
            }

            _availableSkills = skills;
            PopulateSkillMenu();
            RefreshFreeAimButtonInteractable();
        }

        public void SetupEnemyStatus(CombatActorStats stats)
        {
            if (stats == null)
                return;

            if (_enemyNameText != null)
                _enemyNameText.text = stats.Name.ToUpper();

            UpdateEnemyHealth(stats.CurrentHealth, stats.MaxHealth);
            stats.OnHealthChanged += UpdateEnemyHealth;
        }

        public void UpdatePlayerHealth(int current, int max)
        {
            float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;

            if (_playerHpFill != null)
            {
                _playerHpFill.DOKill();
                DOTween.To(() => _playerHpFill.fillAmount, x => _playerHpFill.fillAmount = x, ratio, 0.2f).SetEase(Ease.OutQuad);
            }

            if (_playerHpText != null)
            {
                _playerHpText.text = $"HP  <b>{current}</b> / {max}";
            }
        }

        public void UpdateEnemyHealth(int current, int max)
        {
            float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;

            if (_enemyHpFill != null)
            {
                _enemyHpFill.DOKill();
                DOTween.To(() => _enemyHpFill.fillAmount, x => _enemyHpFill.fillAmount = x, ratio, 0.2f).SetEase(Ease.OutQuad);
            }

            if (_enemyHpText != null)
            {
                _enemyHpText.text = $"HP  <b>{current}</b> / {max}";
            }
        }

        public void UpdatePlayerAP(int current, int max)
        {
            if (_playerApText != null)
            {
                _playerApText.text = $"AP  <b>{current}</b> / {max}";
            }

            for (int i = 0; i < _apPipImages.Count; i++)
            {
                bool isFilled = i < current;
                _apPipImages[i].color = isFilled ? new Color(0.1f, 0.8f, 1f, 1f) : new Color(0.15f, 0.22f, 0.3f, 0.5f);
            }

            PopulateSkillMenu();
            RefreshFreeAimButtonInteractable();
        }

        public void UpdateTimelinePreview(List<CombatActorStats> upcoming)
        {
            if (upcoming != null)
            {
                _turnTimelineUI?.SetTimeline(upcoming);
            }
        }

        public void ActivateCurrentTurn(float duration = 0.22f)
        {
            _turnTimelineUI?.ActivateCurrentTurn(duration);
        }

        public void ReturnActiveTurnIcon(float duration = 0.14f)
        {
            _turnTimelineUI?.ReturnActiveIconToColumn(duration);
        }

        public void TransitionTimelineToNextTurn(IReadOnlyList<CombatActorStats> nextUpcoming, float totalDuration = 0.36f)
        {
            if (nextUpcoming != null)
            {
                _turnTimelineUI?.TransitionToNextTurn(nextUpcoming, totalDuration);
            }
        }

        public void SetCommandMenuVisible(bool visible)
        {
            if (_commandMenuRoot != null)
            {
                _commandMenuRoot.SetActive(visible);
            }

            if (!visible)
            {
                ShowSkillMenu(false);
            }

            if (_attackButton != null)
                _attackButton.interactable = visible;

            if (_skillsButton != null)
                _skillsButton.interactable = visible;

            if (_freeAimButton != null)
            {
                bool canAffordAim = _trackedApPool != null && _trackedApPool.CanSpend(_freeAimApCost);
                _freeAimButton.interactable = visible && _isFreeAimEnabled && canAffordAim;
            }

            if (_gradientButton != null)
                _gradientButton.interactable = visible && _isGradientReady;

            if (_stanceButton != null)
                _stanceButton.interactable = visible;
        }

        public void ShowSkillMenu(bool show)
        {
            if (_skillMenuRoot != null)
            {
                _skillMenuRoot.SetActive(show);
            }
        }

        private void PopulateSkillMenu()
        {
            if (_skillButtonsContainer == null || _availableSkills == null)
                return;

            for (int i = _skillButtonsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(_skillButtonsContainer.GetChild(i).gameObject);
            }

            foreach (SkillDefinitionSO skill in _availableSkills)
            {
                GameObject btnObj = new GameObject($"Btn_{skill.SkillName}");
                btnObj.transform.SetParent(_skillButtonsContainer, false);

                var rect = btnObj.AddComponent<RectTransform>();
                rect.sizeDelta = new Vector2(280f, 44f);

                var img = btnObj.AddComponent<Image>();
                img.color = new Color(0.18f, 0.16f, 0.28f, 0.95f);

                var btn = btnObj.AddComponent<Button>();
                bool canAfford = _trackedApPool != null && _trackedApPool.CanSpend(skill.APCost);
                btn.interactable = canAfford;

                var textObj = new GameObject("Text");
                textObj.transform.SetParent(btnObj.transform, false);
                var textRect = textObj.AddComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;

                var txt = textObj.AddComponent<TextMeshProUGUI>();
                txt.fontSize = 17;
                txt.fontStyle = FontStyles.Bold;
                txt.alignment = TextAlignmentOptions.Center;
                txt.text = $"{skill.SkillName}  <color=#00D0FF>[{skill.APCost} AP]</color>";

                if (!canAfford)
                {
                    txt.color = new Color(0.6f, 0.6f, 0.6f, 0.4f);
                    img.color = new Color(0.12f, 0.12f, 0.16f, 0.7f);
                }

                SkillDefinitionSO capturedSkill = skill;
                btn.onClick.AddListener(() =>
                {
                    ShowSkillMenu(false);
                    OnSkillSelected?.Invoke(capturedSkill);
                });
            }
        }

        public void SetFreeAimVisible(bool visible, int apCost = 1)
        {
            _isFreeAimEnabled = visible;
            _freeAimApCost = Mathf.Max(1, apCost);

            if (_freeAimButton != null)
            {
                _freeAimButton.gameObject.SetActive(visible);

                var label = _freeAimButton.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.text = $"FREE AIM  <color=#00D0FF>[{_freeAimApCost} AP]</color>";
                }
            }

            RefreshFreeAimButtonInteractable();
        }

        private void RefreshFreeAimButtonInteractable()
        {
            if (_freeAimButton == null)
                return;

            bool menuVisible = _commandMenuRoot != null && _commandMenuRoot.activeSelf;
            bool canAffordAim = _trackedApPool != null && _trackedApPool.CanSpend(_freeAimApCost);
            _freeAimButton.interactable = menuVisible && _isFreeAimEnabled && canAffordAim;
        }

        public void SetOverchargeVisible(bool visible)
        {
            if (_playerOverchargeText != null)
            {
                _playerOverchargeText.gameObject.SetActive(visible);
            }
        }

        public void UpdatePlayerOvercharge(int current, int max)
        {
            if (_playerOverchargeText != null)
            {
                string pips = "";
                for (int i = 0; i < max; i++)
                {
                    pips += i < current ? "<color=#FFE838>■</color> " : "<color=#444455>□</color> ";
                }
                _playerOverchargeText.text = $"OVERCHARGE: {pips}";
            }
        }

        public void UpdatePlayerStance(CombatStance stance)
        {
            if (_playerStanceText != null)
            {
                string colorHex = stance switch
                {
                    CombatStance.Offensive => "#FF5555",
                    CombatStance.Defensive => "#44D0FF",
                    CombatStance.Virtuoso => "#FFD700",
                    _ => "#CCCCCC"
                };
                _playerStanceText.text = $"STANCE: <color={colorHex}><b>{stance.ToString().ToUpper()}</b></color>";
            }

            if (_stanceButton != null)
            {
                var txt = _stanceButton.GetComponentInChildren<TMP_Text>();
                if (txt != null)
                {
                    txt.text = $"STANCE: {stance.ToString().Substring(0, 3).ToUpper()}";
                }
            }
        }

        public void UpdatePlayerStatuses(IReadOnlyList<ActiveStatusEffect> statuses)
        {
            if (_playerStatusText != null)
            {
                _playerStatusText.text = FormatStatusString(statuses);
            }
        }

        public void UpdateEnemyStatuses(IReadOnlyList<ActiveStatusEffect> statuses)
        {
            if (_enemyStatusText != null)
            {
                _enemyStatusText.text = FormatStatusString(statuses);
            }
        }

        private string FormatStatusString(IReadOnlyList<ActiveStatusEffect> statuses)
        {
            if (statuses == null || statuses.Count == 0)
                return string.Empty;

            var list = new List<string>();
            foreach (var s in statuses)
            {
                string color = s.Type switch
                {
                    StatusEffectType.Burn => "#FF5533",
                    StatusEffectType.Haste => "#33FF88",
                    StatusEffectType.Weaken => "#AA77FF",
                    StatusEffectType.Vulnerable => "#FF88AA",
                    _ => "#FFFFFF"
                };
                list.Add($"<color={color}>[{s.Type} {s.RemainingTurns}T]</color>");
            }
            return string.Join(" ", list);
        }

        public void UpdateGradient(int current, int max)
        {
            float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
            _isGradientReady = max > 0 && current >= max;

            if (_gradientFill != null)
            {
                _gradientFill.DOKill();
                DOTween.To(() => _gradientFill.fillAmount, x => _gradientFill.fillAmount = x, ratio, 0.25f).SetEase(Ease.OutQuad);
                _gradientFill.color = _isGradientReady
                    ? new Color(1f, 0.6f, 0f, 1f)
                    : new Color(0.55f, 0.2f, 0.9f, 1f);
            }

            if (_gradientText != null)
            {
                _gradientText.text = _isGradientReady
                    ? "<color=#FFA000><b>★ GRADIENT READY! ★</b></color>"
                    : $"GRADIENT  <b>{current}</b> / {max}";
            }

            if (_gradientButton != null && _commandMenuRoot != null && _commandMenuRoot.activeSelf)
            {
                _gradientButton.interactable = _isGradientReady;
            }
        }
    }
}


