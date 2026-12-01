using NUnit.Framework;
using UnityEngine;
using Expedition33.Combat;

namespace Expedition33.Tests
{
    [TestFixture]
    public class AnimationTimingTests
    {
        [Test]
        public void AttackTimelineSampler_LinearSpeed_MatchesClipLengthAndRoundTrips()
        {
            var curve = AnimationCurve.Linear(0f, 1f, 1f, 1f);
            var sampler = new AttackTimelineSampler(clipLength: 2.0f, speedScale: 1.0f, curve);

            Assert.AreEqual(2.0f, sampler.TotalDurationSeconds, 0.01f);
            Assert.AreEqual(1.0f, sampler.NormalizedToSeconds(0.5f), 0.01f);
            Assert.AreEqual(0.5f, sampler.SecondsToNormalized(1.0f), 0.01f);
        }

        [Test]
        public void AttackTimelineSampler_VariableSpeedCurve_SlowsWindupAndAcceleratesSnap()
        {
            // 0..0.5 runs at 0.5x (takes 1.0s on a 1.0s clip), 0.5..1.0 runs at 2.0x (takes 0.25s)
            var curve = new AnimationCurve(
                new Keyframe(0f, 0.5f),
                new Keyframe(0.49f, 0.5f),
                new Keyframe(0.51f, 2.0f),
                new Keyframe(1f, 2.0f)
            );
            var sampler = new AttackTimelineSampler(clipLength: 1.0f, speedScale: 1.0f, curve);

            float halfTime = sampler.NormalizedToSeconds(0.5f);
            float totalTime = sampler.TotalDurationSeconds;

            Assert.Greater(halfTime, 0.85f);
            Assert.Less(totalTime - halfTime, 0.35f);
            Assert.AreEqual(0.5f, sampler.SecondsToNormalized(halfTime), 0.02f);
        }

        [Test]
        public void EvaluateWindowOverlap_DodgeIFramesOverlapStrike_ReturnsDodgeSuccess()
        {
            var strike = new StrikeWindow(0.80f, 0.96f, 0.88f, AttackTelegraphType.Standard);
            var dodge = new DefenseWindow(DefenseActionType.Dodge, inputTime: 0.70f, startupSeconds: 0.03f, activeDurationSeconds: 0.28f, recoverySeconds: 0.24f);

            DefenseOutcome outcome = ActiveDefenseEvaluator.EvaluateWindowOverlap(dodge, strike);
            Assert.AreEqual(DefenseOutcome.DodgeSuccess, outcome);
        }

        [Test]
        public void EvaluateWindowOverlap_EarlyDodgeLandsInRecovery_ReturnsMiss()
        {
            var strike = new StrikeWindow(0.90f, 1.02f, 0.96f, AttackTelegraphType.Standard);
            // Active ends at 0.40 + 0.02 + 0.25 = 0.67s, well before strike 0.90s
            var dodge = new DefenseWindow(DefenseActionType.Dodge, inputTime: 0.40f, startupSeconds: 0.02f, activeDurationSeconds: 0.25f, recoverySeconds: 0.30f);

            Assert.IsTrue(dodge.IsInRecovery(0.92f));
            Assert.AreEqual(DefenseOutcome.Miss, ActiveDefenseEvaluator.EvaluateWindowOverlap(dodge, strike));
        }

        [Test]
        public void EvaluateWindowOverlap_LateDodgeStartupTooSlow_ReturnsMiss()
        {
            var strike = new StrikeWindow(0.80f, 0.90f, 0.85f, AttackTelegraphType.Standard);
            // Active starts at 0.88 + 0.05 = 0.93s, after strike ended at 0.90s
            var dodge = new DefenseWindow(DefenseActionType.Dodge, inputTime: 0.88f, startupSeconds: 0.05f, activeDurationSeconds: 0.25f, recoverySeconds: 0.20f);

            Assert.AreEqual(DefenseOutcome.Miss, ActiveDefenseEvaluator.EvaluateWindowOverlap(dodge, strike));
        }

        [Test]
        public void EvaluateWindowOverlap_ParryMultiplierExtendsActiveWindow()
        {
            var strike = new StrikeWindow(0.80f, 0.90f, 0.85f, AttackTelegraphType.Standard);
            // Input at 0.58s: startup 0.02 -> active start 0.60s, base active 0.16 -> end 0.76s (misses 0.80s)
            // With 1.5x parry multiplier: active 0.24 -> end 0.84s (overlaps 0.80s!)
            var parry = new DefenseWindow(DefenseActionType.Parry, inputTime: 0.58f, startupSeconds: 0.02f, activeDurationSeconds: 0.16f, recoverySeconds: 0.30f);

            Assert.AreEqual(DefenseOutcome.Miss, ActiveDefenseEvaluator.EvaluateWindowOverlap(parry, strike, 1.0f));
            Assert.AreEqual(DefenseOutcome.ParrySuccess, ActiveDefenseEvaluator.EvaluateWindowOverlap(parry, strike, 1.5f));
        }

        [Test]
        public void EvaluateWindowOverlap_GroundSweepAndUnblockableRules_Enforced()
        {
            var sweep = new StrikeWindow(0.80f, 0.95f, 0.88f, AttackTelegraphType.GroundSweep);
            var unblockable = new StrikeWindow(0.80f, 0.95f, 0.88f, AttackTelegraphType.HeavyUnblockable);

            var dodge = new DefenseWindow(DefenseActionType.Dodge, 0.75f, 0.02f, 0.30f, 0.20f);
            var parry = new DefenseWindow(DefenseActionType.Parry, 0.75f, 0.02f, 0.25f, 0.20f);
            var jump = new DefenseWindow(DefenseActionType.Jump, 0.75f, 0.02f, 0.35f, 0.20f);

            Assert.AreEqual(DefenseOutcome.InvalidAction, ActiveDefenseEvaluator.EvaluateWindowOverlap(dodge, sweep));
            Assert.AreEqual(DefenseOutcome.InvalidAction, ActiveDefenseEvaluator.EvaluateWindowOverlap(parry, sweep));
            Assert.AreEqual(DefenseOutcome.JumpSuccess, ActiveDefenseEvaluator.EvaluateWindowOverlap(jump, sweep));

            Assert.AreEqual(DefenseOutcome.InvalidAction, ActiveDefenseEvaluator.EvaluateWindowOverlap(parry, unblockable));
            Assert.AreEqual(DefenseOutcome.DodgeSuccess, ActiveDefenseEvaluator.EvaluateWindowOverlap(dodge, unblockable));
        }

        [Test]
        public void DefensiveStateTracker_EnforcesRecoveryLockoutAndEvaluatesOverlap()
        {
            var go = new GameObject("PlayerDefenseTest");
            try
            {
                var tracker = go.AddComponent<DefensiveStateTracker>();
                var config = DefenseTimingConfigSO.CreateRuntimeDefault();
                tracker.Configure(config);
                tracker.BeginAttackSequence();

                // Trigger Dodge at t=0.10s (startup=0.02, active=0.30, recovery=0.24 => recovery ends at 0.66s)
                Assert.IsTrue(tracker.TryTriggerDefense(DefenseActionType.Dodge, 0.10f, null, null));

                // Cannot spam another Dodge at t=0.45s while still in recovery
                Assert.IsFalse(tracker.TryTriggerDefense(DefenseActionType.Dodge, 0.45f, null, null));

                // Strike overlapping active window [0.12..0.42] succeeds
                var hitStrike = new StrikeWindow(0.35f, 0.48f, 0.40f, AttackTelegraphType.Standard);
                Assert.AreEqual(DefenseOutcome.DodgeSuccess, tracker.EvaluateCurrentStrike(hitStrike));

                // After recovery ends at t=0.70s, player can trigger Parry for Strike 2
                tracker.BeginNextStrike();
                Assert.IsTrue(tracker.TryTriggerDefense(DefenseActionType.Parry, 0.70f, null, null));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ActorAnimationDriver_FiresAllStrikeMarkersInOrder()
        {
            var go = new GameObject("AnimDriverTest");
            try
            {
                var driver = go.AddComponent<ActorAnimationDriver>();
                var config = AttackActionConfig.CreateDefault(
                    clip: null,
                    fallbackDuration: 1.0f,
                    speedScale: 1.0f,
                    impactNormalized: 0.5f
                );

                var log = new System.Collections.Generic.List<string>();
                driver.PlayAttack(
                    config,
                    externalSpeedMultiplier: 1.0f,
                    onTelegraphCue: _ => log.Add("cue"),
                    onStrikeStart: _ => log.Add("start"),
                    onStrikeImpact: _ => log.Add("impact"),
                    onStrikeEnd: _ => log.Add("end"),
                    onNormalizedProgress: null,
                    onComplete: () => log.Add("complete")
                );

                // Drive Update via reflection in EditMode to advance 1.1s in 0.1s steps
                var updateMethod = typeof(ActorAnimationDriver).GetMethod("UpdateActiveAttack", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Assert.IsNotNull(updateMethod);

                for (int i = 0; i < 11; i++)
                {
                    updateMethod.Invoke(driver, new object[] { 0.1f });
                }

                CollectionAssert.AreEqual(new[] { "cue", "start", "impact", "end", "complete" }, log);
                Assert.IsFalse(driver.IsPlayingAttack);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
