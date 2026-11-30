using UnityEngine;

namespace Expedition33.Combat
{
    /// <summary>
    /// Isolated Overcharge runtime mechanic: builds charges on Perfect QTE/Parry
    /// and discharges them to empower skills marked ConsumesOvercharge.
    /// </summary>
    public class OverchargeMechanic : ICharacterMechanic
    {
        private readonly int _maxCharges;
        private readonly float _damageBonusPerCharge;
        private readonly int _chargesOnPerfectAttackQTE;
        private readonly int _chargesOnPerfectParry;

        private OverchargeMeter _meter;
        private CombatMechanicContext _context;

        public OverchargeMeter Meter => _meter;

        public OverchargeMechanic(
            int maxCharges = 3,
            float damageBonusPerCharge = 0.35f,
            int chargesOnPerfectAttackQTE = 1,
            int chargesOnPerfectParry = 1)
        {
            _maxCharges = Mathf.Max(1, maxCharges);
            _damageBonusPerCharge = Mathf.Max(0f, damageBonusPerCharge);
            _chargesOnPerfectAttackQTE = Mathf.Max(0, chargesOnPerfectAttackQTE);
            _chargesOnPerfectParry = Mathf.Max(0, chargesOnPerfectParry);
        }

        public void Initialize(CombatMechanicContext context)
        {
            Cleanup();
            _context = context;
            _meter = new OverchargeMeter(_maxCharges);
            _meter.OnOverchargeChanged += HandleOverchargeChanged;

            int startingCharges = _context?.PlayerLoadout != null ? _context.PlayerLoadout.GetStartingOvercharge() : 0;
            if (startingCharges > 0)
            {
                _meter.AddCharge(startingCharges);
            }

            _context?.CheatPanel?.RegisterOverchargeMeter(_meter);
            _context?.HUD?.SetOverchargeVisible(true);
            _context?.HUD?.UpdatePlayerOvercharge(_meter.CurrentCharges, _meter.MaxCharges);
        }

        public void OnBasicAttackQTE(QTEOutcome outcome)
        {
            if (_meter == null || outcome != QTEOutcome.Perfect || _chargesOnPerfectAttackQTE <= 0)
                return;

            _meter.AddCharge(_chargesOnPerfectAttackQTE);

            if (_context?.PlayerView != null)
            {
                FloatingCombatText.Spawn(
                    _context.PlayerView.transform.position + Vector3.up * 1.5f,
                    $"+{_chargesOnPerfectAttackQTE} OVERCHARGE",
                    new Color(1f, 0.85f, 0.2f),
                    1.3f);
            }
        }

        public void OnDefenseResolved(DefenseOutcome outcome, ref string feedbackSuffix)
        {
            if (_meter == null || outcome != DefenseOutcome.ParrySuccess || _chargesOnPerfectParry <= 0)
                return;

            _meter.AddCharge(_chargesOnPerfectParry);
            feedbackSuffix = $"{feedbackSuffix}, +{_chargesOnPerfectParry} OVERCHARGE";
        }

        public void ModifySkillMultiplier(SkillDefinitionSO skill, ref float extraMultiplier)
        {
            if (_meter == null || skill == null || !skill.ConsumesOvercharge)
                return;

            int charges = _meter.ConsumeAllCharges();
            if (charges <= 0)
                return;

            extraMultiplier += charges * _damageBonusPerCharge;
            _context?.AudioPlayer?.PlayOverchargeSurge();

            if (_context?.PlayerView != null)
            {
                FloatingCombatText.Spawn(
                    _context.PlayerView.transform.position + Vector3.up * 1.5f,
                    $"OVERCHARGE x{charges}!",
                    Color.cyan,
                    1.4f);
            }
        }

        public void Cleanup()
        {
            if (_meter != null)
            {
                _meter.OnOverchargeChanged -= HandleOverchargeChanged;
            }
        }

        private void HandleOverchargeChanged(int current, int max)
        {
            _context?.HUD?.UpdatePlayerOvercharge(current, max);
        }
    }
}
