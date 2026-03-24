namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a service for handling the status of completed jobs.
    /// </summary>
    public interface ICompletedJobStatusService
    {
        /// <summary>
        /// Marks all jobs scheduled for today as completed.
        /// This method should be called to update the status of jobs that have been finished on the current day.
        /// </summary>
        void MarkCompletedJobsForToday();
    }
}
