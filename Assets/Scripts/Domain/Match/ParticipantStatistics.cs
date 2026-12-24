namespace CriticalImpulse.Domain
{
    public sealed class ParticipantStatistics
    {
        public int SuccessfulBluffs { get; internal set; }
        public int CorrectMeasurements { get; internal set; }
        public int CriticalHitsTaken { get; internal set; }
        public int ModulesUsed { get; internal set; }
    }
}
