using System;
using UnityEngine;

namespace Expedition33.Combat
{
    /// <summary>
    /// Facade coordinating a combat actor's composed animation, locomotion, defense-window, and telegraph subsystems.
    /// </summary>
    public class CombatActorView : MonoBehaviour
    {
        [SerializeField] private ActorAnimationDriver _animationDriver;
        [SerializeField] private ActorLocomotionDriver _locomotionDriver;
        [SerializeField] private DefensiveStateTracker _defenseTracker;
        [SerializeField] private CombatTelegraphFeedback _telegraphFeedback;

        private CombatActorStats _stats;

        public CombatActorStats Stats => _stats;
        public ActorAnimationDriver AnimationDriver => _animationDriver;
        public ActorLocomotionDriver LocomotionDriver => _locomotionDriver;
        public DefensiveStateTracker DefenseTracker => _defenseTracker;
        public CombatTelegraphFeedback TelegraphFeedback => _telegraphFeedback;
        public Vector3 HomePosition => _locomotionDriver != null ? _locomotionDriver.HomePosition : transform.position;

        private void Awake()
        {
            EnsureSubcomponents();
        }

        public void Initialize(
            CombatActorStats stats,
            Color tintColor,
            ActorAnimationSetSO animationSet = null,
            DefenseTimingConfigSO defenseConfig = null)
        {
            EnsureSubcomponents();
            _stats = stats;

            _telegraphFeedback.ApplyTint(tintColor);
            _animationDriver.Configure(animationSet, stats != null && stats.IsDefeated);
            _defenseTracker.Configure(defenseConfig);
        }

        public void SetHomePosition(Vector3 position, Quaternion rotation)
        {
            EnsureSubcomponents();
            _locomotionDriver.SetHomePosition(position, rotation);
        }

        public void PlayIdle()
        {
            if (_stats != null && _stats.IsDefeated)
                return;

            _animationDriver?.PlayIdle();
        }

        public void PlayHitReact(bool heavy = false)
        {
            if (_stats != null && _stats.IsDefeated)
                return;

            _animationDriver?.PlayHitReact(heavy);
        }

        public void PlayDeath()
        {
            _animationDriver?.PlayDeath();
        }

        public void PlayFreeAimIdle()
        {
            if (_stats != null && _stats.IsDefeated)
                return;

            _animationDriver?.PlayFreeAimIdle();
        }

        public void PlayFreeAimFire()
        {
            if (_stats != null && _stats.IsDefeated)
                return;

            _animationDriver?.PlayFreeAimFire();
        }

        public void PlayParryDeflect()
        {
            if (_stats != null && _stats.IsDefeated)
                return;

            AnimationClip customDeflect = _defenseTracker != null && _defenseTracker.ActiveConfig != null
                ? _defenseTracker.ActiveConfig.ParryDeflectClip
                : null;
            _animationDriver?.PlayParryDeflect(customDeflect);
        }

        public bool TryTriggerDefense(DefenseActionType action, float inputTime)
        {
            if (_defenseTracker == null)
                return false;

            return _defenseTracker.TryTriggerDefense(action, inputTime, _animationDriver, _locomotionDriver);
        }

        public void AnimateApproach(Vector3 targetPosition, float duration, Action onArrival, float stopDistance = 1.65f)
        {
            EnsureSubcomponents();
            _locomotionDriver.AnimateApproach(targetPosition, duration, onArrival, stopDistance);
        }

        public void AnimateReturn(float duration, Action onArrival)
        {
            EnsureSubcomponents();
            _locomotionDriver.AnimateReturn(duration, onArrival);
        }

        public void FlashColor(Color color, float duration = 0.18f)
        {
            _telegraphFeedback?.FlashColor(color, duration);
        }

        public void PlayTelegraph(StrikePhaseData strike, CombatAudioPlayer audioPlayer = null)
        {
            _telegraphFeedback?.PlayAttackTelegraph(strike, audioPlayer);
        }

        private void EnsureSubcomponents()
        {
            if (_animationDriver == null)
                _animationDriver = GetComponent<ActorAnimationDriver>() ?? gameObject.AddComponent<ActorAnimationDriver>();

            if (_locomotionDriver == null)
                _locomotionDriver = GetComponent<ActorLocomotionDriver>() ?? gameObject.AddComponent<ActorLocomotionDriver>();

            if (_defenseTracker == null)
                _defenseTracker = GetComponent<DefensiveStateTracker>() ?? gameObject.AddComponent<DefensiveStateTracker>();

            if (_telegraphFeedback == null)
                _telegraphFeedback = GetComponent<CombatTelegraphFeedback>() ?? gameObject.AddComponent<CombatTelegraphFeedback>();
        }
    }
}
