using System;

namespace CriticalImpulse.Domain
{
    internal static class VoltModuleChoices
    {
        public static ModuleId? Choose<TStrategy>(OpponentContext context)
            where TStrategy : IOpponent
        {
            ModuleId? chosen = null;
            int bestPriority = 0;
            foreach (ModuleId id in context.AvailableModules)
            {
                if (!ModuleCatalog.TryFind(id, out var module)) continue;
                int priority = module.TacticsFor(typeof(TStrategy))
                    ?.Priority(context) ?? 0;
                if (priority <= bestPriority) continue;

                chosen = id;
                bestPriority = priority;
            }

            return chosen;
        }

        public static bool ShouldReact<TStrategy>(OpponentContext context,
            ModuleId reaction, ModuleId? incomingModule,
            Participant pendingTarget, int pendingDamage,
            Func<OpponentContext, int, Participant> chooseTarget)
            where TStrategy : IOpponent
        {
            if (!ModuleCatalog.TryFind(reaction, out var module)) return false;

            ModuleTactics incomingTactics = null;
            if (incomingModule.HasValue
                && ModuleCatalog.TryFind(incomingModule.Value, out var incoming))
                incomingTactics = incoming.TacticsFor(typeof(TStrategy));

            var decision = new ModuleReaction(context, incomingTactics,
                pendingTarget, pendingDamage, chooseTarget);
            return module.ShouldReact(decision);
        }
    }
}
