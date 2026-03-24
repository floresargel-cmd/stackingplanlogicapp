using System;

namespace StackPlan.Common.Infrasctructure.Logging
{
    /// <summary>
    /// Defines a contract for logging operations within the application.
    /// Implementations of this interface provide methods to log informational,
    /// warning, and error messages, optionally including exception details.
    /// </summary>
    public interface ILogger
    {
        /// <summary>
        /// Logs an informational message.
        /// </summary>
        /// <param name="message">The informational message to log.</param>
        /// <param name="needToLog">
        /// Optional. Indicates whether the message should be logged.
        /// Default is <c>false</c>.
        /// </param>
        void Info(string message, bool needToLog = false);

        /// <summary>
        /// Logs an error message, optionally including exception details.
        /// </summary>
        /// <param name="message">The error message to log.</param>
        /// <param name="ex">
        /// Optional. The exception associated with the error, if any.
        /// Default is <c>null</c>.
        /// </param>
        void Error(string message, Exception ex = null);

        /// <summary>
        /// Logs a warning message, optionally including exception details.
        /// </summary>
        /// <param name="message">The warning message to log.</param>
        /// <param name="ex">
        /// Optional. The exception associated with the warning, if any.
        /// Default is <c>null</c>.
        /// </param>
        void Warn(string message, Exception ex = null);
    }
}
