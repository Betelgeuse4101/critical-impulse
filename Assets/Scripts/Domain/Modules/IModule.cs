namespace CriticalImpulse.Domain
{
    public interface IModule
    {
        ModuleId Id { get; }
        string Name { get; }
        string Description { get; }
        MatchPhase Phase { get; }
        void Apply(ModuleUse use);
    }
}
