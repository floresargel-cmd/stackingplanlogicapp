namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines methods for retrieving work order-related lookup information.
    /// </summary>
    public interface IWorkOrderLookupService
    {
        /// <summary>
        /// Retrieves the die number prefix associated with a specific job number and press server.
        /// </summary>
        /// <param name="jobNumber">The job number for which to obtain the die number prefix.</param>
        /// <param name="pressServer">The press server associated with the job.</param>
        /// <returns>
        /// A <see cref="string"/> representing the die number prefix for the specified job and press server.
        /// </returns>
        string GetDieNumberPrefix(string jobNumber, string pressServer);

        /// <summary>
        /// Retrieves the PCS (pieces) number associated with a specific job number and press server.
        /// </summary>
        /// <param name="jobNumber">The job number for which to obtain the PCS number.</param>
        /// <param name="pressServer">The press server associated with the job.</param>
        /// <returns>
        /// A <see cref="string"/> representing the PCS number for the specified job and press server.
        /// </returns>
        string GetPcsNum(string jobNumber, string pressServer);
    }
}
