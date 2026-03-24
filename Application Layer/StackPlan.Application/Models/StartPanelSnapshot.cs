namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a snapshot of the start panel state, capturing both current and previous
    /// job, die, and quantity information for two separate production lines or panels.
    /// </summary>
    /// <remarks>
    /// This model is used to track and compare the current and previous states of jobs,
    /// dies, and quantities for two distinct entities (e.g., lines or panels) within the
    /// stacking plan application. It is useful for monitoring changes and transitions
    /// between production runs.
    /// </remarks>
    public sealed class StartPanelSnapshot
    {
        /// <summary>
        /// Gets or sets the identifier of the current job for the first panel.
        /// </summary>
        public string CurrentJob1 { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the previous job for the first panel.
        /// </summary>
        public string PreviousJob1 { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the current job for the second panel.
        /// </summary>
        public string CurrentJob2 { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the previous job for the second panel.
        /// </summary>
        public string PreviousJob2 { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the current die for the first panel.
        /// </summary>
        public string CurrentDie1 { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the previous die for the first panel.
        /// </summary>
        public string PreviousDie1 { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the current die for the second panel.
        /// </summary>
        public string CurrentDie2 { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the previous die for the second panel.
        /// </summary>
        public string PreviousDie2 { get; set; }

        /// <summary>
        /// Gets or sets the current quantity for the first panel.
        /// </summary>
        public string CurrentQty1 { get; set; }

        /// <summary>
        /// Gets or sets the previous quantity for the first panel.
        /// </summary>
        public string PreviousQty1 { get; set; }

        /// <summary>
        /// Gets or sets the current quantity for the second panel.
        /// </summary>
        public string CurrentQty2 { get; set; }

        /// <summary>
        /// Gets or sets the previous quantity for the second panel.
        /// </summary>
        public string PreviousQty2 { get; set; }
    }
}
