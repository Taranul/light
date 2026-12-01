using System;
using UnityEngine;

namespace Expedition33.Combat
{
    /// <summary>
    /// Frame-accurate startup, active i-frame/deflect, and recovery timings for a player defensive action.
    /// </summary>
    [Serializable]
    public class DefenseActionProfile
    {
        [SerializeField] private AnimationClip _clip;
        [SerializeField] private float _startupSeconds = 0.03f;
        [SerializeField] private float _activeDurationSeconds = 0.28f;
        [SerializeField] private float _recoverySeconds = 0.24f;
        [SerializeField] private float _crossFadeDuration = 0.05f;
        [SerializeField] private float _clipSpeed = 1.0f;
        [SerializeField] private float _clipStartNormalized = 0f;
        [SerializeField] private float _stepDistance = 0f;

        public AnimationClip Clip => _clip;
        public float StartupSeconds => Mathf.Max(0f, _startupSeconds);
        public float ActiveDurationSeconds => Mathf.Max(0.02f, _activeDurationSeconds);
        public float RecoverySeconds => Mathf.Max(0f, _recoverySeconds);
        public float TotalDurationSeconds => StartupSeconds + ActiveDurationSeconds + RecoverySeconds;
        public float CrossFadeDuration => Mathf.Max(0.01f, _crossFadeDuration);
        public float ClipSpeed => Mathf.Max(0.1f, _clipSpeed);
        public float ClipStartNormalized => Mathf.Clamp01(_clipStartNormalized);
        public float StepDistance => _stepDistance;

        public DefenseActionProfile()
        {
        }

        public DefenseActionProfile(
            float startupSeconds,
            float activeDurationSeconds,
            float recoverySeconds,
            float clipSpeed = 1.0f,
            float clipStartNormalized = 0f,
            float stepDistance = 0f)
        {
            _startupSeconds = startupSeconds;
            _activeDurationSeconds = activeDurationSeconds;
            _recoverySeconds = recoverySeconds;
            _clipSpeed = clipSpeed;
            _clipStartNormalized = clipStartNormalized;
            _stepDistance = stepDistance;
        }

        public DefenseWindow CreateWindow(DefenseActionType action, float inputTime)
        {
            return new DefenseWindow(action, inputTime, StartupSeconds, ActiveDurationSeconds, RecoverySeconds);
        }
    }

    /// <summary>
    /// Tunable Dark Souls-style active defense timings and counter-attack config for a playable actor.
    /// </summary>
    [CreateAssetMenu(fileName = "NewDefenseTimingConfig", menuName = "Expedition33/Combat/Defense Timing Config")]
    public class DefenseTimingConfigSO : ScriptableObject
    {
        [Header("Defensive Action Profiles")]
        [SerializeField] private DefenseActionProfile _dodge = new DefenseActionProfile(0.02f, 0.30f, 0.24f, 1.15f, 0f, 0.45f);
        [SerializeField] private DefenseActionProfile _parry = new DefenseActionProfile(0.01f, 0.18f, 0.32f, 1.25f, 0f, 0f);
        [SerializeField] private DefenseActionProfile _jump = new DefenseActionProfile(0.03f, 0.34f, 0.22f, 1.20f, 0.25f, 0f);

        [Header("Parry Deflect & Counter")]
        [SerializeField] private AnimationClip _parryDeflectClip;
        [SerializeField] private AttackActionConfig _counterAttackConfig;

        public DefenseActionProfile Dodge => _dodge;
        public DefenseActionProfile Parry => _parry;
        public DefenseActionProfile Jump => _jump;
        public AnimationClip ParryDeflectClip => _parryDeflectClip;
        public AttackActionConfig CounterAttackConfig => _counterAttackConfig;

        public DefenseActionProfile GetProfile(DefenseActionType action)
        {
            return action switch
            {
                DefenseActionType.Dodge => _dodge,
                DefenseActionType.Parry => _parry,
                DefenseActionType.Jump => _jump,
                _ => null
            };
        }

        public static DefenseTimingConfigSO CreateRuntimeDefault()
        {
            var config = CreateInstance<DefenseTimingConfigSO>();
            config._dodge = new DefenseActionProfile(0.02f, 0.30f, 0.24f, 1.15f, 0f, 0.45f);
            config._parry = new DefenseActionProfile(0.01f, 0.18f, 0.32f, 1.25f, 0f, 0f);
            config._jump = new DefenseActionProfile(0.03f, 0.34f, 0.22f, 1.20f, 0.25f, 0f);
            config._counterAttackConfig = AttackActionConfig.CreateDefault(
                clip: null,
                fallbackDuration: 0.9f,
                speedScale: 1.45f,
                impactNormalized: 0.45f,
                telegraphType: AttackTelegraphType.Standard,
                damage: 0,
                startNormalized: 0.15f,
                approachDuration: 0.18f,
                stopDistance: 1.55f
            );
            return config;
        }
    }
}
