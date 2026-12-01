using UnityEngine;

namespace Expedition33.Combat
{
    /// <summary>
    /// Per-character clip mapping applied to the shared CombatCharacter AnimatorController via AnimatorOverrideController.
    /// </summary>
    [CreateAssetMenu(fileName = "NewActorAnimationSet", menuName = "Expedition33/Combat/Actor Animation Set")]
    public class ActorAnimationSetSO : ScriptableObject
    {
        [Header("Schema & Rig Options")]
        [SerializeField] private CombatAnimationSchemaSO _schema;
        [SerializeField] private RuntimeAnimatorController _baseController;
        [SerializeField] private bool _clampMixamoHips;

        [Header("Locomotion")]
        [SerializeField] private AnimationClip _idleClip;
        [SerializeField] private AnimationClip _moveForwardClip;
        [SerializeField] private AnimationClip _moveBackwardClip;

        [Header("Combat & Defense")]
        [SerializeField] private AnimationClip _defaultAttackClip;
        [SerializeField] private AnimationClip _dodgeClip;
        [SerializeField] private AnimationClip _jumpClip;
        [SerializeField] private AnimationClip _parryStartupClip;
        [SerializeField] private AnimationClip _parryDeflectClip;

        [Header("Free Aim & Reactions")]
        [SerializeField] private AnimationClip _freeAimIdleClip;
        [SerializeField] private AnimationClip _freeAimFireClip;
        [SerializeField] private AnimationClip _hitReactLightClip;
        [SerializeField] private AnimationClip _hitReactHeavyClip;
        [SerializeField] private AnimationClip _deathClip;

        public CombatAnimationSchemaSO Schema => _schema;
        public RuntimeAnimatorController BaseController => _baseController;
        public bool ClampMixamoHips => _clampMixamoHips;
        public AnimationClip IdleClip => _idleClip;
        public AnimationClip MoveForwardClip => _moveForwardClip;
        public AnimationClip MoveBackwardClip => _moveBackwardClip;
        public AnimationClip DefaultAttackClip => _defaultAttackClip;
        public AnimationClip DodgeClip => _dodgeClip;
        public AnimationClip JumpClip => _jumpClip;
        public AnimationClip ParryStartupClip => _parryStartupClip;
        public AnimationClip ParryDeflectClip => _parryDeflectClip;
        public AnimationClip FreeAimIdleClip => _freeAimIdleClip;
        public AnimationClip FreeAimFireClip => _freeAimFireClip;
        public AnimationClip HitReactLightClip => _hitReactLightClip;
        public AnimationClip HitReactHeavyClip => _hitReactHeavyClip;
        public AnimationClip DeathClip => _deathClip;
    }
}
