namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents a request to insert a new job into the stack plan.
    /// Contains all necessary information required to create a job entry.
    /// </summary>
    public sealed class StackPlanJobInsertRequest
    {
        /// <summary>
        /// Gets or sets the sales order number associated with the job.
        /// </summary>
        public string SoNum { get; set; }

        /// <summary>
        /// Gets or sets the die identifier used for the job.
        /// </summary>
        public string Die { get; set; }

        /// <summary>
        /// Gets or sets the quantity of items to be produced in the job.
        /// </summary>
        public int Quantity { get; set; }

        /// <summary>
        /// Gets or sets the production order number for the job.
        /// </summary>
        public int ProductionOrder { get; set; }

        /// <summary>
        /// Gets or sets the press number assigned to the job.
        /// </summary>
        public int PressNum { get; set; }
    }
}
