using UnityEngine;

namespace Expedition33.Combat
{
    /// <summary>
    /// Tracks real-time player defensive state (startup, i-frames / parry active, and recovery lockout)
    /// during enemy attack patterns so pressing too early or late carries authentic risk/reward.
    /// </summary>
    public class DefensiveStateTracker : MonoBehaviour
    {
        [SerializeField] private DefenseTimingConfigSO _defaultDefenseConfig;

        private DefenseTimingConfigSO _activeConfig;
        private DefenseWindow _activeWindow;
        private bool _hasTriggeredForCurrentStrike;
        private DefenseOutcome _resolvedOutcomeForCurrentStrike;

        public DefenseTimingConfigSO ActiveConfig => _activeConfig;
        public DefenseWindow ActiveWindow => _activeWindow;
        public bool HasTriggeredForCurrentStrike => _hasTriggeredForCurrentStrike;

        public void Configure(DefenseTimingConfigSO defenseConfig)
        {
            if (defenseConfig != null)
            {
                _activeConfig = defenseConfig;
            }
            else if (_defaultDefenseConfig != null)
            {
                _activeConfig = _defaultDefenseConfig;
            }
            else if (_activeConfig == null)
            {
                _activeConfig = DefenseTimingConfigSO.CreateRuntimeDefault();
            }
        }

        public void BeginAttackSequence()
        {
            if (_activeConfig == null)
            {
                Configure(null);
            }

            _activeWindow = default;
            _hasTriggeredForCurrentStrike = false;
            _resolvedOutcomeForCurrentStrike = DefenseOutcome.Miss;
        }

        public void BeginNextStrike()
        {
            _hasTriggeredForCurrentStrike = false;
            _resolvedOutcomeForCurrentStrike = DefenseOutcome.Miss;
        }

        public bool CanTriggerDefense(float currentTime)
        {
            return !_activeWindow.IsInRecovery(currentTime);
        }

        public bool TryTriggerDefense(
            DefenseActionType action,
            float inputTime,
            ActorAnimationDriver animDriver,
            ActorLocomotionDriver locoDriver)
        {
            if (action == DefenseActionType.None || !CanTriggerDefense(inputTime))
                return false;

            if (_activeConfig == null)
            {
                Configure(null);
            }

            DefenseActionProfile profile = _activeConfig.GetProfile(action);
            if (profile == null)
                return false;

            _activeWindow = profile.CreateWindow(action, inputTime);
            _hasTriggeredForCurrentStrike = true;

            switch (action)
            {
                case DefenseActionType.Dodge:
                    animDriver?.PlayDodge(profile);
                    if (profile.StepDistance > 0.01f)
                    {
                        locoDriver?.PlayDodgeStep(profile.StepDistance, profile.TotalDurationSeconds);
                    }
                    break;

                case DefenseActionType.Parry:
                    animDriver?.PlayParryStartup(profile);
                    break;

                case DefenseActionType.Jump:
                    animDriver?.PlayJump(profile);
                    break;
            }

            return true;
        }

        public DefenseOutcome EvaluateCurrentStrike(StrikeWindow strike, float parryWindowMultiplier = 1f)
        {
            if (_activeWindow.Action == DefenseActionType.None)
            {
                _resolvedOutcomeForCurrentStrike = DefenseOutcome.Miss;
                return _resolvedOutcomeForCurrentStrike;
            }

            _resolvedOutcomeForCurrentStrike = ActiveDefenseEvaluator.EvaluateWindowOverlap(
                _activeWindow,
                strike,
                parryWindowMultiplier
            );
            return _resolvedOutcomeForCurrentStrike;
        }
    }
}
