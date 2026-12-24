using System;

namespace CriticalImpulse.Domain
{
    public sealed class ModuleUse
    {
        private const int SpectrumSize = 3;
        private readonly ImpulseGenerator generator;
        private readonly Participant owner;
        private readonly DuelTurn turn;
        private readonly string moduleName;

        internal ModuleUse(ImpulseGenerator generator, Participant owner,
            DuelTurn turn, string moduleName)
        {
            this.generator = generator;
            this.owner = owner;
            this.turn = turn;
            this.moduleName = moduleName;
        }

        internal bool Cancelled { get; private set; }
        internal bool QueueChanged { get; private set; }

        public void ReadCell() =>
            owner.ReadCell(generator.Current, moduleName);

        public void ReadSpectrum()
        {
            int count = Math.Min(SpectrumSize, generator.Remaining);
            owner.ReadSpectrum(count, generator.CountCritical(count), moduleName);
        }

        public void Ground() => turn.Ground(generator.Current);

        public void Rotate()
        {
            generator.Rotate();
            QueueChanged = true;
        }

        public void Shuffle()
        {
            generator.Shuffle();
            QueueChanged = true;
        }

        public void Shield() => turn.Shield();
        public void Invert() => turn.Invert();
        public void Cancel() => Cancelled = true;
        public void RestoreToken() => owner.RestoreMeasurement();
        public void Amplify() => turn.Amplify();
    }
}
