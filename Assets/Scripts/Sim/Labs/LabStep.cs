namespace SELab.Sim.Labs
{
    /// <summary>
    /// Single objective step inside a structured EE Lab scenario.
    /// </summary>
    public sealed class LabStep
    {
        public string StepId { get; }
        public string Title { get; }
        public string Hint { get; }
        public string FocusDeviceId { get; }
        public bool IsCompleted { get; internal set; }

        public LabStep(string stepId, string title, string hint, string focusDeviceId)
        {
            StepId = stepId ?? string.Empty;
            Title = title ?? string.Empty;
            Hint = hint ?? string.Empty;
            FocusDeviceId = focusDeviceId ?? string.Empty;
            IsCompleted = false;
        }
    }
}
