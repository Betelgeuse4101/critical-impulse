namespace CriticalImpulse.Domain
{
    public interface IOpponent
    {
        ResponseChoice ChooseResponse(OpponentContext context,
            ImpulseType claim, Participant target);

        ImpulseType ChooseClaim(OpponentContext context);
        Participant ChooseTarget(OpponentContext context);
        ModuleId? ChooseModule(OpponentContext context);

        bool ShouldReact(OpponentContext context, ModuleId reaction,
            ModuleId? incomingModule, Participant pendingTarget,
            int pendingDamage);
    }
}
