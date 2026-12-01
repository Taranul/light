using System;
using System.Collections.Generic;
using UnityEngine;

namespace Expedition33.Combat
{
    /// <summary>
    /// Drives AnimatorOverrideController clip bindings, per-frame AnimationCurve playback pacing,
    /// deterministic strike-phase callbacks, and optional Mixamo hips clamping.
    /// </summary>
    public class ActorAnimationDriver : MonoBehaviour
    {
        private sealed class ActiveAttackPlayback
        {
            public AttackActionConfig Config;
            public float ExternalSpeedMultiplier;
            public float NormalizedTime;
            public float ClipLength;
            public bool[] CueFired;
            public bool[] StartFired;
            public bool[] ImpactFired;
            public bool[] EndFired;
            public Action<StrikePhaseData> OnTelegraphCue;
            public Action<StrikePhaseData> OnStrikeStart;
            public Action<StrikePhaseData> OnStrikeImpact;
            public Action<StrikePhaseData> OnStrikeEnd;
            public Action<float> OnNormalizedProgress;
            public Action OnComplete;
        }

        [SerializeField] private Animator _animator;
        [SerializeField] private CombatAnimationSchemaSO _schema;
        [SerializeField] private ActorAnimationSetSO _animationSet;
        [SerializeField] private Transform _hipsTransform;
        [SerializeField] private bool _clampMixamoHips = true;
        [SerializeField] private float _forwardHipsScale = 0.28f;
        [SerializeField] private float _maxForwardHipsOffset = 0.48f;
        [SerializeField] private float _lateralHipsScale = 0.45f;
        [SerializeField] private float _maxLateralHipsOffset = 0.85f;

        private AnimatorOverrideController _overrideController;
        private readonly List<KeyValuePair<AnimationClip, AnimationClip>> _overrideCache = new();
        private bool _hasActionSpeedParam;
        private bool _useAttackSlotB;
        private bool _isDefeated;
        private ActiveAttackPlayback _activeAttack;

        public bool IsPlayingAttack => _activeAttack != null;
        public ActorAnimationSetSO AnimationSet => _animationSet;

        private void Awake()
        {
            EnsureReferences();
            InitializeControllerOverrides();
        }

        private void Update()
        {
            UpdateActiveAttack(Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (_clampMixamoHips && !_isDefeated)
            {
                ClampHipsHorizontalMotion();
            }
        }

        public void Configure(ActorAnimationSetSO animationSet, bool isDefeated = false)
        {
            EnsureReferences();
            _animationSet = animationSet;
            _isDefeated = isDefeated;

            if (_animationSet != null)
            {
                _clampMixamoHips = _animationSet.ClampMixamoHips;
                if (_animationSet.Schema != null)
                {
                    _schema = _animationSet.Schema;
                }
            }

            InitializeControllerOverrides();
        }

        public void SetDefeated(bool isDefeated)
        {
            _isDefeated = isDefeated;
        }

        public void PlayIdle(float crossFadeDuration = 0.15f)
        {
            if (_isDefeated)
                return;

            CancelActiveAttack(invokeComplete: false);
            CrossFadeState(CombatAnimationSchemaSO.IdleState, crossFadeDuration, 1f, 0f);
        }

        public void PlayMoveForward(float crossFadeDuration = 0.10f)
        {
            if (_isDefeated)
                return;

            CrossFadeState(CombatAnimationSchemaSO.MoveForwardState, crossFadeDuration, 1f, 0f);
        }

        public void PlayMoveBackward(float crossFadeDuration = 0.10f)
        {
            if (_isDefeated)
                return;

            CrossFadeState(CombatAnimationSchemaSO.MoveBackwardState, crossFadeDuration, 1f, 0f);
        }

        public void PlayDodge(DefenseActionProfile profile = null)
        {
            if (_isDefeated)
                return;

            CancelActiveAttack(invokeComplete: false);
            if (_schema != null && profile != null && profile.Clip != null)
            {
                SetClipOverride(_schema.DodgeBaseClip, profile.Clip);
            }

            float speed = profile != null ? profile.ClipSpeed : 1f;
            float fade = profile != null ? profile.CrossFadeDuration : 0.05f;
            float startNorm = profile != null ? profile.ClipStartNormalized : 0f;
            CrossFadeState(CombatAnimationSchemaSO.DodgeState, fade, speed, startNorm);
        }

        public void PlayJump(DefenseActionProfile profile = null)
        {
            if (_isDefeated)
                return;

            CancelActiveAttack(invokeComplete: false);
            if (_schema != null && profile != null && profile.Clip != null)
            {
                SetClipOverride(_schema.JumpBaseClip, profile.Clip);
            }

            float speed = profile != null ? profile.ClipSpeed : 1.2f;
            float fade = profile != null ? profile.CrossFadeDuration : 0.05f;
            float startNorm = profile != null ? profile.ClipStartNormalized : 0.25f;
            CrossFadeState(CombatAnimationSchemaSO.JumpState, fade, speed, startNorm);
        }

        public void PlayParryStartup(DefenseActionProfile profile = null)
        {
            if (_isDefeated)
                return;

            CancelActiveAttack(invokeComplete: false);
            if (_schema != null && profile != null && profile.Clip != null)
            {
                SetClipOverride(_schema.ParryStartupBaseClip, profile.Clip);
            }

            float speed = profile != null ? profile.ClipSpeed : 1.25f;
            float fade = profile != null ? profile.CrossFadeDuration : 0.04f;
            float startNorm = profile != null ? profile.ClipStartNormalized : 0f;
            CrossFadeState(CombatAnimationSchemaSO.ParryStartupState, fade, speed, startNorm);
        }

        public void PlayParryDeflect(AnimationClip deflectClip = null)
        {
            if (_isDefeated)
                return;

            CancelActiveAttack(invokeComplete: false);
            if (_schema != null && deflectClip != null)
            {
                SetClipOverride(_schema.ParryDeflectBaseClip, deflectClip);
            }

            CrossFadeState(CombatAnimationSchemaSO.ParryDeflectState, 0.04f, 1.15f, 0f);
        }

        public void PlayHitReact(bool heavy = false)
        {
            if (_isDefeated)
                return;

            CancelActiveAttack(invokeComplete: false);
            string state = heavy ? CombatAnimationSchemaSO.HitReactHeavyState : CombatAnimationSchemaSO.HitReactLightState;
            CrossFadeState(state, 0.05f, 1f, 0f);
        }

        public void PlayFreeAimIdle()
        {
            if (_isDefeated)
                return;

            CancelActiveAttack(invokeComplete: false);
            CrossFadeState(CombatAnimationSchemaSO.FreeAimIdleState, 0.12f, 1f, 0f);
        }

        public void PlayFreeAimFire()
        {
            if (_isDefeated)
                return;

            CrossFadeState(CombatAnimationSchemaSO.FreeAimFireState, 0.04f, 1.2f, 0f);
        }

        public void PlayDeath()
        {
            _isDefeated = true;
            CancelActiveAttack(invokeComplete: false);
            CrossFadeState(CombatAnimationSchemaSO.DeathState, 0.1f, 1f, 0f);
        }

        /// <summary>
        /// Begins playing an AttackActionConfig with per-frame AnimationCurve speed modulation
        /// and fires strike callbacks synchronously with the animation's normalized progress.
        /// </summary>
        public void PlayAttack(
            AttackActionConfig config,
            float externalSpeedMultiplier = 1f,
            Action<StrikePhaseData> onTelegraphCue = null,
            Action<StrikePhaseData> onStrikeStart = null,
            Action<StrikePhaseData> onStrikeImpact = null,
            Action<StrikePhaseData> onStrikeEnd = null,
            Action<float> onNormalizedProgress = null,
            Action onComplete = null)
        {
            if (config == null)
            {
                onComplete?.Invoke();
                return;
            }

            CancelActiveAttack(invokeComplete: false);

            bool useSlotB = _useAttackSlotB;
            _useAttackSlotB = !_useAttackSlotB;

            string targetState = useSlotB ? CombatAnimationSchemaSO.AttackBState : CombatAnimationSchemaSO.AttackAState;
            AnimationClip targetBaseClip = _schema != null
                ? (useSlotB ? _schema.AttackBBaseClip : _schema.AttackABaseClip)
                : null;

            AnimationClip desiredClip = config.Clip != null
                ? config.Clip
                : (_animationSet != null ? _animationSet.DefaultAttackClip : null);

            if (targetBaseClip != null && desiredClip != null)
            {
                SetClipOverride(targetBaseClip, desiredClip);
            }

            int strikeCount = config.Strikes != null ? config.Strikes.Length : 0;
            float startNorm = config.StartNormalizedTime;
            float initialSpeed = EvaluateAttackSpeed(config, externalSpeedMultiplier, startNorm);

            _activeAttack = new ActiveAttackPlayback
            {
                Config = config,
                ExternalSpeedMultiplier = Mathf.Max(0.1f, externalSpeedMultiplier),
                NormalizedTime = startNorm,
                ClipLength = config.EffectiveClipLength,
                CueFired = new bool[strikeCount],
                StartFired = new bool[strikeCount],
                ImpactFired = new bool[strikeCount],
                EndFired = new bool[strikeCount],
                OnTelegraphCue = onTelegraphCue,
                OnStrikeStart = onStrikeStart,
                OnStrikeImpact = onStrikeImpact,
                OnStrikeEnd = onStrikeEnd,
                OnNormalizedProgress = onNormalizedProgress,
                OnComplete = onComplete
            };

            CrossFadeState(targetState, config.CrossFadeDuration, initialSpeed, startNorm);
            EvaluateStrikeMarkers(_activeAttack);
        }

        public void CancelActiveAttack(bool invokeComplete = false)
        {
            if (_activeAttack == null)
                return;

            Action cb = _activeAttack.OnComplete;
            _activeAttack = null;
            SetActionSpeed(1f);

            if (invokeComplete)
            {
                cb?.Invoke();
            }
        }

        private void UpdateActiveAttack(float deltaTime)
        {
            if (_activeAttack == null || deltaTime <= 0f)
                return;

            ActiveAttackPlayback attack = _activeAttack;
            float speed = EvaluateAttackSpeed(attack.Config, attack.ExternalSpeedMultiplier, attack.NormalizedTime);
            SetActionSpeed(speed);

            attack.NormalizedTime += (deltaTime * speed) / attack.ClipLength;
            EvaluateStrikeMarkers(attack);

            float span = Mathf.Max(0.01f, attack.Config.EndNormalizedTime - attack.Config.StartNormalizedTime);
            float localProgress = Mathf.Clamp01((attack.NormalizedTime - attack.Config.StartNormalizedTime) / span);
            attack.OnNormalizedProgress?.Invoke(localProgress);

            if (attack.NormalizedTime >= attack.Config.EndNormalizedTime)
            {
                Action complete = attack.OnComplete;
                _activeAttack = null;
                SetActionSpeed(1f);
                complete?.Invoke();
            }
        }

        private static void EvaluateStrikeMarkers(ActiveAttackPlayback attack)
        {
            StrikePhaseData[] strikes = attack.Config.Strikes;
            if (strikes == null)
                return;

            float norm = attack.NormalizedTime;
            for (int i = 0; i < strikes.Length; i++)
            {
                StrikePhaseData strike = strikes[i];
                if (!attack.CueFired[i] && norm >= strike.TelegraphCueNormalized)
                {
                    attack.CueFired[i] = true;
                    attack.OnTelegraphCue?.Invoke(strike);
                }

                if (!attack.StartFired[i] && norm >= strike.ActiveStartNormalized)
                {
                    attack.StartFired[i] = true;
                    attack.OnStrikeStart?.Invoke(strike);
                }

                if (!attack.ImpactFired[i] && norm >= strike.ImpactNormalized)
                {
                    attack.ImpactFired[i] = true;
                    attack.OnStrikeImpact?.Invoke(strike);
                }

                if (!attack.EndFired[i] && norm >= strike.ActiveEndNormalized)
                {
                    attack.EndFired[i] = true;
                    attack.OnStrikeEnd?.Invoke(strike);
                }
            }
        }

        private static float EvaluateAttackSpeed(AttackActionConfig config, float externalMultiplier, float normalizedTime)
        {
            float curveMult = config.PlaybackSpeedCurve != null
                ? config.PlaybackSpeedCurve.Evaluate(Mathf.Clamp01(normalizedTime))
                : 1f;
            return Mathf.Max(0.1f, config.SpeedScale * externalMultiplier * curveMult);
        }

        private void EnsureReferences()
        {
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            if (_hipsTransform == null)
            {
                _hipsTransform = FindHipsTransform(transform);
            }

            if (_schema == null)
            {
                _schema = Resources.Load<CombatAnimationSchemaSO>("CombatAnimationSchema");
            }
        }

        private void InitializeControllerOverrides()
        {
            if (_animator == null)
                return;

            RuntimeAnimatorController targetBase = _animationSet != null && _animationSet.BaseController != null
                ? _animationSet.BaseController
                : (_schema != null && _schema.BaseController != null ? _schema.BaseController : _animator.runtimeAnimatorController);

            if (targetBase == null)
                return;

            if (targetBase is AnimatorOverrideController existingOverride)
            {
                targetBase = existingOverride.runtimeAnimatorController;
            }

            if (_overrideController == null || _overrideController.runtimeAnimatorController != targetBase)
            {
                _overrideController = new AnimatorOverrideController(targetBase);
                _animator.runtimeAnimatorController = _overrideController;
            }

            CacheAnimatorParameters();
            ApplyAnimationSetOverrides();
        }

        private void ApplyAnimationSetOverrides()
        {
            if (_overrideController == null || _schema == null || _animationSet == null)
                return;

            _overrideCache.Clear();
            _overrideController.GetOverrides(_overrideCache);

            ReplaceClipInCache(_schema.IdleBaseClip, _animationSet.IdleClip);
            ReplaceClipInCache(_schema.MoveForwardBaseClip, _animationSet.MoveForwardClip);
            ReplaceClipInCache(_schema.MoveBackwardBaseClip, _animationSet.MoveBackwardClip);
            ReplaceClipInCache(_schema.AttackABaseClip, _animationSet.DefaultAttackClip);
            ReplaceClipInCache(_schema.AttackBBaseClip, _animationSet.DefaultAttackClip);
            ReplaceClipInCache(_schema.DodgeBaseClip, _animationSet.DodgeClip);
            ReplaceClipInCache(_schema.JumpBaseClip, _animationSet.JumpClip);
            ReplaceClipInCache(_schema.ParryStartupBaseClip, _animationSet.ParryStartupClip);
            ReplaceClipInCache(_schema.ParryDeflectBaseClip, _animationSet.ParryDeflectClip);
            ReplaceClipInCache(_schema.HitReactLightBaseClip, _animationSet.HitReactLightClip);
            ReplaceClipInCache(_schema.HitReactHeavyBaseClip, _animationSet.HitReactHeavyClip);
            ReplaceClipInCache(_schema.FreeAimIdleBaseClip, _animationSet.FreeAimIdleClip);
            ReplaceClipInCache(_schema.FreeAimFireBaseClip, _animationSet.FreeAimFireClip);
            ReplaceClipInCache(_schema.DeathBaseClip, _animationSet.DeathClip);

            _overrideController.ApplyOverrides(_overrideCache);
        }

        private void ReplaceClipInCache(AnimationClip baseClip, AnimationClip replacement)
        {
            if (baseClip == null || replacement == null)
                return;

            for (int i = 0; i < _overrideCache.Count; i++)
            {
                if (_overrideCache[i].Key == baseClip)
                {
                    _overrideCache[i] = new KeyValuePair<AnimationClip, AnimationClip>(baseClip, replacement);
                    return;
                }
            }
        }

        private void SetClipOverride(AnimationClip baseClip, AnimationClip replacement)
        {
            if (_overrideController == null || baseClip == null || replacement == null)
                return;

            _overrideController[baseClip] = replacement;
        }

        private void CrossFadeState(string stateName, float fadeDuration, float actionSpeed, float normalizedOffset)
        {
            if (_animator == null)
                return;

            SetActionSpeed(actionSpeed);
            _animator.CrossFade(stateName, Mathf.Max(0.01f, fadeDuration), 0, Mathf.Clamp01(normalizedOffset));
        }

        private void CacheAnimatorParameters()
        {
            _hasActionSpeedParam = false;
            if (_animator == null || _animator.runtimeAnimatorController == null)
                return;

            foreach (AnimatorControllerParameter param in _animator.parameters)
            {
                if (param.nameHash == CombatAnimationSchemaSO.ActionSpeedHash && param.type == AnimatorControllerParameterType.Float)
                {
                    _hasActionSpeedParam = true;
                    break;
                }
            }
        }

        private void SetActionSpeed(float speed)
        {
            if (_animator != null && _hasActionSpeedParam)
            {
                _animator.SetFloat(CombatAnimationSchemaSO.ActionSpeedHash, speed);
            }
        }

        private void ClampHipsHorizontalMotion()
        {
            if (_hipsTransform == null)
                return;

            Vector3 hipsInRoot = transform.InverseTransformPoint(_hipsTransform.position);
            if (hipsInRoot.z > 0f)
            {
                hipsInRoot.z = Mathf.Min(hipsInRoot.z * _forwardHipsScale, _maxForwardHipsOffset);
            }

            hipsInRoot.x = Mathf.Clamp(hipsInRoot.x * _lateralHipsScale, -_maxLateralHipsOffset, _maxLateralHipsOffset);
            _hipsTransform.position = transform.TransformPoint(hipsInRoot);
        }

        private static Transform FindHipsTransform(Transform parent)
        {
            foreach (Transform child in parent)
            {
                if (child.name.IndexOf("Hips", StringComparison.OrdinalIgnoreCase) >= 0)
                    return child;

                Transform nested = FindHipsTransform(child);
                if (nested != null)
                    return nested;
            }

            return null;
        }
    }
}
