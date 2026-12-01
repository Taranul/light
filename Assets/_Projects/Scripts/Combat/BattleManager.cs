using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Expedition33.Combat
{
    public class BattleManager : MonoBehaviour
    {
        [Header("Actor Data")]
        [SerializeField] private CombatActorDataSO _playerData;
        [SerializeField] private CombatActorDataSO _enemyData;

        [Header("Scene Views")]
        [SerializeField] private CombatActorView _playerView;
        [SerializeField] private CombatActorView _enemyView;

        [Header("Subsystems")]
        [SerializeField] private CombatHUD _hud;
        [SerializeField] private CombatAudioPlayer _audioPlayer;
        [SerializeField] private GameFeelManager _gameFeel;
        [SerializeField] private InputBuffer _inputBuffer;
        [SerializeField] private TimingVisualizerUI _timingVisualizer;
        [SerializeField] private CombatCameraController _cameraController;
        [SerializeField] private FreeAimHUD _freeAimHUD;
        [SerializeField] private BattleResultScreen _resultScreen;
        [SerializeField] private DebugCheatPanel _cheatPanel;

        [Header("Skills & Patterns")]
        [SerializeField] private List<SkillDefinitionSO> _playerSkills;
        [SerializeField] private EnemyAttackPatternSO[] _enemyAttackPatterns;

        [Header("Pictos & Luminas Loadout")]
        [SerializeField] private List<PictoDefinitionSO> _equippedPictos;
        [SerializeField] private List<LuminaDefinitionSO> _equippedLuminas;

        [Header("Level Options")]
        [SerializeField] private bool _allowFreeAim = true;

        private BattleStateMachine _stateMachine;
        private TurnTimeline _timeline;
        private ActionPointPool _apPool;
        private CombatActorStats _playerStats;
        private CombatActorStats _enemyStats;
        private readonly List<ICharacterMechanic> _playerMechanics = new();
        private StanceController _playerStanceController;
        private StatusEffectController _playerStatusController;
        private StatusEffectController _enemyStatusController;
        private GradientMeter _gradientMeter;
        private PictoLoadout _playerLoadout;

        private bool _playerActionChosen;
        private CombatActionType _selectedAction;
        private SkillDefinitionSO _selectedSkill;
        private int _enemyTurnCounter;

        public CombatActorStats PlayerStats => _playerStats;
        public CombatActorStats EnemyStats => _enemyStats;
        public ActionPointPool APPool => _apPool;
        public BattleStateMachine StateMachine => _stateMachine;
        public IReadOnlyList<ICharacterMechanic> PlayerMechanics => _playerMechanics;
        public StanceController PlayerStanceController => _playerStanceController;
        public StatusEffectController PlayerStatusController => _playerStatusController;
        public StatusEffectController EnemyStatusController => _enemyStatusController;
        public GradientMeter GradientMeter => _gradientMeter;
        public PictoLoadout PlayerLoadout => _playerLoadout;
        public BattleResultScreen ResultScreen => _resultScreen;
        public DebugCheatPanel CheatPanel => _cheatPanel;
        public bool AllowFreeAim => _allowFreeAim;

        public T GetPlayerMechanic<T>() where T : class, ICharacterMechanic
        {
            foreach (var mechanic in _playerMechanics)
            {
                if (mechanic is T typed)
                    return typed;
            }
            return null;
        }

        private FreeAimMechanic GetActiveFreeAimMechanic()
        {
            foreach (var mechanic in _playerMechanics)
            {
                if (mechanic is FreeAimMechanic freeAim && freeAim.IsEnabled)
                    return freeAim;
            }
            return null;
        }

        private void Awake()
        {
            Application.runInBackground = true;
        }

        private void Start()
        {
            InitializeBattle();
        }

        private void InitializeBattle()
        {
            _stateMachine = new BattleStateMachine(BattleState.Intro);
            _timeline = new TurnTimeline();
            _apPool = new ActionPointPool(maxAP: 6, startingAP: 2);

            // Setup player stats
            if (_playerData != null)
            {
                _playerStats = _playerData.CreateStats();
            }
            else
            {
                _playerStats = new CombatActorStats("Gustave", 120, 25, 6, 12, true);
            }

            // Setup enemy stats
            if (_enemyData != null)
            {
                _enemyStats = _enemyData.CreateStats();
            }
            else
            {
                _enemyStats = new CombatActorStats("Expedition Stalker", 90, 18, 4, 9, false);
            }

            // Setup default skills if none assigned
            if (_playerSkills == null || _playerSkills.Count == 0)
            {
                CreateFallbackSkills();
            }

            // Ensure fallback default patterns if none configured
            if (_enemyAttackPatterns == null || _enemyAttackPatterns.Length == 0)
            {
                CreateFallbackPatterns();
            }

            // Setup views with per-actor animation sets and defense configs
            Color playerTint = _playerData != null ? _playerData.TintColor : new Color(0.85f, 0.95f, 1f);
            Color enemyTint = _enemyData != null ? _enemyData.TintColor : new Color(1f, 0.55f, 0.55f);

            _playerView.Initialize(
                _playerStats,
                playerTint,
                _playerData != null ? _playerData.AnimationSet : null,
                _playerData != null ? _playerData.DefenseTimingConfig : null
            );
            _enemyView.Initialize(
                _enemyStats,
                enemyTint,
                _enemyData != null ? _enemyData.AnimationSet : null
            );

            _playerView.PlayIdle();
            _enemyView.PlayIdle();
            _timingVisualizer?.Hide();

            // Register into timeline
            _timeline.RegisterActor(_playerStats);
            _timeline.RegisterActor(_enemyStats);

            // Setup Milestone 5 Mechanics
            _playerStanceController = new StanceController(CombatStance.Balanced);
            _playerStatusController = new StatusEffectController();
            _enemyStatusController = new StatusEffectController();

            _playerStanceController.OnStanceChanged += stance =>
            {
                _hud?.UpdatePlayerStance(stance);
            };

            // Setup Milestone 6: Gradient Meter & Picto Loadout
            _gradientMeter = new GradientMeter(maxCharge: 100);
            _gradientMeter.OnGradientChanged += (cur, max) =>
            {
                _hud?.UpdateGradient(cur, max);
            };
            _gradientMeter.OnGradientReady += () =>
            {
                _audioPlayer?.PlayEnergySurge();
            };

            _playerLoadout = new PictoLoadout(maxLuminaPoints: 10);
            if (_equippedPictos != null && _equippedPictos.Count > 0)
            {
                foreach (var p in _equippedPictos)
                    _playerLoadout.TryEquipPicto(p);
            }
            else
            {
                CreateFallbackLoadout();
            }

            if (_equippedLuminas != null && _equippedLuminas.Count > 0)
            {
                foreach (var l in _equippedLuminas)
                    _playerLoadout.TryEquipLumina(l);
            }

            // Register Cheat Panel
            if (_cheatPanel != null)
            {
                _cheatPanel.Register(_apPool, _gradientMeter, _playerStats);
            }

            // Connect Result Screen
            if (_resultScreen != null)
            {
                _resultScreen.OnRetryRequested += HandleRetryBattle;
            }

            // Connect HUD
            if (_hud != null)
            {
                _hud.SetupPlayerStatus(_playerStats, _apPool, _playerSkills);
                _hud.SetupEnemyStatus(_enemyStats);
                _hud.OnAttackSelected += HandlePlayerAttackSelected;
                _hud.OnSkillSelected += HandlePlayerSkillSelected;
                _hud.OnFreeAimSelected += HandlePlayerFreeAimSelected;
                _hud.OnGradientSelected += HandlePlayerGradientSelected;
                _hud.OnStanceToggleRequested += HandleStanceToggleRequested;

                _hud.SetOverchargeVisible(false);
                _hud.SetFreeAimVisible(false);
                _hud.UpdatePlayerStance(_playerStanceController.CurrentStance);
                _hud.UpdateGradient(_gradientMeter.CurrentCharge, _gradientMeter.MaxCharge);
            }

            _freeAimHUD?.Hide();

            InitializePlayerMechanics();

            RefreshTimelineHUD();

            StartCoroutine(BattleRoutine());
        }

        private void InitializePlayerMechanics()
        {
            CleanupPlayerMechanics();

            if (_playerData == null || _playerData.Mechanics == null)
                return;

            var context = new CombatMechanicContext(
                _playerView,
                _hud,
                _audioPlayer,
                _playerLoadout,
                _cheatPanel,
                _apPool,
                _enemyStats,
                _cameraController,
                _freeAimHUD,
                ApplyDamageToEnemy,
                _allowFreeAim);
            foreach (var mechanicAsset in _playerData.Mechanics)
            {
                if (mechanicAsset == null)
                    continue;

                ICharacterMechanic runtimeMechanic = mechanicAsset.CreateRuntimeMechanic();
                if (runtimeMechanic == null)
                    continue;

                runtimeMechanic.Initialize(context);
                _playerMechanics.Add(runtimeMechanic);
            }
        }

        private void CleanupPlayerMechanics()
        {
            foreach (var mechanic in _playerMechanics)
            {
                mechanic?.Cleanup();
            }
            _playerMechanics.Clear();
        }

        private void CreateFallbackLoadout()
        {
            var p1 = PictoDefinitionSO.Create(
                "Painter's Vigor",
                "Enhances physical strike force and builds extra Gradient on parry.",
                luminaCost: 2,
                atkBonus: 0.12f,
                defBonus: 0.08f,
                passive: PictoPassiveType.GradientOnParry,
                passiveValue: 15f
            );
            var p2 = PictoDefinitionSO.Create(
                "Cadence of Lumiere",
                "Extends parry window by 40ms and drains life on successful strikes.",
                luminaCost: 3,
                atkBonus: 0.05f,
                passive: PictoPassiveType.LifeSteal,
                passiveValue: 0.20f
            );
            var l1 = LuminaDefinitionSO.Create(
                "Lumina of Flow",
                "Generates +1 AP on player turn start.",
                cost: 2,
                effect: LuminaEffectType.APPerTurn,
                value: 1f
            );
            var l2 = LuminaDefinitionSO.Create(
                "Lumina of Radiance",
                "Builds +5 bonus Gradient charge on every hit.",
                cost: 1,
                effect: LuminaEffectType.GradientOnHit,
                value: 5f
            );

            _playerLoadout.TryEquipPicto(p1);
            _playerLoadout.TryEquipPicto(p2);
            _playerLoadout.TryEquipLumina(l1);
            _playerLoadout.TryEquipLumina(l2);
        }

        private void CreateFallbackSkills()
        {
            _playerSkills = new List<SkillDefinitionSO>
            {
                SkillDefinitionSO.CreateSkill("Heavy Cleave", 3, 2.2f, "Heavy devastating blow with concentrated force.", status: StatusEffectType.Burn, statusDuration: 2, consumesOvercharge: false),
                SkillDefinitionSO.CreateSkill("Swift Flurry", 2, 1.5f, "Quick dual-hit flurry inflicting Weaken.", status: StatusEffectType.Weaken, statusDuration: 2, consumesOvercharge: false)
            };
        }

        private void CreateFallbackPatterns()
        {
            var p1 = EnemyAttackPatternSO.CreateDefaultPattern("Stalker Claw Combo", AttackTelegraphType.Standard, 1.0f, 22);
            var p2 = EnemyAttackPatternSO.CreateDefaultPattern("Ground Shockwave", AttackTelegraphType.GroundSweep, 1.1f, 26);
            _enemyAttackPatterns = new[] { p1, p2 };
        }

        private bool CanSelectPlayerAction()
        {
            return _stateMachine != null
                && _stateMachine.CurrentState == BattleState.PlayerTurn
                && !_playerActionChosen;
        }

        private void HandlePlayerAttackSelected()
        {
            if (!CanSelectPlayerAction())
                return;

            _audioPlayer?.PlayButtonClick();
            _selectedAction = CombatActionType.Attack;
            _selectedSkill = null;
            _playerActionChosen = true;
        }

        private void HandlePlayerSkillSelected(SkillDefinitionSO skill)
        {
            if (!CanSelectPlayerAction() || skill == null)
                return;

            _audioPlayer?.PlayButtonClick();
            if (_apPool.CanSpend(skill.APCost))
            {
                _selectedAction = CombatActionType.Skill;
                _selectedSkill = skill;
                _playerActionChosen = true;
            }
        }

        private void HandlePlayerFreeAimSelected()
        {
            FreeAimMechanic freeAim = GetActiveFreeAimMechanic();
            if (!CanSelectPlayerAction() || freeAim == null)
                return;

            _audioPlayer?.PlayButtonClick();
            if (freeAim.CanEnterFreeAim(_apPool))
            {
                _selectedAction = CombatActionType.FreeAim;
                _selectedSkill = null;
                _playerActionChosen = true;
            }
        }

        private void HandlePlayerGradientSelected()
        {
            if (!CanSelectPlayerAction())
                return;

            _audioPlayer?.PlayButtonClick();
            if (_gradientMeter != null && _gradientMeter.IsReady)
            {
                _selectedAction = CombatActionType.GradientAttack;
                _selectedSkill = null;
                _playerActionChosen = true;
            }
        }

        private void HandleRetryBattle()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void HandleStanceToggleRequested()
        {
            var next = _playerStanceController.CycleNextStance();
            _audioPlayer?.PlayStanceSwitch();
            FloatingCombatText.Spawn(_playerView.transform.position + Vector3.up * 1.8f, $"STANCE: {next}", Color.white, 1.2f);
        }

        private void ApplyDamageToEnemy(
            float baseDamageMultiplier,
            bool isCrit,
            string actionLabel,
            Vector3 hitPosition)
        {
            float stanceAtk = _playerStanceController != null ? _playerStanceController.GetAttackMultiplier() : 1.0f;
            float statusAtk = _playerStatusController != null ? _playerStatusController.GetAttackMultiplier() : 1.0f;
            float incomingMod = _enemyStatusController != null ? _enemyStatusController.GetIncomingDamageMultiplier() : 1.0f;
            float pictoAtk = _playerLoadout != null ? (1.0f + _playerLoadout.GetTotalAttackBonus()) : 1.0f;

            float combinedMultiplier = baseDamageMultiplier * stanceAtk * statusAtk * incomingMod * pictoAtk;

            DamageResult result = DamageCalculator.CalculateDamage(_playerStats, _enemyStats, combinedMultiplier, isCrit);
            _enemyStats.ApplyDamage(result.MitigatedDamage);

            // Life Steal passive from equipped Pictos
            if (_playerLoadout != null)
            {
                foreach (var picto in _playerLoadout.Pictos)
                {
                    if (picto.PassiveType == PictoPassiveType.LifeSteal && picto.PassiveValue > 0f)
                    {
                        int heal = Mathf.RoundToInt(result.MitigatedDamage * picto.PassiveValue);
                        if (heal > 0 && !_playerStats.IsDefeated)
                        {
                            _playerStats.Heal(heal);
                            FloatingCombatText.Spawn(_playerView.transform.position + Vector3.up * 1.8f, $"+{heal} HP", Color.green, 1.1f);
                        }
                    }
                }
            }

            // Build team Gradient charge on hit
            int gradHitBonus = _playerLoadout != null ? _playerLoadout.GetGradientOnHitBonus() : 0;
            _gradientMeter?.AddCharge(12 + gradHitBonus);

            _enemyView.PlayHitReact(isCrit);
            _enemyView.FlashColor(isCrit ? Color.yellow : Color.red, 0.25f);
            _audioPlayer?.PlayHit();
            _gameFeel?.TriggerHitStop(isCrit);
            _gameFeel?.TriggerCameraShake(isCrit ? 1.5f : 1.0f);

            string critTag = isCrit ? " [CRIT]" : "";
            string labelTag = !string.IsNullOrEmpty(actionLabel) ? $" [{actionLabel.ToUpper()}]" : "";

            Color textColor = isCrit ? Color.yellow : Color.white;

            FloatingCombatText.Spawn(
                hitPosition,
                $"-{result.MitigatedDamage}{labelTag}{critTag}",
                textColor,
                isCrit ? 1.5f : 1.1f
            );
        }

        private void RefreshTimelineHUD()
        {
            if (_hud != null && _timeline != null)
            {
                List<CombatActorStats> upcoming = _timeline.PreviewUpcomingTurns(6);
                _hud.UpdateTimelinePreview(upcoming);
            }
        }

        private IEnumerator BattleRoutine()
        {
            yield return new WaitForSeconds(0.45f);

            bool isFirstTurn = true;

            while (!_playerStats.IsDefeated && !_enemyStats.IsDefeated)
            {
                if (isFirstTurn)
                {
                    RefreshTimelineHUD();
                }

                CombatActorStats activeActor = _timeline.GetNextTurnActor();
                if (activeActor == null)
                    break;

                if (isFirstTurn)
                {
                    _hud?.ActivateCurrentTurn(0.24f);
                    _cameraController?.BlendToTurn(activeActor.IsPlayer, 0.40f);
                    isFirstTurn = false;
                }

                if (activeActor.IsPlayer)
                {
                    yield return PlayerTurnRoutine();
                }
                else
                {
                    yield return EnemyTurnRoutine();
                }

                _stateMachine.ChangeState(BattleState.TurnEnd);

                if (_playerStats.IsDefeated || _enemyStats.IsDefeated)
                {
                    _hud?.ReturnActiveTurnIcon(0.16f);
                    _cameraController?.BlendToDefault(0.45f, null);
                    yield return new WaitForSeconds(0.20f);
                    break;
                }

                List<CombatActorStats> nextUpcoming = _timeline.PreviewUpcomingTurns(6);
                bool nextIsPlayer = nextUpcoming.Count > 0 && nextUpcoming[0].IsPlayer;
                _hud?.TransitionTimelineToNextTurn(nextUpcoming, 0.36f);
                _cameraController?.BlendToTurn(nextIsPlayer, 0.38f);
                yield return new WaitForSeconds(0.38f);
            }

            // Battle resolution
            if (_enemyStats.IsDefeated)
            {
                _stateMachine.ChangeState(BattleState.Victory);
                _enemyView.PlayDeath();
                _audioPlayer?.PlayVictory();
                yield return new WaitForSeconds(0.8f);
                _resultScreen?.ShowVictory();
            }
            else if (_playerStats.IsDefeated)
            {
                _stateMachine.ChangeState(BattleState.Defeat);
                _playerView.PlayDeath();
                _audioPlayer?.PlayDefeat();
                yield return new WaitForSeconds(0.8f);
                _resultScreen?.ShowDefeat();
            }
        }

        private IEnumerator PlayerTurnRoutine()
        {
            _stateMachine.ChangeState(BattleState.PlayerTurn);
            _audioPlayer?.PlayTurnStart();

            // Status effects on turn start
            _playerStatusController.ProcessTurnStart(_playerStats);
            _hud?.UpdatePlayerStatuses(_playerStatusController.ActiveEffects);

            if (_playerStats.IsDefeated)
                yield break;

            // Stance bonus AP (e.g. Virtuoso stance)
            int bonusAP = _playerStanceController.GetBonusAPGeneration();
            if (bonusAP > 0)
            {
                _apPool.Generate(bonusAP);
            }

            // Lumina bonus AP (e.g. Lumina of Flow)
            int luminaAP = _playerLoadout != null ? _playerLoadout.GetBonusAPPerTurn() : 0;
            if (luminaAP > 0)
            {
                _apPool.Generate(luminaAP);
            }

            _hud?.SetCommandMenuVisible(true);

            _playerActionChosen = false;
            while (!_playerActionChosen)
            {
                yield return null;
            }

            _hud?.SetCommandMenuVisible(false);
            _stateMachine.ChangeState(BattleState.ActionExecuting);

            if (_selectedAction == CombatActionType.Attack)
            {
                yield return ExecutePlayerBasicAttack();
            }
            else if (_selectedAction == CombatActionType.Skill && _selectedSkill != null)
            {
                yield return ExecutePlayerSkill(_selectedSkill);
            }
            else if (_selectedAction == CombatActionType.FreeAim)
            {
                yield return ExecutePlayerFreeAim();
            }
            else if (_selectedAction == CombatActionType.GradientAttack)
            {
                yield return ExecutePlayerGradientAttack();
            }
        }

        private IEnumerator ExecutePlayerBasicAttack()
        {
            _apPool.Generate(1);
            _audioPlayer?.PlayAPGain();

            AttackActionConfig config = ResolvePlayerBasicAttackConfig();
            yield return ExecutePlayerAttackRoutine(config, (strike, _) =>
            {
                ApplyDamageToEnemy(1f, false, "Strike", _enemyView.transform.position);
            });
        }

        private IEnumerator ExecutePlayerSkill(SkillDefinitionSO skill)
        {
            _apPool.TrySpend(skill.APCost);

            AttackActionConfig config = skill.ResolveActionConfig();
            int strikeCount = config.HasConfiguredStrikes ? config.Strikes.Length : 1;

            float extraMultiplier = 0f;
            foreach (var mechanic in _playerMechanics)
            {
                mechanic.ModifySkillMultiplier(skill, ref extraMultiplier);
            }

            float totalMultiplier = skill.DamageMultiplier + extraMultiplier;

            yield return ExecutePlayerAttackRoutine(config, (strike, strikeIndex) =>
            {
                if (_enemyStats.IsDefeated)
                    return;

                float fraction = strike != null && strike.DamageFraction > 0f
                    ? strike.DamageFraction
                    : 1f / Mathf.Max(1, strikeCount);
                float strikeMult = totalMultiplier * fraction;
                bool isFinalStrike = strikeIndex >= strikeCount - 1;

                ApplyDamageToEnemy(strikeMult, false, skill.SkillName, _enemyView.transform.position);

                if (isFinalStrike && skill.InflictedStatus != StatusEffectType.None && !_enemyStats.IsDefeated)
                {
                    _enemyStatusController.ApplyStatus(skill.InflictedStatus, skill.StatusDuration, potency: 10);
                    _hud?.UpdateEnemyStatuses(_enemyStatusController.ActiveEffects);
                }
            });
        }

        private IEnumerator ExecutePlayerFreeAim()
        {
            FreeAimMechanic freeAim = GetActiveFreeAimMechanic();
            if (freeAim == null)
                yield break;

            yield return freeAim.ExecuteRoutine();
        }

        private IEnumerator ExecutePlayerGradientAttack()
        {
            if (_gradientMeter == null || !_gradientMeter.ConsumeForSuperAttack())
                yield break;

            _audioPlayer?.PlayEnergySurge();

            bool camReady = false;
            if (_cameraController != null)
            {
                _cameraController.BlendToFreeAim(0.25f, () => camReady = true);
            }
            else
            {
                camReady = true;
            }
            while (!camReady) yield return null;

            yield return new WaitForSeconds(0.15f);

            AttackActionConfig config = ResolvePlayerGradientAttackConfig();
            int strikeCount = config.HasConfiguredStrikes ? config.Strikes.Length : 1;

            yield return ExecutePlayerAttackRoutine(config, (strike, strikeIndex) =>
            {
                if (_enemyStats.IsDefeated)
                    return;

                bool isFinalStrike = strikeIndex >= strikeCount - 1;
                if (!isFinalStrike)
                {
                    _audioPlayer?.PlayHit();
                    _gameFeel?.TriggerHitStop(false);
                    _gameFeel?.TriggerCameraShake(1.5f);
                    _enemyView.PlayHitReact(false);
                    _enemyView.FlashColor(Color.yellow, 0.2f);
                    FloatingCombatText.Spawn(_enemyView.transform.position + Vector3.up * 1.2f, "LUMIERE...", Color.yellow, 0.8f);
                }
                else
                {
                    _audioPlayer?.PlayWeakPointHit();
                    ApplyDamageToEnemy(3.6f, true, "Lumiere Eclipse", _enemyView.transform.position);
                }
            }, restoreCameraOnReturn: true);
        }

        private IEnumerator ExecutePlayerAttackRoutine(
            AttackActionConfig config,
            Action<StrikePhaseData, int> onStrikeImpact,
            bool restoreCameraOnReturn = false)
        {
            _cameraController?.BlendToPlayerAction(0.32f);

            if (config.UseApproach && config.ApproachDuration > 0f)
            {
                bool arrived = false;
                _playerView.AnimateApproach(_enemyView.HomePosition, config.ApproachDuration, () => arrived = true, config.StopDistance);
                while (!arrived)
                    yield return null;
            }

            _playerView.LocomotionDriver?.CaptureAttackAnchor();

            bool attackDone = false;
            int impactIndex = 0;

            _playerView.AnimationDriver.PlayAttack(
                config,
                externalSpeedMultiplier: 1f,
                onTelegraphCue: null,
                onStrikeStart: null,
                onStrikeImpact: strike =>
                {
                    onStrikeImpact?.Invoke(strike, impactIndex);
                    impactIndex++;
                },
                onStrikeEnd: null,
                onNormalizedProgress: progress =>
                {
                    float curveVal = config.LungeCurve != null ? config.LungeCurve.Evaluate(progress) : progress;
                    _playerView.LocomotionDriver?.ApplyAttackLunge(_enemyView.HomePosition, config.LungeDistance, curveVal, config.StopDistance);
                },
                onComplete: () => attackDone = true
            );

            while (!attackDone)
                yield return null;

            if (!_enemyStats.IsDefeated)
            {
                _enemyView.PlayIdle();
            }

            bool returned = !config.UseApproach || config.ReturnDuration <= 0f;
            if (!returned)
            {
                _playerView.AnimateReturn(config.ReturnDuration, () => returned = true);
            }

            bool camReturned = true;
            if (restoreCameraOnReturn && _cameraController != null)
            {
                camReturned = false;
                if (_enemyStats.IsDefeated)
                    _cameraController.BlendToDefault(0.35f, () => camReturned = true);
                else
                    _cameraController.BlendToPlayerTurn(0.35f, () => camReturned = true, triggerTurnPunch: false);
            }
            else
            {
                _cameraController?.BlendToPlayerTurn(0.38f, null, triggerTurnPunch: false);
            }

            while (!returned || !camReturned)
                yield return null;
        }

        private AttackActionConfig ResolvePlayerBasicAttackConfig()
        {
            if (_playerData != null && _playerData.BasicAttackConfig != null && _playerData.BasicAttackConfig.HasConfiguredStrikes)
                return _playerData.BasicAttackConfig;

            return AttackActionConfig.CreateDefault(
                clip: null,
                fallbackDuration: 1.15f,
                speedScale: 1.35f,
                impactNormalized: 0.56f,
                telegraphType: AttackTelegraphType.Standard,
                damage: 20,
                approachDuration: 0.40f,
                stopDistance: 1.65f,
                lungeDistance: 0.25f
            );
        }

        private AttackActionConfig ResolvePlayerGradientAttackConfig()
        {
            if (_playerData != null && _playerData.GradientAttackConfig != null && _playerData.GradientAttackConfig.HasConfiguredStrikes)
                return _playerData.GradientAttackConfig;

            var strikes = new[]
            {
                new StrikePhaseData(0.22f, 0.32f, 0.38f, 0.44f, 0, AttackTelegraphType.Standard, 0f, "Lumiere", false, 1.5f),
                new StrikePhaseData(0.50f, 0.62f, 0.68f, 0.78f, 0, AttackTelegraphType.Standard, 1f, "Lumiere Eclipse", true, 1.8f)
            };

            return AttackActionConfig.CreateMultiStrike(
                clip: null,
                fallbackDuration: 1.3f,
                speedScale: 1.55f,
                strikes: strikes,
                startNormalized: 0.15f,
                approachDuration: 0.28f,
                stopDistance: 1.60f,
                lungeDistance: 0.35f
            );
        }

        private IEnumerator EnemyTurnRoutine()
        {
            _stateMachine.ChangeState(BattleState.EnemyTurn);

            _enemyStatusController.ProcessTurnStart(_enemyStats);
            _hud?.UpdateEnemyStatuses(_enemyStatusController.ActiveEffects);

            if (_enemyStats.IsDefeated)
            {
                yield break;
            }

            EnemyAttackPatternSO pattern = _enemyAttackPatterns[_enemyTurnCounter % _enemyAttackPatterns.Length];
            _enemyTurnCounter++;

            yield return new WaitForSeconds(0.55f);

            _stateMachine.ChangeState(BattleState.ActionExecuting);
            yield return ExecuteEnemyAttackPatternWithActiveDefense(pattern);
        }

        private IEnumerator ExecuteEnemyAttackPatternWithActiveDefense(EnemyAttackPatternSO pattern)
        {
            _cameraController?.BlendToEnemyAttack(0.36f);

            AttackActionConfig config = pattern.ResolveActionConfig();
            if (config.UseApproach && config.ApproachDuration > 0f)
            {
                bool arrived = false;
                _enemyView.AnimateApproach(_playerView.HomePosition, config.ApproachDuration, () => arrived = true, config.StopDistance);
                while (!arrived)
                    yield return null;
            }

            _enemyView.LocomotionDriver?.CaptureAttackAnchor();
            _playerView.DefenseTracker?.BeginAttackSequence();

            float enemySpeedMult = _cheatPanel != null ? _cheatPanel.EnemyAttackSpeedMultiplier : 1f;
            AttackTimelineSampler sampler = config.CreateSampler(enemySpeedMult);
            StrikePhaseData[] strikes = config.Strikes ?? Array.Empty<StrikePhaseData>();
            int strikeCount = strikes.Length;

            float stanceParryWindowMult = _playerStanceController != null ? _playerStanceController.GetParryWindowMultiplier() : 1.0f;
            float cheatParryMult = _cheatPanel != null ? _cheatPanel.GetDebugParryWindowMultiplier() : 1.0f;
            float pictoParryExt = _playerLoadout != null ? _playerLoadout.GetParryWindowExtension() : 0f;
            float parryWindowMult = stanceParryWindowMult * cheatParryMult * (1.0f + pictoParryExt);

            bool attackDone = false;
            bool interruptedByParryCounter = false;
            int activeStrikeIndex = 0;
            bool strikeWindowActive = false;
            bool currentStrikeResolved = false;
            float attackElapsed = 0f;
            StrikeWindow activeStrikeWindow = default;
            StrikePhaseData activeStrikeData = null;

            bool ShouldShowDebugBar() => _timingVisualizer != null && _cheatPanel != null && _cheatPanel.ShowDebugTimingBar;

            void ShowDebugBarForStrike(StrikePhaseData strike)
            {
                if (!ShouldShowDebugBar() || strike == null)
                    return;

                float cueSec = sampler.NormalizedToSeconds(strike.TelegraphCueNormalized);
                float impactSec = sampler.NormalizedToSeconds(strike.ImpactNormalized);
                float endSec = sampler.NormalizedToSeconds(strike.ActiveEndNormalized);
                float windowSpan = Mathf.Max(0.25f, endSec - cueSec + 0.15f);

                float hitNorm = Mathf.Clamp01((impactSec - cueSec) / windowSpan);
                float primaryHalf = strike.TelegraphType == AttackTelegraphType.GroundSweep
                    ? strike.JumpHalfWindow
                    : strike.ParryHalfWindow * parryWindowMult;
                _timingVisualizer.Show(
                    pattern.AttackName,
                    strike.TelegraphType,
                    hitNorm,
                    primaryHalf / windowSpan,
                    strike.DodgeHalfWindow / windowSpan
                );
            }

            void HandleResolvedDefense(DefenseOutcome outcome, StrikePhaseData strike, int strikeIdx)
            {
                currentStrikeResolved = true;
                if (ShouldShowDebugBar())
                {
                    _timingVisualizer.ShowResult(outcome);
                }

                if (outcome == DefenseOutcome.ParrySuccess)
                {
                    ApplyParrySuccessFeedback();
                    bool isFinalStrike = strikeIdx >= strikeCount - 1;
                    if (isFinalStrike)
                    {
                        interruptedByParryCounter = true;
                        attackDone = true;
                        _enemyView.AnimationDriver.CancelActiveAttack(invokeComplete: false);
                        _enemyView.PlayHitReact(true);
                    }
                }
                else if (outcome == DefenseOutcome.DodgeSuccess)
                {
                    ApplyDodgeSuccessFeedback();
                }
                else if (outcome == DefenseOutcome.JumpSuccess)
                {
                    ApplyJumpSuccessFeedback();
                }
                else
                {
                    ApplyPlayerHitTaken(strike);
                }
            }

            if (_inputBuffer != null)
            {
                _inputBuffer.Clear();
                _inputBuffer.SetListening(true);
            }

            _enemyView.AnimationDriver.PlayAttack(
                config,
                externalSpeedMultiplier: enemySpeedMult,
                onTelegraphCue: strike =>
                {
                    activeStrikeData = strike;
                    _enemyView.PlayTelegraph(strike, _audioPlayer);
                    ShowDebugBarForStrike(strike);
                },
                onStrikeStart: strike =>
                {
                    activeStrikeData = strike;
                    activeStrikeWindow = strike.ToStrikeWindow(sampler);
                    strikeWindowActive = true;
                    currentStrikeResolved = false;

                    if (_playerView.DefenseTracker != null && _playerView.DefenseTracker.ActiveWindow.Action != DefenseActionType.None)
                    {
                        DefenseOutcome earlyOutcome = _playerView.DefenseTracker.EvaluateCurrentStrike(activeStrikeWindow, parryWindowMult);
                        if (earlyOutcome == DefenseOutcome.ParrySuccess
                            || earlyOutcome == DefenseOutcome.DodgeSuccess
                            || earlyOutcome == DefenseOutcome.JumpSuccess)
                        {
                            HandleResolvedDefense(earlyOutcome, strike, activeStrikeIndex);
                        }
                    }
                },
                onStrikeImpact: strike =>
                {
                    if (!currentStrikeResolved && strikeWindowActive)
                    {
                        DefenseOutcome impactOutcome = _playerView.DefenseTracker != null
                            ? _playerView.DefenseTracker.EvaluateCurrentStrike(activeStrikeWindow, parryWindowMult)
                            : DefenseOutcome.Miss;

                        DefenseWindow currentDef = _playerView.DefenseTracker != null
                            ? _playerView.DefenseTracker.ActiveWindow
                            : default;
                        bool earlyWhiffedInRecovery = impactOutcome == DefenseOutcome.Miss
                            && currentDef.Action != DefenseActionType.None
                            && currentDef.ActiveEndTime < activeStrikeWindow.ImpactTime;

                        if (impactOutcome != DefenseOutcome.Miss || earlyWhiffedInRecovery)
                        {
                            HandleResolvedDefense(impactOutcome, strike, activeStrikeIndex);
                        }
                    }
                },
                onStrikeEnd: strike =>
                {
                    if (!currentStrikeResolved)
                    {
                        DefenseOutcome lateOutcome = _playerView.DefenseTracker != null
                            ? _playerView.DefenseTracker.EvaluateCurrentStrike(activeStrikeWindow, parryWindowMult)
                            : DefenseOutcome.Miss;
                        HandleResolvedDefense(lateOutcome, strike, activeStrikeIndex);
                    }

                    strikeWindowActive = false;
                    activeStrikeIndex++;
                    _playerView.DefenseTracker?.BeginNextStrike();
                },
                onNormalizedProgress: progress =>
                {
                    float curveVal = config.LungeCurve != null ? config.LungeCurve.Evaluate(progress) : progress;
                    _enemyView.LocomotionDriver?.ApplyAttackLunge(_playerView.HomePosition, config.LungeDistance, curveVal, config.StopDistance);

                    if (ShouldShowDebugBar() && activeStrikeData != null)
                    {
                        float cueSec = sampler.NormalizedToSeconds(activeStrikeData.TelegraphCueNormalized);
                        float endSec = sampler.NormalizedToSeconds(activeStrikeData.ActiveEndNormalized);
                        float windowSpan = Mathf.Max(0.25f, endSec - cueSec + 0.15f);
                        _timingVisualizer.SetCursorProgress(Mathf.Clamp01((attackElapsed - cueSec) / windowSpan));
                    }
                },
                onComplete: () => attackDone = true
            );

            while (!attackDone && !_playerStats.IsDefeated)
            {
                attackElapsed += Time.deltaTime;

                if (_inputBuffer != null && _inputBuffer.TryConsumeInput(Time.unscaledTime, out DefenseActionType action, out float inputTs))
                {
                    float inputAge = Mathf.Max(0f, Time.unscaledTime - inputTs);
                    float adjustedInputTime = Mathf.Max(0f, attackElapsed - inputAge);
                    bool triggered = _playerView.TryTriggerDefense(action, adjustedInputTime);
                    if (triggered && strikeWindowActive && !currentStrikeResolved && activeStrikeData != null)
                    {
                        DefenseOutcome reactiveOutcome = _playerView.DefenseTracker.EvaluateCurrentStrike(activeStrikeWindow, parryWindowMult);
                        if (reactiveOutcome == DefenseOutcome.ParrySuccess
                            || reactiveOutcome == DefenseOutcome.DodgeSuccess
                            || reactiveOutcome == DefenseOutcome.JumpSuccess)
                        {
                            HandleResolvedDefense(reactiveOutcome, activeStrikeData, activeStrikeIndex);
                        }
                    }
                }

                yield return null;
            }

            if (_inputBuffer != null)
            {
                _inputBuffer.SetListening(false);
            }

            _timingVisualizer?.Hide();

            if (interruptedByParryCounter && !_playerStats.IsDefeated)
            {
                yield return new WaitForSeconds(0.18f);
                yield return ExecutePlayerCounterAttackRoutine();
            }

            if (!_playerStats.IsDefeated)
            {
                _playerView.PlayIdle();
            }

            if (config.UseApproach && config.ReturnDuration > 0f && !_enemyStats.IsDefeated)
            {
                bool returned = false;
                _enemyView.AnimateReturn(config.ReturnDuration, () => returned = true);
                while (!returned)
                    yield return null;
            }
            else if (!_enemyStats.IsDefeated)
            {
                _enemyView.PlayIdle();
            }
        }

        private IEnumerator ExecutePlayerCounterAttackRoutine()
        {
            AttackActionConfig counterCfg = _playerView.DefenseTracker != null && _playerView.DefenseTracker.ActiveConfig != null
                ? _playerView.DefenseTracker.ActiveConfig.CounterAttackConfig
                : null;

            if (counterCfg == null || !counterCfg.HasConfiguredStrikes)
            {
                counterCfg = AttackActionConfig.CreateDefault(
                    clip: null,
                    fallbackDuration: 0.9f,
                    speedScale: 1.55f,
                    impactNormalized: 0.45f,
                    telegraphType: AttackTelegraphType.Standard,
                    damage: 0,
                    startNormalized: 0.15f,
                    approachDuration: 0.18f,
                    stopDistance: 1.55f,
                    lungeDistance: 0.25f
                );
            }

            yield return ExecutePlayerAttackRoutine(counterCfg, (strike, _) =>
            {
                ApplyDamageToEnemy(1.4f, true, "Counter", _enemyView.transform.position);
            });
        }

        private void ApplyParrySuccessFeedback()
        {
            int gradDefBonus = _playerLoadout != null ? _playerLoadout.GetGradientOnDefenseBonus() : 0;
            string defenseSuffix = NotifyDefenseMechanics(DefenseOutcome.ParrySuccess);

            _apPool.Generate(2);
            _gradientMeter?.AddCharge(25 + gradDefBonus);
            _audioPlayer?.PlayAPGain();
            _audioPlayer?.PlayParrySuccess();
            _playerView.PlayParryDeflect();
            _gameFeel?.TriggerHitStop(true);
            _gameFeel?.TriggerCameraShake(1.6f);

            FloatingCombatText.Spawn(
                _playerView.transform.position,
                $"PERFECT PARRY! (+2 AP{defenseSuffix})",
                Color.green,
                1.4f
            );
        }

        private void ApplyDodgeSuccessFeedback()
        {
            int gradDefBonus = _playerLoadout != null ? _playerLoadout.GetGradientOnDefenseBonus() : 0;
            NotifyDefenseMechanics(DefenseOutcome.DodgeSuccess);

            _apPool.Generate(1);
            _gradientMeter?.AddCharge(15 + gradDefBonus);
            _audioPlayer?.PlayAPGain();
            _audioPlayer?.PlayDodgeSuccess();

            FloatingCombatText.Spawn(
                _playerView.transform.position,
                "DODGED! (+1 AP)",
                new Color(1f, 0.9f, 0.2f),
                1.2f
            );
        }

        private void ApplyJumpSuccessFeedback()
        {
            int gradDefBonus = _playerLoadout != null ? _playerLoadout.GetGradientOnDefenseBonus() : 0;
            NotifyDefenseMechanics(DefenseOutcome.JumpSuccess);

            _apPool.Generate(1);
            _gradientMeter?.AddCharge(15 + gradDefBonus);
            _audioPlayer?.PlayAPGain();
            _audioPlayer?.PlayJumpSuccess();

            FloatingCombatText.Spawn(
                _playerView.transform.position,
                "JUMPED! (+1 AP)",
                new Color(0.3f, 0.8f, 1f),
                1.2f
            );
        }

        private void ApplyPlayerHitTaken(StrikePhaseData strike)
        {
            NotifyDefenseMechanics(DefenseOutcome.Miss);
            _gradientMeter?.AddCharge(8);

            float stanceDefMod = _playerStanceController != null ? _playerStanceController.GetDefenseMultiplier() : 1.0f;
            float enemyAtkMod = _enemyStatusController != null ? _enemyStatusController.GetAttackMultiplier() : 1.0f;
            float incomingMod = _playerStatusController != null ? _playerStatusController.GetIncomingDamageMultiplier() : 1.0f;
            float pictoDef = _playerLoadout != null ? (1.0f + _playerLoadout.GetTotalDefenseBonus()) : 1.0f;

            float combinedMultiplier = enemyAtkMod * incomingMod / Mathf.Max(0.1f, stanceDefMod * pictoDef);
            DamageResult result = DamageCalculator.CalculateDamage(_enemyStats, _playerStats, combinedMultiplier, false);

            if (_cheatPanel != null && _cheatPanel.GodModeActive)
            {
                FloatingCombatText.Spawn(_playerView.transform.position, "IMMUNE (GOD MODE)", Color.green, 1.2f);
                return;
            }

            _playerStats.ApplyDamage(result.MitigatedDamage);
            bool heavyHit = strike != null && strike.TelegraphType == AttackTelegraphType.HeavyUnblockable;
            _playerView.PlayHitReact(heavyHit);
            _playerView.FlashColor(Color.red, 0.22f);
            _audioPlayer?.PlayHit();
            _gameFeel?.TriggerHitStop(heavyHit);
            _gameFeel?.TriggerCameraShake(heavyHit ? 1.4f : 1.0f);

            FloatingCombatText.Spawn(
                _playerView.transform.position,
                $"-{result.MitigatedDamage}",
                Color.red,
                1f
            );
        }

        private string NotifyDefenseMechanics(DefenseOutcome outcome)
        {
            string defenseSuffix = string.Empty;
            foreach (var mechanic in _playerMechanics)
            {
                mechanic.OnDefenseResolved(outcome, ref defenseSuffix);
            }
            return defenseSuffix;
        }

        private void OnDestroy()
        {
            CleanupPlayerMechanics();

            if (_hud != null)
            {
                _hud.OnAttackSelected -= HandlePlayerAttackSelected;
                _hud.OnSkillSelected -= HandlePlayerSkillSelected;
                _hud.OnFreeAimSelected -= HandlePlayerFreeAimSelected;
                _hud.OnGradientSelected -= HandlePlayerGradientSelected;
                _hud.OnStanceToggleRequested -= HandleStanceToggleRequested;
            }

            if (_resultScreen != null)
            {
                _resultScreen.OnRetryRequested -= HandleRetryBattle;
            }
        }
    }
}
