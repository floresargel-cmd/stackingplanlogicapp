namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a service contract for retrieving work order lookup information
    /// from a press server system.
    /// </summary>
    public interface IWorkOrderLookupService
    {
        /// <summary>
        /// Retrieves the die number prefix associated with a specific job number
        /// from the specified press server.
        /// </summary>
        /// <param name="jobNumber">The job number to look up.</param>
        /// <param name="pressServer">The press server to query for the information.</param>
        /// <returns>The die number prefix as a string.</returns>
        string GetDieNumberPrefix(string jobNumber, string pressServer);

        /// <summary>
        /// Retrieves the PCS (Piece) number associated with a specific job number
        /// from the specified press server.
        /// </summary>
        /// <param name="jobNumber">The job number to look up.</param>
        /// <param name="pressServer">The press server to query for the information.</param>
        /// <returns>The PCS number as a string.</returns>
        string GetPcsNum(string jobNumber, string pressServer);

        /// <summary>
        /// Retrieves the temper name associated with a specific job number
        /// from the specified press server.
        /// </summary>
        /// <param name="jobNumber">The job number to look up.</param>
        /// <param name="pressServer">The press server to query for the information.</param>
        /// <returns>The temper name as a string.</returns>
        string GetTemperName(string jobNumber, string pressServer);
    }
}
