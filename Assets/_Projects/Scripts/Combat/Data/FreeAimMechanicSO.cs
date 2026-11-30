using UnityEngine;

namespace Expedition33.Combat
{
    [CreateAssetMenu(fileName = "Mechanic_FreeAim", menuName = "Expedition33/Combat/Mechanics/Free Aim Mechanic")]
    public class FreeAimMechanicSO : CharacterMechanicSO
    {
        [SerializeField] private int _apCostPerShot = 1;
        [SerializeField] private float _aimDuration = 4.0f;
        [SerializeField] private float _weakPointMultiplier = 2.0f;
        [SerializeField] private float _bodyMultiplier = 1.0f;
        [SerializeField] private float _armoredMultiplier = 0.5f;
        [SerializeField] private float _maxRange = 60f;

        public int APCostPerShot => _apCostPerShot;
        public float AimDuration => _aimDuration;
        public float WeakPointMultiplier => _weakPointMultiplier;
        public float BodyMultiplier => _bodyMultiplier;
        public float ArmoredMultiplier => _armoredMultiplier;
        public float MaxRange => _maxRange;

        public override ICharacterMechanic CreateRuntimeMechanic()
        {
            return new FreeAimMechanic(
                _apCostPerShot,
                _aimDuration,
                _weakPointMultiplier,
                _bodyMultiplier,
                _armoredMultiplier,
                _maxRange);
        }

        public static FreeAimMechanicSO Create(
            int apCostPerShot = 1,
            float aimDuration = 4.0f,
            float weakPointMultiplier = 2.0f,
            float bodyMultiplier = 1.0f,
            float armoredMultiplier = 0.5f,
            float maxRange = 60f)
        {
            var mechanic = CreateInstance<FreeAimMechanicSO>();
            mechanic._apCostPerShot = Mathf.Max(1, apCostPerShot);
            mechanic._aimDuration = Mathf.Max(0.5f, aimDuration);
            mechanic._weakPointMultiplier = Mathf.Max(0f, weakPointMultiplier);
            mechanic._bodyMultiplier = Mathf.Max(0f, bodyMultiplier);
            mechanic._armoredMultiplier = Mathf.Max(0f, armoredMultiplier);
            mechanic._maxRange = Mathf.Max(1f, maxRange);
            return mechanic;
        }
    }
}
