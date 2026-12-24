namespace CriticalImpulse.Domain
{
    public sealed class StepFeedback
    {
        internal StepFeedback(string moduleEventMessage, bool moduleUsed,
            bool measurementUsed, TurnResolution resolution)
        {
            ModuleEventMessage = moduleEventMessage;
            ModuleUsed = moduleUsed;
            MeasurementUsed = measurementUsed;
            Resolution = resolution;
        }

        public string ModuleEventMessage { get; }
        public bool ModuleUsed { get; }
        public bool MeasurementUsed { get; }
        public TurnResolution Resolution { get; }
    }
}
