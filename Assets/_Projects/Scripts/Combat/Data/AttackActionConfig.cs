using System;
using UnityEngine;

namespace Expedition33.Combat
{
    /// <summary>
    /// Data-driven animation, pacing curve, lunge, and strike-phase configuration for any combat attack.
    /// </summary>
    [Serializable]
    public class AttackActionConfig
    {
        [Header("Animation Clip & Pacing")]
        [SerializeField] private AnimationClip _clip;
        [SerializeField] private float _fallbackDuration = 1.15f;
        [SerializeField] private float _speedScale = 1.0f;
        [SerializeField] private AnimationCurve _playbackSpeedCurve = AnimationCurve.Linear(0f, 1f, 1f, 1f);
        [SerializeField, Range(0f, 0.95f)] private float _startNormalizedTime = 0f;
        [SerializeField, Range(0.05f, 1f)] private float _endNormalizedTime = 1f;
        [SerializeField] private float _crossFadeDuration = 0.08f;

        [Header("Arena Approach & Lunge")]
        [SerializeField] private bool _useApproach = true;
        [SerializeField] private float _approachDuration = 0.38f;
        [SerializeField] private float _stopDistance = 1.65f;
        [SerializeField] private float _lungeDistance = 0f;
        [SerializeField] private AnimationCurve _lungeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private float _returnDuration = 0.38f;

        [Header("Strike Phases")]
        [SerializeField] private StrikePhaseData[] _strikes = Array.Empty<StrikePhaseData>();

        public AnimationClip Clip => _clip;
        public float FallbackDuration => Mathf.Max(0.1f, _fallbackDuration);
        public float SpeedScale => Mathf.Max(0.1f, _speedScale);
        public AnimationCurve PlaybackSpeedCurve => _playbackSpeedCurve;
        public float StartNormalizedTime => Mathf.Clamp(_startNormalizedTime, 0f, 0.95f);
        public float EndNormalizedTime => Mathf.Clamp(_endNormalizedTime, StartNormalizedTime + 0.05f, 1f);
        public float CrossFadeDuration => Mathf.Max(0.01f, _crossFadeDuration);
        public bool UseApproach => _useApproach;
        public float ApproachDuration => Mathf.Max(0f, _approachDuration);
        public float StopDistance => Mathf.Max(0.5f, _stopDistance);
        public float LungeDistance => _lungeDistance;
        public AnimationCurve LungeCurve => _lungeCurve;
        public float ReturnDuration => Mathf.Max(0f, _returnDuration);
        public StrikePhaseData[] Strikes => _strikes;

        public float EffectiveClipLength =>
            _clip != null && _clip.length > 0.05f ? _clip.length : FallbackDuration;

        public bool HasConfiguredStrikes => _strikes != null && _strikes.Length > 0;

        public AttackTimelineSampler CreateSampler(float externalSpeedMultiplier = 1f)
        {
            float effectiveScale = SpeedScale * Mathf.Max(0.1f, externalSpeedMultiplier);
            return new AttackTimelineSampler(
                EffectiveClipLength,
                effectiveScale,
                _playbackSpeedCurve,
                StartNormalizedTime,
                EndNormalizedTime
            );
        }

        public static AttackActionConfig CreateDefault(
            AnimationClip clip,
            float fallbackDuration,
            float speedScale,
            float impactNormalized,
            AttackTelegraphType telegraphType = AttackTelegraphType.Standard,
            int damage = 20,
            AnimationCurve speedCurve = null,
            float startNormalized = 0f,
            float endNormalized = 1f,
            float approachDuration = 0.38f,
            float stopDistance = 1.65f,
            float lungeDistance = 0f)
        {
            var config = new AttackActionConfig
            {
                _clip = clip,
                _fallbackDuration = fallbackDuration,
                _speedScale = speedScale,
                _playbackSpeedCurve = speedCurve ?? AnimationCurve.Linear(0f, 1f, 1f, 1f),
                _startNormalizedTime = startNormalized,
                _endNormalizedTime = endNormalized,
                _approachDuration = approachDuration,
                _stopDistance = stopDistance,
                _lungeDistance = lungeDistance,
                _returnDuration = approachDuration,
                _strikes = new[]
                {
                    new StrikePhaseData(
                        telegraphCueNormalized: Mathf.Max(startNormalized, impactNormalized - 0.22f),
                        activeStartNormalized: Mathf.Max(startNormalized, impactNormalized - 0.05f),
                        impactNormalized: impactNormalized,
                        activeEndNormalized: Mathf.Min(endNormalized, impactNormalized + 0.08f),
                        damage: damage,
                        telegraphType: telegraphType
                    )
                }
            };
            return config;
        }

        public static AttackActionConfig CreateMultiStrike(
            AnimationClip clip,
            float fallbackDuration,
            float speedScale,
            StrikePhaseData[] strikes,
            AnimationCurve speedCurve = null,
            float startNormalized = 0f,
            float endNormalized = 1f,
            float approachDuration = 0.38f,
            float stopDistance = 1.65f,
            float lungeDistance = 0f)
        {
            return new AttackActionConfig
            {
                _clip = clip,
                _fallbackDuration = fallbackDuration,
                _speedScale = speedScale,
                _playbackSpeedCurve = speedCurve ?? AnimationCurve.Linear(0f, 1f, 1f, 1f),
                _startNormalizedTime = startNormalized,
                _endNormalizedTime = endNormalized,
                _approachDuration = approachDuration,
                _stopDistance = stopDistance,
                _lungeDistance = lungeDistance,
                _returnDuration = approachDuration,
                _strikes = strikes ?? Array.Empty<StrikePhaseData>()
            };
        }

        public static AttackActionConfig FromLegacyHitWindows(
            HitWindowDefinition[] legacyStrikes,
            float windupDuration = 0.8f,
            AnimationClip clip = null)
        {
            if (legacyStrikes == null || legacyStrikes.Length == 0)
            {
                return CreateDefault(clip, 1.1f, 1.0f, 0.48f);
            }

            float maxHitTime = 0.8f;
            for (int i = 0; i < legacyStrikes.Length; i++)
            {
                maxHitTime = Mathf.Max(maxHitTime, legacyStrikes[i].HitTimeOffset);
            }

            float totalDuration = Mathf.Max(1.1f, maxHitTime + 0.45f);
            var phases = new StrikePhaseData[legacyStrikes.Length];

            for (int i = 0; i < legacyStrikes.Length; i++)
            {
                HitWindowDefinition legacy = legacyStrikes[i];
                float hitTime = Mathf.Max(0.2f, legacy.HitTimeOffset);
                float impactNorm = Mathf.Clamp(hitTime / totalDuration, 0.15f, 0.88f);
                float halfWidthNorm = Mathf.Clamp(Mathf.Max(0.05f, legacy.DodgeHalfWindow * 0.5f) / totalDuration, 0.03f, 0.12f);
                float cueNorm = Mathf.Clamp(impactNorm - Mathf.Clamp(windupDuration * 0.35f / totalDuration, 0.12f, 0.30f), 0.05f, impactNorm - 0.04f);

                phases[i] = new StrikePhaseData(
                    telegraphCueNormalized: cueNorm,
                    activeStartNormalized: Mathf.Max(0.05f, impactNorm - halfWidthNorm),
                    impactNormalized: impactNorm,
                    activeEndNormalized: Mathf.Min(0.95f, impactNorm + halfWidthNorm),
                    damage: legacy.Damage,
                    telegraphType: legacy.TelegraphType,
                    damageFraction: 1f / legacyStrikes.Length
                );
            }

            return new AttackActionConfig
            {
                _clip = clip,
                _fallbackDuration = totalDuration,
                _speedScale = 1.0f,
                _playbackSpeedCurve = AnimationCurve.Linear(0f, 1f, 1f, 1f),
                _strikes = phases
            };
        }
    }
}
