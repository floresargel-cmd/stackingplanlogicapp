namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a snapshot of the start panel state capturing current and previous values
    /// for two jobs, including job numbers, die information, and production quantities.
    /// </summary>
    public sealed class StartPanelSnapshot
    {
        /// <summary>
        /// Gets or sets the current job number for Job 1.
        /// </summary>
        public string CurrentJob1 { get; set; }

        /// <summary>
        /// Gets or sets the previous job number for Job 1.
        /// </summary>
        public string PreviousJob1 { get; set; }

        /// <summary>
        /// Gets or sets the current job number for Job 2.
        /// </summary>
        public string CurrentJob2 { get; set; }

        /// <summary>
        /// Gets or sets the previous job number for Job 2.
        /// </summary>
        public string PreviousJob2 { get; set; }

        /// <summary>
        /// Gets or sets the current die identifier for Job 1.
        /// </summary>
        public string CurrentDie1 { get; set; }

        /// <summary>
        /// Gets or sets the previous die identifier for Job 1.
        /// </summary>
        public string PreviousDie1 { get; set; }

        /// <summary>
        /// Gets or sets the current die identifier for Job 2.
        /// </summary>
        public string CurrentDie2 { get; set; }

        /// <summary>
        /// Gets or sets the previous die identifier for Job 2.
        /// </summary>
        public string PreviousDie2 { get; set; }

        /// <summary>
        /// Gets or sets the current production quantity for Job 1.
        /// </summary>
        public string CurrentQty1 { get; set; }

        /// <summary>
        /// Gets or sets the previous production quantity for Job 1.
        /// </summary>
        public string PreviousQty1 { get; set; }

        /// <summary>
        /// Gets or sets the current production quantity for Job 2.
        /// </summary>
        public string CurrentQty2 { get; set; }

        /// <summary>
        /// Gets or sets the previous production quantity for Job 2.
        /// </summary>
        public string PreviousQty2 { get; set; }
    }
}
