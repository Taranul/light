using NUnit.Framework;
using UnityEngine;
using Expedition33.Combat;

namespace Expedition33.Tests
{
    [TestFixture]
    public class CharacterMechanicTests
    {
        [Test]
        public void BasicActorData_HasNoMechanicsByDefault()
        {
            var actorData = ScriptableObject.CreateInstance<CombatActorDataSO>();
            Assert.IsNotNull(actorData.Mechanics);
            Assert.AreEqual(0, actorData.Mechanics.Count);
        }

        [Test]
        public void OverchargeMechanicSO_CreatesRuntimeMechanicWithConfiguredValues()
        {
            var so = OverchargeMechanicSO.Create(
                maxCharges: 4,
                damageBonusPerCharge: 0.5f,
                chargesOnPerfectAttackQTE: 2,
                chargesOnPerfectParry: 1);

            var mechanic = so.CreateRuntimeMechanic() as OverchargeMechanic;
            Assert.IsNotNull(mechanic);

            mechanic.Initialize(new CombatMechanicContext(null, null, null, null, null));
            Assert.IsNotNull(mechanic.Meter);
            Assert.AreEqual(4, mechanic.Meter.MaxCharges);
            Assert.AreEqual(0, mechanic.Meter.CurrentCharges);
        }

        [Test]
        public void OverchargeMechanic_InitializesWithStartingPictoCharges()
        {
            var loadout = new PictoLoadout(maxLuminaPoints: 5);
            var picto = PictoDefinitionSO.Create(
                "Charged Picto",
                "Starts battle with overcharge.",
                luminaCost: 2,
                passive: PictoPassiveType.OverchargeStart,
                passiveValue: 2f);
            loadout.TryEquipPicto(picto);

            var mechanic = new OverchargeMechanic();
            mechanic.Initialize(new CombatMechanicContext(null, null, null, loadout, null));

            Assert.AreEqual(2, mechanic.Meter.CurrentCharges);
        }

        [Test]
        public void OverchargeMechanic_GainsChargeOnlyOnPerfectAttackQTE()
        {
            var mechanic = new OverchargeMechanic(maxCharges: 3, chargesOnPerfectAttackQTE: 1);
            mechanic.Initialize(new CombatMechanicContext(null, null, null, null, null));

            mechanic.OnBasicAttackQTE(QTEOutcome.None);
            mechanic.OnBasicAttackQTE(QTEOutcome.Good);
            Assert.AreEqual(0, mechanic.Meter.CurrentCharges);

            mechanic.OnBasicAttackQTE(QTEOutcome.Perfect);
            Assert.AreEqual(1, mechanic.Meter.CurrentCharges);
        }

        [Test]
        public void OverchargeMechanic_GainsChargeAndAppendsSuffixOnlyOnParrySuccess()
        {
            var mechanic = new OverchargeMechanic(maxCharges: 3, chargesOnPerfectParry: 1);
            mechanic.Initialize(new CombatMechanicContext(null, null, null, null, null));

            string suffix = string.Empty;
            mechanic.OnDefenseResolved(DefenseOutcome.DodgeSuccess, ref suffix);
            mechanic.OnDefenseResolved(DefenseOutcome.JumpSuccess, ref suffix);
            mechanic.OnDefenseResolved(DefenseOutcome.Miss, ref suffix);

            Assert.AreEqual(0, mechanic.Meter.CurrentCharges);
            Assert.AreEqual(string.Empty, suffix);

            mechanic.OnDefenseResolved(DefenseOutcome.ParrySuccess, ref suffix);
            Assert.AreEqual(1, mechanic.Meter.CurrentCharges);
            Assert.AreEqual(", +1 OVERCHARGE", suffix);
        }

        [Test]
        public void OverchargeMechanic_ModifySkillMultiplier_ConsumesOnlyWhenSkillConsumesOvercharge()
        {
            var mechanic = new OverchargeMechanic(maxCharges: 3, damageBonusPerCharge: 0.35f);
            mechanic.Initialize(new CombatMechanicContext(null, null, null, null, null));
            mechanic.Meter.AddCharge(2);

            var genericSkill = SkillDefinitionSO.CreateSkill("Heavy Cleave", 3, 2.2f, "Generic strike", consumesOvercharge: false);
            var overchargeSkill = SkillDefinitionSO.CreateSkill("Overcharge Cleave", 3, 2.2f, "Overcharge strike", consumesOvercharge: true);

            float extraMultiplier = 0f;
            mechanic.ModifySkillMultiplier(genericSkill, ref extraMultiplier);
            Assert.AreEqual(0f, extraMultiplier, 0.001f);
            Assert.AreEqual(2, mechanic.Meter.CurrentCharges);

            mechanic.ModifySkillMultiplier(overchargeSkill, ref extraMultiplier);
            Assert.AreEqual(0.70f, extraMultiplier, 0.001f);
            Assert.AreEqual(0, mechanic.Meter.CurrentCharges);

            mechanic.Cleanup();
        }
    }
}
