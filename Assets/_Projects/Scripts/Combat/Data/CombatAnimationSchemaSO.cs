using UnityEngine;

namespace Expedition33.Combat
{
    /// <summary>
    /// Maps each logical state in CombatCharacter.controller to its base AnimationClip reference
    /// so AnimatorOverrideController can safely override slots at runtime without relying on clip names.
    /// </summary>
    [CreateAssetMenu(fileName = "CombatAnimationSchema", menuName = "Expedition33/Combat/Animation Schema")]
    public class CombatAnimationSchemaSO : ScriptableObject
    {
        public const string IdleState = "Idle";
        public const string MoveForwardState = "MoveForward";
        public const string MoveBackwardState = "MoveBackward";
        public const string AttackAState = "AttackA";
        public const string AttackBState = "AttackB";
        public const string DodgeState = "Dodge";
        public const string JumpState = "Jump";
        public const string ParryStartupState = "ParryStartup";
        public const string ParryDeflectState = "ParryDeflect";
        public const string HitReactLightState = "HitReactLight";
        public const string HitReactHeavyState = "HitReactHeavy";
        public const string FreeAimIdleState = "FreeAimIdle";
        public const string FreeAimFireState = "FreeAimFire";
        public const string DeathState = "Death";

        public static readonly int ActionSpeedHash = Animator.StringToHash("ActionSpeed");

        [Header("Controller")]
        [SerializeField] private RuntimeAnimatorController _baseController;

        [Header("Base Slot Clips (1 unique clip per state in Base Layer)")]
        [SerializeField] private AnimationClip _idleBaseClip;
        [SerializeField] private AnimationClip _moveForwardBaseClip;
        [SerializeField] private AnimationClip _moveBackwardBaseClip;
        [SerializeField] private AnimationClip _attackABaseClip;
        [SerializeField] private AnimationClip _attackBBaseClip;
        [SerializeField] private AnimationClip _dodgeBaseClip;
        [SerializeField] private AnimationClip _jumpBaseClip;
        [SerializeField] private AnimationClip _parryStartupBaseClip;
        [SerializeField] private AnimationClip _parryDeflectBaseClip;
        [SerializeField] private AnimationClip _hitReactLightBaseClip;
        [SerializeField] private AnimationClip _hitReactHeavyBaseClip;
        [SerializeField] private AnimationClip _freeAimIdleBaseClip;
        [SerializeField] private AnimationClip _freeAimFireBaseClip;
        [SerializeField] private AnimationClip _deathBaseClip;

        public RuntimeAnimatorController BaseController => _baseController;
        public AnimationClip IdleBaseClip => _idleBaseClip;
        public AnimationClip MoveForwardBaseClip => _moveForwardBaseClip;
        public AnimationClip MoveBackwardBaseClip => _moveBackwardBaseClip;
        public AnimationClip AttackABaseClip => _attackABaseClip;
        public AnimationClip AttackBBaseClip => _attackBBaseClip;
        public AnimationClip DodgeBaseClip => _dodgeBaseClip;
        public AnimationClip JumpBaseClip => _jumpBaseClip;
        public AnimationClip ParryStartupBaseClip => _parryStartupBaseClip;
        public AnimationClip ParryDeflectBaseClip => _parryDeflectBaseClip;
        public AnimationClip HitReactLightBaseClip => _hitReactLightBaseClip;
        public AnimationClip HitReactHeavyBaseClip => _hitReactHeavyBaseClip;
        public AnimationClip FreeAimIdleBaseClip => _freeAimIdleBaseClip;
        public AnimationClip FreeAimFireBaseClip => _freeAimFireBaseClip;
        public AnimationClip DeathBaseClip => _deathBaseClip;
    }
}
