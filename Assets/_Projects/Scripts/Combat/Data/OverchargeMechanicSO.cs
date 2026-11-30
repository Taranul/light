using UnityEngine;

namespace Expedition33.Combat
{
    [CreateAssetMenu(fileName = "Mechanic_Overcharge", menuName = "Expedition33/Combat/Mechanics/Overcharge Mechanic")]
    public class OverchargeMechanicSO : CharacterMechanicSO
    {
        [SerializeField] private int _maxCharges = 3;
        [SerializeField] private float _damageBonusPerCharge = 0.35f;
        [SerializeField] private int _chargesOnPerfectAttackQTE = 1;
        [SerializeField] private int _chargesOnPerfectParry = 1;

        public int MaxCharges => _maxCharges;
        public float DamageBonusPerCharge => _damageBonusPerCharge;
        public int ChargesOnPerfectAttackQTE => _chargesOnPerfectAttackQTE;
        public int ChargesOnPerfectParry => _chargesOnPerfectParry;

        public override ICharacterMechanic CreateRuntimeMechanic()
        {
            return new OverchargeMechanic(
                _maxCharges,
                _damageBonusPerCharge,
                _chargesOnPerfectAttackQTE,
                _chargesOnPerfectParry);
        }

        public static OverchargeMechanicSO Create(
            int maxCharges = 3,
            float damageBonusPerCharge = 0.35f,
            int chargesOnPerfectAttackQTE = 1,
            int chargesOnPerfectParry = 1)
        {
            var mechanic = CreateInstance<OverchargeMechanicSO>();
            mechanic._maxCharges = Mathf.Max(1, maxCharges);
            mechanic._damageBonusPerCharge = Mathf.Max(0f, damageBonusPerCharge);
            mechanic._chargesOnPerfectAttackQTE = Mathf.Max(0, chargesOnPerfectAttackQTE);
            mechanic._chargesOnPerfectParry = Mathf.Max(0, chargesOnPerfectParry);
            return mechanic;
        }
    }
}
