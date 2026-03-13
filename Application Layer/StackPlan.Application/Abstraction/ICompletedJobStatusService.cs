namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a service contract for managing the status of completed jobs.
    /// Provides functionality to synchronize and mark jobs that have been completed for the current day.
    /// </summary>
    public interface ICompletedJobStatusService
    {
        /// <summary>
        /// Marks completed jobs for the current day by synchronizing data from a source database to a target database.
        /// </summary>
        /// <remarks>
        /// This method retrieves jobs that have been completed today from the source database and updates 
        /// the target database accordingly. The operation is performed within a transactional context to 
        /// ensure data consistency and uses bulk operations for efficient data transfer.
        /// If no completed jobs are found for today, the operation logs the information and exits early.
        /// </remarks>
        void MarkCompletedJobsForToday();
    }
}
