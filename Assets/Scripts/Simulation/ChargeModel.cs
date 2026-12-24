using System;

namespace CriticalImpulse.Simulation
{
    public sealed class ChargeModel
    {
        public const double ChargeTimeConstant = 0.18;
        public const double DischargeTimeConstant = 0.24;

        public double Voltage { get; private set; }

        public void Step(double seconds, bool connectedToSource)
        {
            double equilibrium = connectedToSource ? 1 : 0;
            double timeConstant = connectedToSource
                ? ChargeTimeConstant : DischargeTimeConstant;
            Voltage = equilibrium + (Voltage - equilibrium)
                * Math.Exp(-seconds / timeConstant);
        }

        public void Reset() => Voltage = 0;
    }
}
