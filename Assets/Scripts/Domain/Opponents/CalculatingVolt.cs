using System;

namespace CriticalImpulse.Domain
{
    public sealed class CalculatingVolt : IOpponent
    {
        private const double CriticalMajority = 0.5;
        private const double VerificationThreshold = 0.6;

        private readonly Random random;

        public CalculatingVolt(Random random = null)
        {
            this.random = random ?? new Random();
        }

        public ResponseChoice ChooseResponse(OpponentContext context,
            ImpulseType claim, Participant target)
        {
            double wrongClaim = context.WrongClaimChance(claim);
            return context.SelfMeasurements > 0
                && wrongClaim >= VerificationThreshold
                ? ResponseChoice.Measure : ResponseChoice.Trust;
        }

        public ImpulseType ChooseClaim(OpponentContext context) =>
            random.NextDouble() < context.CriticalChance
                ? ImpulseType.Critical : ImpulseType.Stable;

        public Participant ChooseTarget(OpponentContext context) =>
            context.CriticalChance >= CriticalMajority
                ? context.Other : context.Self;

        public ModuleId? ChooseModule(OpponentContext context) =>
            VoltModuleChoices.Choose<CalculatingVolt>(context);

        public bool ShouldReact(OpponentContext context, ModuleId reaction,
            ModuleId? incomingModule, Participant pendingTarget,
            int pendingDamage) =>
            VoltModuleChoices.ShouldReact<CalculatingVolt>(context, reaction,
                incomingModule, pendingTarget, pendingDamage,
                (state, _) => ChooseTarget(state));
    }
}
