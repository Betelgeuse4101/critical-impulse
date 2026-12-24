using System;

namespace CriticalImpulse.Domain
{
    public sealed class DistractedVolt : IOpponent
    {
        private const int ModuleChance = 45;
        private const int ReactionChance = 40;

        private readonly Random random;
        private readonly int measurementChance;

        public DistractedVolt(Random random, int measurementChance)
        {
            this.random = random;
            this.measurementChance = measurementChance;
        }

        public ResponseChoice ChooseResponse(OpponentContext context,
            ImpulseType claim, Participant target)
        {
            if (context.SelfMeasurements > 0 && Roll(measurementChance))
                return ResponseChoice.Measure;

            return ResponseChoice.Trust;
        }

        public ImpulseType ChooseClaim(OpponentContext context)
        {
            bool hasReading = context.OwnKnownCell.HasValue
                || context.OwnKnownNextCount > 0;
            bool critical = hasReading
                ? random.NextDouble() < context.CriticalChance
                : random.Next(context.CellsRemaining)
                    < context.CriticalRemaining;
            return critical ? ImpulseType.Critical : ImpulseType.Stable;
        }

        public Participant ChooseTarget(OpponentContext context) =>
            random.Next(2) == 0 ? context.Self : context.Other;

        public ModuleId? ChooseModule(OpponentContext context)
        {
            int count = context.AvailableModules.Count;
            if (count == 0 || !Roll(ModuleChance)) return null;
            return context.AvailableModules[random.Next(count)];
        }

        public bool ShouldReact(OpponentContext context, ModuleId reaction,
            ModuleId? incomingModule, Participant pendingTarget,
            int pendingDamage) => Roll(ReactionChance);

        private bool Roll(int chance) => random.Next(100) < chance;
    }
}
