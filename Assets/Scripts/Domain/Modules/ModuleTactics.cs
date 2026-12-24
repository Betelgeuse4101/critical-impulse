using System;

namespace CriticalImpulse.Domain
{
    internal sealed class ModuleTactics
    {
        private readonly int priority;
        private readonly Func<OpponentContext, bool> choose;
        private readonly Func<ModuleReaction, bool> counter;

        public ModuleTactics(Type strategy, int priority = 0,
            Func<OpponentContext, bool> choose = null,
            Func<ModuleReaction, bool> counter = null)
        {
            Strategy = strategy;
            this.priority = priority;
            this.choose = choose;
            this.counter = counter;
        }

        public Type Strategy { get; }

        public int Priority(OpponentContext context) =>
            choose?.Invoke(context) == true ? priority : 0;

        public bool ShouldCounter(ModuleReaction reaction) =>
            counter?.Invoke(reaction) == true;
    }
}
