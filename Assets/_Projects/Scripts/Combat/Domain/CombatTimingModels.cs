using System;
using UnityEngine;

namespace Expedition33.Combat
{
    /// <summary>
    /// Represents the active time interval of an incoming strike in seconds relative to attack start.
    /// </summary>
    public readonly struct StrikeWindow
    {
        public readonly float ActiveStartTime;
        public readonly float ActiveEndTime;
        public readonly float ImpactTime;
        public readonly AttackTelegraphType TelegraphType;

        public StrikeWindow(
            float activeStartTime,
            float activeEndTime,
            float impactTime,
            AttackTelegraphType telegraphType)
        {
            ActiveStartTime = Mathf.Max(0f, activeStartTime);
            ActiveEndTime = Mathf.Max(ActiveStartTime, activeEndTime);
            ImpactTime = Mathf.Clamp(impactTime, ActiveStartTime, ActiveEndTime);
            TelegraphType = telegraphType;
        }
    }

    /// <summary>
    /// Represents the startup, active i-frame/deflect, and recovery intervals of a defensive action.
    /// </summary>
    public readonly struct DefenseWindow
    {
        public readonly DefenseActionType Action;
        public readonly float InputTime;
        public readonly float ActiveStartTime;
        public readonly float ActiveEndTime;
        public readonly float RecoveryEndTime;

        public float ActiveDuration => Mathf.Max(0f, ActiveEndTime - ActiveStartTime);

        public DefenseWindow(
            DefenseActionType action,
            float inputTime,
            float startupSeconds,
            float activeDurationSeconds,
            float recoverySeconds)
        {
            Action = action;
            InputTime = inputTime;
            float startup = Mathf.Max(0f, startupSeconds);
            float active = Mathf.Max(0f, activeDurationSeconds);
            float recovery = Mathf.Max(0f, recoverySeconds);

            ActiveStartTime = inputTime + startup;
            ActiveEndTime = ActiveStartTime + active;
            RecoveryEndTime = ActiveEndTime + recovery;
        }

        public bool IsInRecovery(float time)
        {
            return Action != DefenseActionType.None && time >= ActiveStartTime && time < RecoveryEndTime;
        }
    }

    /// <summary>
    /// Deterministically integrates a normalized playback speed curve into elapsed seconds
    /// so animation frames, telegraph cues, and active hit windows remain tightly synchronized.
    /// </summary>
    public sealed class AttackTimelineSampler
    {
        private const int SampleSteps = 256;

        private readonly float _startNormalized;
        private readonly float _endNormalized;
        private readonly float _clipLength;
        private readonly float _speedScale;
        private readonly AnimationCurve _speedCurve;
        private readonly float[] _cumulativeSeconds;

        public float TotalDurationSeconds { get; }

        public AttackTimelineSampler(
            float clipLength,
            float speedScale,
            AnimationCurve speedCurve,
            float startNormalized = 0f,
            float endNormalized = 1f)
        {
            _clipLength = Mathf.Max(0.05f, clipLength);
            _speedScale = Mathf.Max(0.1f, speedScale);
            _speedCurve = speedCurve;
            _startNormalized = Mathf.Clamp01(startNormalized);
            _endNormalized = Mathf.Clamp(endNormalized, _startNormalized + 0.01f, 1f);

            _cumulativeSeconds = new float[SampleSteps + 1];
            float span = _endNormalized - _startNormalized;
            float stepNormalized = span / SampleSteps;

            float elapsed = 0f;
            _cumulativeSeconds[0] = 0f;

            for (int i = 0; i < SampleSteps; i++)
            {
                float normMid = _startNormalized + (i + 0.5f) * stepNormalized;
                float speed = EvaluateSpeed(normMid);
                float dt = (stepNormalized * _clipLength) / speed;
                elapsed += dt;
                _cumulativeSeconds[i + 1] = elapsed;
            }

            TotalDurationSeconds = elapsed;
        }

        public float EvaluateSpeed(float normalizedTime)
        {
            float curveValue = _speedCurve != null ? _speedCurve.Evaluate(Mathf.Clamp01(normalizedTime)) : 1f;
            return Mathf.Max(0.1f, _speedScale * curveValue);
        }

        public float NormalizedToSeconds(float normalizedTime)
        {
            float clamped = Mathf.Clamp(normalizedTime, _startNormalized, _endNormalized);
            float t = (clamped - _startNormalized) / (_endNormalized - _startNormalized);
            float indexFloat = t * SampleSteps;
            int low = Mathf.Clamp(Mathf.FloorToInt(indexFloat), 0, SampleSteps - 1);
            int high = low + 1;
            float frac = indexFloat - low;
            return Mathf.Lerp(_cumulativeSeconds[low], _cumulativeSeconds[high], frac);
        }

        public float SecondsToNormalized(float seconds)
        {
            if (seconds <= 0f)
                return _startNormalized;

            if (seconds >= TotalDurationSeconds)
                return _endNormalized;

            int low = 0;
            int high = SampleSteps;
            while (low < high - 1)
            {
                int mid = (low + high) / 2;
                if (_cumulativeSeconds[mid] <= seconds)
                    low = mid;
                else
                    high = mid;
            }

            float segStart = _cumulativeSeconds[low];
            float segEnd = _cumulativeSeconds[high];
            float segT = segEnd > segStart ? (seconds - segStart) / (segEnd - segStart) : 0f;
            float t = (low + segT) / SampleSteps;
            return Mathf.Lerp(_startNormalized, _endNormalized, t);
        }
    }
}
