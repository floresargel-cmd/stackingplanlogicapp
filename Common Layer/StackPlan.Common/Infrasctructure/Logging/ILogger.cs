namespace StackPlan.Common.Infrasctructure.Logging
{
    /// <summary>
    /// Defines a contract for logging messages at different severity levels.
    /// </summary>
    /// <remarks>
    /// Implementations of this interface provide the underlying logging mechanism
    /// (e.g., file-based logging via <see cref="FileLogger"/>).
    /// </remarks>
    public interface ILogger
    {
        /// <summary>
        /// Logs an informational message.
        /// </summary>
        /// <param name="message">The informational message to log.</param>
        /// <param name="needToLog"></param>
        void Info(string message, bool needToLog = false);

        /// <summary>
        /// Logs an error message, optionally including exception details.
        /// </summary>
        /// <param name="message">The error message to log.</param>
        /// <param name="ex">An optional <see cref="System.Exception"/> whose details will be appended to the log entry.</param>
        void Error(string message, System.Exception ex = null);

        /// <summary>
        /// Logs a warning message.
        /// </summary>
        /// <param name="message">The warning message to log.</param>
        void Warn(string message);
    }
}
