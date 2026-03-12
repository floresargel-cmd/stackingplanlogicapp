using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Common.Infrasctructure.Utilities;
using System;
using System.Data.SqlClient;
using System.Threading;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides retry logic for database operations that encounter SQL deadlock exceptions.
    /// Implements exponential backoff strategy with configurable maximum retry attempts.
    /// </summary>
    public sealed class DeadlockRetryService : IDeadlockRetry
    {
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="DeadlockRetryService"/> class.
        /// </summary>
        /// <param name="logger">The logger instance used to record retry attempts and errors.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="logger"/> is null.</exception>
        public DeadlockRetryService(ILogger logger) {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Executes an action with automatic retry logic for SQL deadlock exceptions.
        /// </summary>
        /// <param name="action">The action to execute.</param>
        /// <param name="maxRetries">The maximum number of retry attempts. Default is 3.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is null.</exception>
        /// <exception cref="SqlException">Thrown when a non-retriable SQL exception occurs or max retries are exhausted.</exception>
        /// <remarks>
        /// Uses exponential backoff delay between retries: attempt * 1000ms, capped at 5000ms.
        /// </remarks>
        public void Execute(Action action, int maxRetries = 3) {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            _ = Execute<object>(() =>
            {
                action();
                return null;
            }, maxRetries);
        }

        /// <summary>
        /// Executes a function with automatic retry logic for SQL deadlock exceptions.
        /// </summary>
        /// <typeparam name="T">The type of value returned by the function.</typeparam>
        /// <param name="action">The function to execute.</param>
        /// <param name="maxRetries">The maximum number of retry attempts. Default is 3.</param>
        /// <returns>The result of the executed function.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxRetries"/> is less than 1.</exception>
        /// <exception cref="SqlException">Thrown when a non-retriable SQL exception occurs or max retries are exhausted.</exception>
        /// <remarks>
        /// Uses exponential backoff delay between retries: attempt * 1000ms, capped at 5000ms.
        /// Only SQL deadlock exceptions (error 1205) are retried.
        /// </remarks>
        public T Execute<T>(Func<T> action, int maxRetries = 3) {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            if (maxRetries < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRetries));
            }

            int attempt = 0;

            while (true)
            {
                try
                {
                    attempt++;
                    return action();
                }
                catch (SqlException ex) when (IsRetriable(ex) && attempt < maxRetries)
                {
                    int delayMilliseconds = Math.Min(1000 * attempt, 5000);
                    _logger.Error($"Retriable SQL error detected. Retry attempt {attempt} after {delayMilliseconds} ms.", ex);
                    Thread.Sleep(delayMilliseconds);
                }
            }
        }

        /// <summary>
        /// Determines whether the specified SQL exception should trigger a retry attempt.
        /// </summary>
        /// <param name="ex">The SQL exception to evaluate.</param>
        /// <returns><c>true</c> if the exception is a deadlock victim error; otherwise, <c>false</c>.</returns>
        private static bool IsRetriable(SqlException ex) {
            return ex.Number == SqlServerErrorNumbers.DeadlockVictim;
        }
    }
}
