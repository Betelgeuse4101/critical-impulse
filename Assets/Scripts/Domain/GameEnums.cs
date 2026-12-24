namespace CriticalImpulse.Domain
{
    public enum ImpulseType { Stable, Critical }

    public enum ResponseChoice { Trust, Measure }

    public enum MatchPhase
    {
        Declaration, Response, ModuleReaction, TrustReaction,
        DamageReaction, Finished
    }

    public enum ModuleId
    {
        Oscilloscope, Spectrometer, Grounder, PhaseKey, FieldExciter,
        FaradayCage, VectorInverter, ProtectionAutomaton, SpareSensor,
        ResonanceCoil
    }
}
