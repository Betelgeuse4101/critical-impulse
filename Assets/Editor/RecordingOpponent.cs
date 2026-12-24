using CriticalImpulse.Domain;

internal sealed class RecordingOpponent : IOpponent
{
    public OpponentContext ResponseContext { get; private set; }
    public OpponentContext ClaimContext { get; private set; }
    public ImpulseType? ReadBeforePlaying { get; private set; }

    public ResponseChoice ChooseResponse(OpponentContext context,
        ImpulseType claim, Participant target)
    {
        ResponseContext = context;
        return ResponseChoice.Trust;
    }

    public ImpulseType ChooseClaim(OpponentContext context)
    {
        ClaimContext = context;
        return ImpulseType.Critical;
    }

    public Participant ChooseTarget(OpponentContext context) =>
        context.Other;

    public ModuleId? ChooseModule(OpponentContext context)
    {
        if (context.AvailableModules.Count == 0) return null;
        ReadBeforePlaying = context.OwnKnownCell;
        return ModuleId.Oscilloscope;
    }

    public bool ShouldReact(OpponentContext context, ModuleId reaction,
        ModuleId? incomingModule, Participant pendingTarget,
        int pendingDamage) => false;
}
