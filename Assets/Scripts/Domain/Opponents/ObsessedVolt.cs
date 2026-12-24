using System;

namespace CriticalImpulse.Domain
{
    public sealed class ObsessedVolt : IOpponent
    {
        private const double NormalAttackThreshold = 0.45;
        private const double FinishingAttackThreshold = 0.25;
        private const double RecoveryAttackThreshold = 0.55;
        private const double VerificationThreshold = 0.65;
        private const double ThreatVerificationThreshold = 0.4;
        private const double LastTokenThreshold = 0.75;
        private const int FavorLikelyClaimEvery = 4;

        private readonly Random random;

        public ObsessedVolt(Random random = null)
        {
            this.random = random ?? new Random();
        }

        public ResponseChoice ChooseResponse(OpponentContext context,
            ImpulseType claim, Participant target)
        {
            if (context.SelfMeasurements == 0) return ResponseChoice.Trust;

            double wrongClaim = context.WrongClaimChance(claim);
            if (wrongClaim == 1) return ResponseChoice.Measure;

            bool otherCanLose = context.OtherSegments
                <= context.PotentialDamage;
            if (target == context.Other && otherCanLose
                && claim == ImpulseType.Stable)
                return ResponseChoice.Trust;

            bool threatensFinish = otherCanLose
                || (target == context.Self
                    && context.SelfSegments <= context.PotentialDamage);
            double threshold = threatensFinish ? ThreatVerificationThreshold
                : context.SelfMeasurements == 1 ? LastTokenThreshold
                : VerificationThreshold;
            return wrongClaim >= threshold
                ? ResponseChoice.Measure : ResponseChoice.Trust;
        }

        public ImpulseType ChooseClaim(OpponentContext context)
        {
            double critical = context.CriticalChance;
            bool chooseLikely = random.Next(FavorLikelyClaimEvery) == 0;
            bool claimsCritical = chooseLikely ? critical >= 0.5
                : random.NextDouble() < critical;
            return claimsCritical ? ImpulseType.Critical : ImpulseType.Stable;
        }

        public Participant ChooseTarget(OpponentContext context) =>
            ChooseTarget(context, 1);

        public ModuleId? ChooseModule(OpponentContext context) =>
            VoltModuleChoices.Choose<ObsessedVolt>(context);

        public bool ShouldReact(OpponentContext context, ModuleId reaction,
            ModuleId? incomingModule, Participant pendingTarget,
            int pendingDamage) =>
            VoltModuleChoices.ShouldReact<ObsessedVolt>(context, reaction,
                incomingModule, pendingTarget, pendingDamage,
                ChooseTarget);

        private static Participant ChooseTarget(OpponentContext context,
            int damage)
        {
            double threshold = NormalAttackThreshold;
            if (context.OtherSegments <= damage
                || context.SelfSegments <= damage)
                threshold = FinishingAttackThreshold;
            else if (context.SelfMeasurements < context.MeasurementCapacity)
                threshold = RecoveryAttackThreshold;

            return context.CriticalChance >= threshold
                ? context.Other : context.Self;
        }
    }
}
