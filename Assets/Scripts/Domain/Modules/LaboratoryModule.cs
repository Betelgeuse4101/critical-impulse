using System;
using System.Collections.Generic;
using System.Linq;

namespace CriticalImpulse.Domain
{
    internal sealed class LaboratoryModule : IModule
    {
        private readonly Action<ModuleUse> apply;
        private readonly Func<Participant, string> unavailableReason;
        private readonly Func<ModuleReaction, bool> react;
        private readonly Dictionary<Type, ModuleTactics> tacticsByStrategy;

        public LaboratoryModule(ModuleId id, string name,
            string description, MatchPhase phase, Action<ModuleUse> apply,
            Func<Participant, string> unavailableReason = null,
            Func<ModuleReaction, bool> react = null,
            params ModuleTactics[] tactics)
        {
            Id = id;
            Name = name;
            Description = description;
            Phase = phase;
            this.apply = apply;
            this.unavailableReason = unavailableReason;
            this.react = react;
            tacticsByStrategy = tactics.ToDictionary(rule => rule.Strategy);
        }

        public ModuleId Id { get; }
        public string Name { get; }
        public string Description { get; }
        public MatchPhase Phase { get; }

        public void Apply(ModuleUse use) => apply(use);

        public ModuleTactics TacticsFor(Type strategy) =>
            tacticsByStrategy.TryGetValue(strategy, out var tactics)
                ? tactics : null;

        public bool ShouldReact(ModuleReaction reaction) =>
            react?.Invoke(reaction) == true;

        public string UnavailableReason(Participant owner) =>
            unavailableReason?.Invoke(owner) ?? string.Empty;
    }
}
