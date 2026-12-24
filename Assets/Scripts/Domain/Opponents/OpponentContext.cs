using System.Collections.Generic;

namespace CriticalImpulse.Domain
{
    public sealed class OpponentContext
    {
        public OpponentContext(Participant self, Participant other,
            int cellsRemaining, int criticalRemaining,
            int selfSegments, int otherSegments, int selfMeasurements,
            int otherMeasurements, int measurementCapacity,
            ImpulseType? ownKnownCell, int? ownKnownNextCritical,
            int ownKnownNextCount, IReadOnlyList<ModuleId> availableModules,
            int potentialDamage = 1)
        {
            Self = self;
            Other = other;
            CellsRemaining = cellsRemaining;
            CriticalRemaining = criticalRemaining;
            SelfSegments = selfSegments;
            OtherSegments = otherSegments;
            SelfMeasurements = selfMeasurements;
            OtherMeasurements = otherMeasurements;
            MeasurementCapacity = measurementCapacity;
            OwnKnownCell = ownKnownCell;
            OwnKnownNextCritical = ownKnownNextCritical;
            OwnKnownNextCount = ownKnownNextCount;
            AvailableModules = new List<ModuleId>(availableModules)
                .AsReadOnly();
            PotentialDamage = potentialDamage;
        }

        public Participant Self { get; }
        public Participant Other { get; }
        public int CellsRemaining { get; }
        public int CriticalRemaining { get; }
        public int SelfSegments { get; }
        public int OtherSegments { get; }
        public int SelfMeasurements { get; }
        public int OtherMeasurements { get; }
        public int MeasurementCapacity { get; }
        public ImpulseType? OwnKnownCell { get; }
        public int? OwnKnownNextCritical { get; }
        public int OwnKnownNextCount { get; }
        public IReadOnlyList<ModuleId> AvailableModules { get; }

        public int PotentialDamage { get; }

        public double CriticalChance
        {
            get
            {
                if (OwnKnownCell.HasValue)
                    return OwnKnownCell == ImpulseType.Critical ? 1 : 0;
                if (OwnKnownNextCount > 0 && OwnKnownNextCritical.HasValue)
                    return (double)OwnKnownNextCritical.Value
                        / OwnKnownNextCount;
                return CellsRemaining == 0 ? 0
                    : (double)CriticalRemaining / CellsRemaining;
            }
        }

        internal double WrongClaimChance(ImpulseType claim) =>
            claim == ImpulseType.Critical ? 1 - CriticalChance
                : CriticalChance;
    }
}
