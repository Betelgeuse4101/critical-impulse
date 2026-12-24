using System;

namespace CriticalImpulse.Domain
{
    internal sealed class ImpulseGenerator
    {
        private readonly Random random;
        private readonly ImpulseType[] cells;
        private int currentIndex;

        public ImpulseGenerator(int cellCount, int criticalCount, Random random)
        {
            this.random = random;
            cells = new ImpulseType[cellCount];
            Fill(criticalCount);
        }

        public int Remaining => cells.Length - currentIndex;
        public int CriticalRemaining { get; private set; }
        public int CycleNumber { get; private set; } = 1;
        public ImpulseType Current => cells[currentIndex];

        public void Consume()
        {
            if (Current == ImpulseType.Critical) CriticalRemaining--;
            currentIndex++;
        }

        public void Recharge()
        {
            int criticalCount = cells.Length == 2 ? 1
                : random.Next(1, cells.Length - 1) + random.Next(2);
            Fill(criticalCount);
            CycleNumber++;
        }

        public int CountCritical(int count)
        {
            int critical = 0;
            for (int i = currentIndex; i < currentIndex + count; i++)
            {
                if (cells[i] == ImpulseType.Critical) critical++;
            }

            return critical;
        }

        public void Rotate()
        {
            ImpulseType moved = Current;
            Array.Copy(cells, currentIndex + 1, cells, currentIndex,
                Remaining - 1);
            cells[cells.Length - 1] = moved;
        }

        public void Shuffle()
        {
            for (int i = cells.Length - 1; i > currentIndex; i--)
            {
                int other = currentIndex + random.Next(i - currentIndex + 1);
                (cells[i], cells[other]) = (cells[other], cells[i]);
            }
        }

        private void Fill(int criticalCount)
        {
            currentIndex = 0;
            CriticalRemaining = criticalCount;
            for (int i = 0; i < cells.Length; i++)
                cells[i] = i < criticalCount
                    ? ImpulseType.Critical : ImpulseType.Stable;
            Shuffle();
        }
    }
}
