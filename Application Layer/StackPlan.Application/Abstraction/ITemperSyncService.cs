using StackPlan.Application.Models;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Service contract for synchronizing and updating temper information for the current job
    /// running on a press.
    /// Implementations locate the active job using details provided in <see cref="CurrentJobTemperUpdateRequest"/>
    /// and return the result of the update as <see cref="CurrentJobTemperUpdateResult"/>.
    /// </summary>
    public interface ITemperSyncService
    {
        /// <summary>
        /// Updates the temper for the currently running job on a press.
        /// </summary>
        /// <param name="request">
        /// A <see cref="CurrentJobTemperUpdateRequest"/> containing identifying information
        /// (press server name, press number, sales order number and die) required to locate
        /// the current job and determine the appropriate temper to apply.
        /// </param>
        /// <returns>
        /// A <see cref="CurrentJobTemperUpdateResult"/> that contains the resolved temper name
        /// and a boolean flag indicating whether the temper was updated.
        /// </returns>
        /// <remarks>
        /// - Implementations should validate <paramref name="request"/> and throw
        ///   <see cref="System.ArgumentNullException"/> if it is null.
        /// - Implementations are responsible for locating the active job and applying the temper update.
        /// - Set <see cref="CurrentJobTemperUpdateResult.WasUpdated"/> to true when an update was performed,
        ///   otherwise false.
        /// - Errors such as I/O or database failures should be surfaced via exceptions according to
        ///   the application's error-handling policy.
        /// - Thread-safety and transactional behavior are implementation-specific and should be documented
        ///   on concrete implementations.
        /// </remarks>
        CurrentJobTemperUpdateResult UpdateTemperForCurrentJob(CurrentJobTemperUpdateRequest request);
    }
}
