using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Collections.Generic;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides functionality to synchronize layer summary data between source and target databases
    /// for a specified press, sales order, die number, and saw job.
    /// </summary>
    public sealed class LayerSummarySyncService : ILayerSummarySyncService
    {
        private readonly string _edwConnectionString;
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="LayerSummarySyncService"/> class.
        /// </summary>
        /// <param name="edwConnectionString">The connection string for the source (EDW) database.</param>
        /// <param name="stackPlanConnectionString">The connection string for the target (StackPlan) database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy to use for database operations.</param>
        /// <param name="logger">The logger instance for logging information and errors.</param>
        /// <exception cref="ArgumentNullException">Thrown if any constructor argument is null.</exception>
        public LayerSummarySyncService(
            string edwConnectionString,
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _edwConnectionString = edwConnectionString ?? throw new ArgumentNullException(nameof(edwConnectionString));
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Synchronizes layer summary data for a given press, sales order, die number, and saw job.
        /// Validates the request and logs the process. Skips sync if required data is missing or invalid.
        /// </summary>
        /// <param name="request">The request containing sync parameters.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="request"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if the press number is not 1 or 2.</exception>
        public void SyncPressData(LayerSummarySyncRequest request) {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (request.PressNum != 1 && request.PressNum != 2)
            {
                throw new ArgumentOutOfRangeException(nameof(request.PressNum), "Press number must be 1 or 2.");
            }

            if (string.IsNullOrWhiteSpace(request.CurrentSoNum))
            {
                _logger.Info("Skipped layer summary sync because current SONum is empty.");
                return;
            }

            if (request.CurrentDieNumber <= 0 || request.SawJobId <= 0)
            {
                _logger.Info("Skipped layer summary sync because die number or saw job ID is invalid.");
                return;
            }

            string sourceServer = request.PressNum == 1 ? "SAE01PRESS01" : "SAE01PRESS02";

            List<LayerSummaryRow> sourceRows = FetchSourceRows(
                sourceServer,
                request.SawJobId,
                request.CurrentSoNum.Trim(),
                request.CurrentDieNumber);

            if (sourceRows.Count == 0)
            {
                _logger.Info($"No layer summary rows found to sync for press {request.PressNum}.");
                return;
            }

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    foreach (LayerSummaryRow row in sourceRows)
                    {
                        _ = _sqlExecutionStrategy.ExecuteNonQuery(
                            connection,
                            transaction,
                            LayerSummarySqlScripts.UpsertLayerSummary,
                            120,
                            parameters =>
                            {
                                SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, row.SoNum, 100);
                                SqlParameterMapper.Add(parameters, "@dienumber", SqlDbType.VarChar, row.DieNumber, 50);
                                SqlParameterMapper.Add(parameters, "@id", SqlDbType.Int, row.Id);
                                SqlParameterMapper.Add(parameters, "@layer", SqlDbType.Int, row.Layer);
                                SqlParameterMapper.Add(parameters, "@basket_id", SqlDbType.Int, row.BasketId);
                                SqlParameterMapper.Add(parameters, "@total_pcs", SqlDbType.Int, row.TotalPcs);
                                SqlParameterMapper.Add(parameters, "@ln_basket", SqlDbType.Int, row.LnBasket);
                                SqlParameterMapper.Add(parameters, "@sawjob", SqlDbType.Int, request.SawJobId);
                                SqlParameterMapper.Add(parameters, "@pressnum", SqlDbType.Int, request.PressNum);
                            });
                    }
                });

            _logger.Info($"Layer summary sync completed for press {request.PressNum}. Rows processed: {sourceRows.Count}.");
        }

        /// <summary>
        /// Fetches layer summary rows from the source database for the specified parameters.
        /// </summary>
        /// <param name="sourceServer">The source server name.</param>
        /// <param name="sawJobId">The saw job ID.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="dieNumber">The die number.</param>
        /// <returns>A list of <see cref="LayerSummaryRow"/> objects representing the fetched data.</returns>
        private List<LayerSummaryRow> FetchSourceRows(
            string sourceServer,
            int sawJobId,
            string soNum,
            int dieNumber) {
            string sql = string.Format(
                LayerSummarySqlScripts.SelectGroupedLayersTemplate,
                SanitizeServerName(sourceServer));

            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _edwConnectionString,
                sql,
                180,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@sawjob", SqlDbType.Int, sawJobId);
                    SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, soNum, 100);
                    SqlParameterMapper.Add(parameters, "@dienumber", SqlDbType.Int, dieNumber);
                });

            List<LayerSummaryRow> rows = new List<LayerSummaryRow>();

            foreach (DataRow row in table.Rows)
            {
                rows.Add(new LayerSummaryRow
                {
                    SoNum = row["sonum"] == DBNull.Value ? string.Empty : Convert.ToString(row["sonum"]),
                    DieNumber = row["dienumber"] == DBNull.Value ? string.Empty : Convert.ToString(row["dienumber"]),
                    Id = row["id"] != DBNull.Value ? Convert.ToInt32(row["id"]) : 0,
                    Layer = row["layer"] != DBNull.Value ? Convert.ToInt32(row["layer"]) : 0,
                    BasketId = row["basket_id"] != DBNull.Value ? Convert.ToInt32(row["basket_id"]) : 0,
                    TotalPcs = row["total_pcs"] != DBNull.Value ? Convert.ToInt32(row["total_pcs"]) : 0,
                    LnBasket = row["Ln_basket"] != DBNull.Value ? Convert.ToInt32(row["Ln_basket"]) : 0
                });
            }

            return rows;
        }

        /// <summary>
        /// Sanitizes the server name by escaping closing brackets.
        /// </summary>
        /// <param name="serverName">The server name to sanitize.</param>
        /// <returns>The sanitized server name.</returns>
        private static string SanitizeServerName(string serverName) {
            return serverName.Replace("]", "]]");
        }
    }
}