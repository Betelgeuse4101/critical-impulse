namespace CriticalImpulse.Domain
{
    public sealed class TurnResolution
    {
        internal TurnResolution(Participant author, Participant target,
            Participant damagedParticipant, ImpulseType actual,
            ResponseChoice response, bool exposed, int damageAmount,
            bool grounded, bool shielded)
        {
            Author = author;
            Target = target;
            DamagedParticipant = damagedParticipant;
            Actual = actual;
            Response = response;
            Exposed = exposed;
            DamageAmount = damageAmount;
            Grounded = grounded;
            Shielded = shielded;
        }

        public Participant Author { get; }
        public Participant Target { get; }
        public Participant DamagedParticipant { get; }
        public ImpulseType Actual { get; }
        public ResponseChoice Response { get; }
        public bool Exposed { get; }
        public int DamageAmount { get; }
        public bool Grounded { get; }
        public bool Shielded { get; }
        public bool RepeatTurn { get; internal set; }
        public bool RestoredMeasurement { get; internal set; }
        public ModuleId? AwardedModule { get; internal set; }
        public bool BlockedOtherModule { get; internal set; }
    }
}
