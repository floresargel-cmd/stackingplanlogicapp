namespace StackPlan.Application.Models
{
    /// <summary>
    /// Represents the result of an attempt to insert a current job in the system.
    /// </summary>
    /// <remarks>
    /// Used to indicate whether the insertion was successful and to provide the new current position if applicable.
    /// </remarks>
    public sealed class InsertCurrentJobResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the job was successfully inserted.
        /// </summary>
        public bool Inserted { get; set; }

        /// <summary>
        /// Gets or sets the new current position after the insertion operation.
        /// </summary>
        public int NewCurrentPosition { get; set; }
    }
}
