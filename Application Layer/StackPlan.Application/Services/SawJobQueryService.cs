using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Logging;
using StackPlan.Infrasctructure.Utilities;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides query services for retrieving saw job data from linked press servers.
    /// This service validates linked server connections and executes SQL queries to fetch saw job information.
    /// </summary>
    public sealed class SawJobQueryService : ISawJobQueryService
    {
        private readonly string _edwConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="SawJobQueryService"/> class.
        /// </summary>
        /// <param name="edwConnectionString">The Enterprise Data Warehouse (EDW) connection string used to connect to the database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for executing database operations.</param>
        /// <param name="logger">The logger instance for recording operational information and errors.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="edwConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, or <paramref name="logger"/> is null.
        /// </exception>
        public SawJobQueryService(
            string edwConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger)
        {
            _edwConnectionString = edwConnectionString ?? throw new ArgumentNullException(nameof(edwConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Retrieves saw job data from the SAE01PRESS01 linked server.
        /// </summary>
        /// <returns>A <see cref="DataTable"/> containing the saw job records from the SAE01PRESS01 server.</returns>
        /// <remarks>
        /// This method validates the linked server connection before executing the query.
        /// The query timeout is set to 120 seconds.
        /// </remarks>
        public DataTable GetSawJobsFromPress01()
        {
            ValidateLinkedServer("SAE01PRESS01");

            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _edwConnectionString,
                SawJobSqlScripts.SelectSawJobsFromPress01,
                120);

            _logger.Info("Loaded saw jobs from SAE01PRESS01.");

            return table;
        }

        /// <summary>
        /// Retrieves saw job data from the SAE01PRESS02 linked server.
        /// </summary>
        /// <returns>A <see cref="DataTable"/> containing the saw job records from the SAE01PRESS02 server.</returns>
        /// <remarks>
        /// This method validates the linked server connection before executing the query.
        /// The query timeout is set to 120 seconds.
        /// </remarks>
        public DataTable GetSawJobsFromPress02()
        {
            ValidateLinkedServer("SAE01PRESS02");

            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _edwConnectionString,
                SawJobSqlScripts.SelectSawJobsFromPress02,
                120);

            _logger.Info("Loaded saw jobs from SAE01PRESS02.");

            return table;
        }

        /// <summary>
        /// Validates that the specified linked server exists and is accessible.
        /// </summary>
        /// <param name="serverName">The name of the linked server to validate.</param>
        /// <remarks>
        /// Opens a connection to the database and uses the <see cref="LinkedServerValidator"/> 
        /// to ensure the linked server exists. The connection is properly disposed after validation.
        /// </remarks>
        private void ValidateLinkedServer(string serverName)
        {
            using (SqlConnection conn = new SqlConnection(_edwConnectionString))
            {
                conn.Open();

                LinkedServerValidator.EnsureLinkedServerExists(
                    conn,
                    null,
                    serverName);
            }
        }
    }
}
