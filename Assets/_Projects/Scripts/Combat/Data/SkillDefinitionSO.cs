using UnityEngine;

namespace Expedition33.Combat
{
    [CreateAssetMenu(fileName = "NewSkillDefinition", menuName = "Expedition33/Combat/Skill Definition")]
    public class SkillDefinitionSO : ScriptableObject
    {
        [SerializeField] private string _skillName = "Heavy Strike";
        [SerializeField] private int _apCost = 2;
        [SerializeField] private float _damageMultiplier = 1.5f;
        [SerializeField] private string _description = "Strikes with concentrated force.";
        [SerializeField] private int _hitCount = 1;
        [SerializeField] private StatusEffectType _inflictedStatus = StatusEffectType.None;
        [SerializeField] private int _statusDuration = 0;
        [SerializeField] private bool _consumesOvercharge = false;

        [Header("Animation & Timing")]
        [SerializeField] private AttackActionConfig _actionConfig;

        public string SkillName => _skillName;
        public int APCost => _apCost;
        public float DamageMultiplier => _damageMultiplier;
        public string Description => _description;
        public int HitCount => _hitCount;
        public StatusEffectType InflictedStatus => _inflictedStatus;
        public int StatusDuration => _statusDuration;
        public bool ConsumesOvercharge => _consumesOvercharge;
        public AttackActionConfig ActionConfig => _actionConfig;

        public AttackActionConfig ResolveActionConfig()
        {
            if (_actionConfig != null && (_actionConfig.HasConfiguredStrikes || _actionConfig.Clip != null))
            {
                return _actionConfig;
            }

            return AttackActionConfig.CreateDefault(
                clip: null,
                fallbackDuration: 1.25f,
                speedScale: 1.25f,
                impactNormalized: 0.62f
            );
        }

        public static SkillDefinitionSO CreateSkill(
            string name,
            int apCost,
            float multiplier,
            string desc,
            StatusEffectType status = StatusEffectType.None,
            int statusDuration = 0,
            bool consumesOvercharge = false)
        {
            var skill = CreateInstance<SkillDefinitionSO>();
            skill._skillName = name;
            skill._apCost = apCost;
            skill._damageMultiplier = multiplier;
            skill._description = desc;
            skill._inflictedStatus = status;
            skill._statusDuration = statusDuration;
            skill._consumesOvercharge = consumesOvercharge;
            return skill;
        }
    }
}
