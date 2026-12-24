using System;

namespace CriticalImpulse.Domain
{
    internal sealed class ModuleReaction
    {
        private readonly ModuleTactics incomingTactics;
        private readonly Func<OpponentContext, int, Participant> chooseTarget;

        public ModuleReaction(OpponentContext opponent,
            ModuleTactics incomingTactics, Participant pendingTarget,
            int pendingDamage,
            Func<OpponentContext, int, Participant> chooseTarget)
        {
            Opponent = opponent;
            this.incomingTactics = incomingTactics;
            PendingTarget = pendingTarget;
            PendingDamage = pendingDamage;
            this.chooseTarget = chooseTarget;
        }

        public OpponentContext Opponent { get; }
        public Participant PendingTarget { get; }
        public int PendingDamage { get; }

        public bool WouldChangeTarget() => PendingTarget != null
            && PendingTarget != chooseTarget(Opponent, Math.Max(1, PendingDamage));

        public bool ShouldCounterIncoming() =>
            incomingTactics?.ShouldCounter(this) == true;
    }
}
