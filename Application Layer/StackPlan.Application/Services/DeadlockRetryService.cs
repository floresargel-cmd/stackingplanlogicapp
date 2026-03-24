using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Common.Infrasctructure.Utilities;
using System;
using System.Data.SqlClient;
using System.Threading;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides functionality to execute actions or functions with automatic retry logic for SQL deadlock exceptions.
    /// </summary>
    /// <remarks>
    /// This service is intended to wrap database operations that may encounter SQL deadlocks,
    /// automatically retrying the operation up to a specified number of times before propagating the exception.
    /// </remarks>
    public sealed class DeadlockRetryService : IDeadlockRetry
    {
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="DeadlockRetryService"/> class.
        /// </summary>
        /// <param name="logger">The logger used to record retry attempts and errors.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="logger"/> is null.</exception>
        public DeadlockRetryService(ILogger logger) {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Executes the specified action with retry logic for SQL deadlock exceptions.
        /// </summary>
        /// <param name="action">The action to execute.</param>
        /// <param name="maxRetries">The maximum number of retry attempts. Defaults to 3.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="action"/> is null.</exception>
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
        /// Executes the specified function with retry logic for SQL deadlock exceptions and returns its result.
        /// </summary>
        /// <typeparam name="T">The return type of the function.</typeparam>
        /// <param name="action">The function to execute.</param>
        /// <param name="maxRetries">The maximum number of retry attempts. Defaults to 3.</param>
        /// <returns>The result of the function if successful.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="action"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="maxRetries"/> is less than 1.</exception>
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
        /// Determines whether the specified <see cref="SqlException"/> is considered retriable (i.e., a deadlock victim).
        /// </summary>
        /// <param name="ex">The SQL exception to evaluate.</param>
        /// <returns><c>true</c> if the exception is a deadlock victim; otherwise, <c>false</c>.</returns>
        private static bool IsRetriable(SqlException ex) {
            return ex.Number == SqlServerErrorNumbers.DeadlockVictim;
        }
    }
}
