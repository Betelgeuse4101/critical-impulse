using System;

namespace CriticalImpulse.Domain
{
    internal sealed class MatchState
    {
        private readonly Func<TurnResolution> advanceOpponent;
        private readonly Func<IModule, Participant, TurnResolution> useModule;
        private readonly Func<TurnResolution> continueReaction;
        private readonly Func<string> moduleBlockedReason;

        public MatchState(MatchPhase phase,
            Func<TurnResolution> advanceOpponent = null,
            Func<IModule, Participant, TurnResolution> useModule = null,
            Func<TurnResolution> continueReaction = null,
            Func<string> moduleBlockedReason = null)
        {
            Phase = phase;
            this.advanceOpponent = advanceOpponent;
            this.useModule = useModule;
            this.continueReaction = continueReaction;
            this.moduleBlockedReason = moduleBlockedReason;
        }

        public MatchPhase Phase { get; }
        public bool IsReaction => continueReaction != null;

        public TurnResolution AdvanceOpponent() => advanceOpponent();

        public TurnResolution UseModule(IModule module, Participant owner) =>
            useModule(module, owner);

        public string ModuleBlockedReason() =>
            moduleBlockedReason?.Invoke() ?? string.Empty;

        public TurnResolution Resume() => continueReaction?.Invoke();
    }
}
