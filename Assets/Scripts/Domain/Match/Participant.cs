using System;
using System.Collections.Generic;

namespace CriticalImpulse.Domain
{
    public sealed class Participant
    {
        private readonly int moduleCapacity;
        private readonly List<ModuleId> modules = new List<ModuleId>();
        private bool blockNextModule;

        internal Participant(string name, int segments, int measurements,
            int moduleCapacity)
        {
            Name = name;
            Segments = segments;
            Measurements = measurements;
            MeasurementCapacity = measurements;
            this.moduleCapacity = moduleCapacity;
            Inventory = modules.AsReadOnly();
        }

        public string Name { get; }
        public ParticipantStatistics Statistics { get; } =
            new ParticipantStatistics();
        public int Segments { get; private set; }
        public int Measurements { get; private set; }
        internal int MeasurementCapacity { get; }
        internal bool CanReceiveModule => modules.Count < moduleCapacity;
        public IReadOnlyList<ModuleId> Inventory { get; }
        internal ImpulseType? KnownCell { get; private set; }
        internal string CellReadingSource { get; private set; }
        internal int? KnownNextCritical { get; private set; }
        internal int KnownNextCount { get; private set; }
        internal string SpectrumReadingSource { get; private set; }

        internal int TakeDamage(int amount)
        {
            int taken = Math.Min(amount, Segments);
            Segments -= taken;
            return taken;
        }

        internal void SpendMeasurement()
        {
            if (Measurements == 0)
                throw new InvalidOperationException("Нет жетонов.");
            Measurements--;
        }

        internal bool RestoreMeasurement()
        {
            if (Measurements >= MeasurementCapacity) return false;
            Measurements++;
            return true;
        }

        internal void ReceiveModule(ModuleId id)
        {
            if (!CanReceiveModule)
                throw new InvalidOperationException("Инвентарь заполнен.");
            modules.Add(id);
        }

        internal void RemoveModuleAt(int index) => modules.RemoveAt(index);

        internal void BlockNextModule() => blockNextModule = true;

        internal bool TakeModuleBlock()
        {
            bool blocked = blockNextModule;
            blockNextModule = false;
            return blocked;
        }

        internal void ReadCell(ImpulseType cell, string source)
        {
            KnownCell = cell;
            CellReadingSource = source;
        }

        internal void ReadSpectrum(int count, int critical, string source)
        {
            KnownNextCount = count;
            KnownNextCritical = critical;
            SpectrumReadingSource = source;
        }

        internal void ClearReading()
        {
            KnownCell = null;
            CellReadingSource = null;
            KnownNextCritical = null;
            KnownNextCount = 0;
            SpectrumReadingSource = null;
        }
    }
}
