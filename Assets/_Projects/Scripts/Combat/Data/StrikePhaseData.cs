using System;
using UnityEngine;

namespace Expedition33.Combat
{
    /// <summary>
    /// Normalized animation markers, damage, and feedback settings for a single strike inside an attack clip.
    /// </summary>
    [Serializable]
    public class StrikePhaseData
    {
        [Header("Normalized Clip Markers (0..1)")]
        [SerializeField, Range(0f, 1f)] private float _telegraphCueNormalized = 0.22f;
        [SerializeField, Range(0f, 1f)] private float _activeStartNormalized = 0.42f;
        [SerializeField, Range(0f, 1f)] private float _impactNormalized = 0.48f;
        [SerializeField, Range(0f, 1f)] private float _activeEndNormalized = 0.56f;

        [Header("Combat Properties")]
        [SerializeField] private int _damage = 20;
        [SerializeField] private float _damageFraction = 1f;
        [SerializeField] private AttackTelegraphType _telegraphType = AttackTelegraphType.Standard;
        [SerializeField] private string _hitLabel = string.Empty;

        [Header("Debug Bar & Legacy Window Fallbacks")]
        [SerializeField] private float _parryHalfWindow = 0.08f;
        [SerializeField] private float _dodgeHalfWindow = 0.16f;
        [SerializeField] private float _jumpHalfWindow = 0.18f;

        [Header("Telegraph & Impact Feel")]
        [SerializeField] private Color _telegraphColor = new Color(1f, 0.85f, 0.25f, 1f);
        [SerializeField] private bool _useCriticalHitStop;
        [SerializeField] private float _cameraShakeMultiplier = 1.0f;

        public float TelegraphCueNormalized => Mathf.Clamp01(_telegraphCueNormalized);
        public float ActiveStartNormalized => Mathf.Clamp01(_activeStartNormalized);
        public float ImpactNormalized => Mathf.Clamp(_impactNormalized, ActiveStartNormalized, ActiveEndNormalized);
        public float ActiveEndNormalized => Mathf.Clamp(_activeEndNormalized, ActiveStartNormalized, 1f);
        public int Damage => _damage;
        public float DamageFraction => Mathf.Max(0f, _damageFraction);
        public AttackTelegraphType TelegraphType => _telegraphType;
        public string HitLabel => _hitLabel;
        public float ParryHalfWindow => _parryHalfWindow;
        public float DodgeHalfWindow => _dodgeHalfWindow;
        public float JumpHalfWindow => _jumpHalfWindow;
        public Color TelegraphColor => _telegraphColor;
        public bool UseCriticalHitStop => _useCriticalHitStop;
        public float CameraShakeMultiplier => _cameraShakeMultiplier;

        public StrikePhaseData()
        {
        }

        public StrikePhaseData(
            float telegraphCueNormalized,
            float activeStartNormalized,
            float impactNormalized,
            float activeEndNormalized,
            int damage,
            AttackTelegraphType telegraphType,
            float damageFraction = 1f,
            string hitLabel = "",
            bool useCriticalHitStop = false,
            float cameraShakeMultiplier = 1f)
        {
            _telegraphCueNormalized = telegraphCueNormalized;
            _activeStartNormalized = activeStartNormalized;
            _impactNormalized = impactNormalized;
            _activeEndNormalized = activeEndNormalized;
            _damage = damage;
            _telegraphType = telegraphType;
            _damageFraction = damageFraction;
            _hitLabel = hitLabel;
            _useCriticalHitStop = useCriticalHitStop;
            _cameraShakeMultiplier = cameraShakeMultiplier;
            _telegraphColor = GetDefaultTelegraphColor(telegraphType);
        }

        public StrikeWindow ToStrikeWindow(AttackTimelineSampler sampler)
        {
            float startSec = sampler.NormalizedToSeconds(ActiveStartNormalized);
            float endSec = sampler.NormalizedToSeconds(ActiveEndNormalized);
            float impactSec = sampler.NormalizedToSeconds(ImpactNormalized);
            return new StrikeWindow(startSec, endSec, impactSec, _telegraphType);
        }

        public static Color GetDefaultTelegraphColor(AttackTelegraphType telegraphType)
        {
            return telegraphType switch
            {
                AttackTelegraphType.GroundSweep => new Color(0.25f, 0.85f, 1f, 1f),
                AttackTelegraphType.HeavyUnblockable => new Color(1f, 0.22f, 0.22f, 1f),
                _ => new Color(1f, 0.88f, 0.35f, 1f)
            };
        }
    }
}
