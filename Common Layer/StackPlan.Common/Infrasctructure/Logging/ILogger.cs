namespace StackPlan.Common.Infrasctructure.Logging
{
    /// <summary>
    /// Defines a contract for logging operations within the StackPlan application.
    /// </summary>
    public interface ILogger
    {
        /// <summary>
        /// Logs an informational message.
        /// </summary>
        /// <param name="message">The informational message to log.</param>
        void Info(string message);

        /// <summary>
        /// Logs an error message with an optional exception.
        /// </summary>
        /// <param name="message">The error message to log.</param>
        /// <param name="ex">Optional. The exception associated with the error. Default is null.</param>
        void Error(string message, System.Exception ex = null);
    }
}
