using UnityEngine;

namespace Expedition33.Combat
{
    public static class ActiveDefenseEvaluator
    {
        private const float OverlapEpsilon = 0.0005f;

        /// <summary>
        /// Evaluates a single-timestamp defensive input against a legacy HitWindowDefinition.
        /// </summary>
        public static DefenseOutcome Evaluate(
            DefenseActionType action,
            float inputTime,
            float strikeTime,
            HitWindowDefinition window,
            float parryWindowMultiplier = 1.0f)
        {
            if (action == DefenseActionType.None)
                return DefenseOutcome.Miss;

            if (!IsActionValidForTelegraph(action, window.TelegraphType))
                return DefenseOutcome.InvalidAction;

            float timeDiff = Mathf.Abs(inputTime - strikeTime);

            switch (action)
            {
                case DefenseActionType.Parry:
                    return timeDiff <= window.ParryHalfWindow * parryWindowMultiplier
                        ? DefenseOutcome.ParrySuccess
                        : DefenseOutcome.Miss;

                case DefenseActionType.Dodge:
                    return timeDiff <= window.DodgeHalfWindow
                        ? DefenseOutcome.DodgeSuccess
                        : DefenseOutcome.Miss;

                case DefenseActionType.Jump:
                    return timeDiff <= window.JumpHalfWindow
                        ? DefenseOutcome.JumpSuccess
                        : DefenseOutcome.Miss;

                default:
                    return DefenseOutcome.Miss;
            }
        }

        /// <summary>
        /// Evaluates whether a player's active defense window (i-frames / parry / airborne)
        /// overlaps an incoming strike's active hit window.
        /// </summary>
        public static DefenseOutcome EvaluateWindowOverlap(
            DefenseWindow defense,
            StrikeWindow strike,
            float parryWindowMultiplier = 1.0f)
        {
            if (defense.Action == DefenseActionType.None)
                return DefenseOutcome.Miss;

            if (!IsActionValidForTelegraph(defense.Action, strike.TelegraphType))
                return DefenseOutcome.InvalidAction;

            float effectiveEnd = defense.Action == DefenseActionType.Parry
                ? defense.ActiveStartTime + defense.ActiveDuration * Mathf.Max(0.1f, parryWindowMultiplier)
                : defense.ActiveEndTime;

            if (!Overlaps(defense.ActiveStartTime, effectiveEnd, strike.ActiveStartTime, strike.ActiveEndTime))
                return DefenseOutcome.Miss;

            return defense.Action switch
            {
                DefenseActionType.Parry => DefenseOutcome.ParrySuccess,
                DefenseActionType.Dodge => DefenseOutcome.DodgeSuccess,
                DefenseActionType.Jump => DefenseOutcome.JumpSuccess,
                _ => DefenseOutcome.Miss
            };
        }

        public static bool IsActionValidForTelegraph(DefenseActionType action, AttackTelegraphType telegraphType)
        {
            return action switch
            {
                DefenseActionType.Parry => telegraphType != AttackTelegraphType.HeavyUnblockable
                                           && telegraphType != AttackTelegraphType.GroundSweep,
                DefenseActionType.Dodge => telegraphType != AttackTelegraphType.GroundSweep,
                DefenseActionType.Jump => telegraphType == AttackTelegraphType.GroundSweep,
                _ => false
            };
        }

        public static bool Overlaps(float aStart, float aEnd, float bStart, float bEnd)
        {
            return Mathf.Min(aEnd, bEnd) + OverlapEpsilon >= Mathf.Max(aStart, bStart);
        }
    }
}
