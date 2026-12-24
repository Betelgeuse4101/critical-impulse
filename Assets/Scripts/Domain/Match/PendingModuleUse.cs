namespace CriticalImpulse.Domain
{
    internal sealed class PendingModuleUse
    {
        public PendingModuleUse(IModule module, Participant owner,
            MatchState previousState)
        {
            Module = module;
            Owner = owner;
            PreviousState = previousState;
        }

        public IModule Module { get; }
        public Participant Owner { get; }
        public MatchState PreviousState { get; }
    }
}
