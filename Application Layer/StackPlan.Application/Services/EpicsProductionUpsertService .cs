using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Data;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;
using DataIsolationLevel = System.Data.IsolationLevel;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Service responsible for upserting EPICS production data from grid row inputs.
    /// Executes stored procedures within transactions and logs operation results.
    /// </summary>
    public sealed class EpicsProductionUpsertService : IEpicsProductionUpsertService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="EpicsProductionUpsertService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The database connection string for StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and transactions.</param>
        /// <param name="logger">The logger instance for recording operation information.</param>
        /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
        public EpicsProductionUpsertService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Upserts EPICS production data from grid row values by executing a stored procedure within a transaction.
        /// Combines SO number, SO item number, and lot into a composite key for the operation.
        /// </summary>
        /// <param name="pressNum">The press number.</param>
        /// <param name="dieNum">The die number.</param>
        /// <param name="soNum">The sales order (SO) number.</param>
        /// <param name="soItemNum">The sales order item number.</param>
        /// <param name="lot">The lot identifier.</param>
        /// <param name="pcsNum">The pieces count.</param>
        /// <param name="temper">The temper specification.</param>
        /// <returns>A <see cref="DataTable"/> containing the results of the upsert operation, including production order details.</returns>
        public DataTable UpsertFromGridRow(
            int pressNum,
            int dieNum,
            string soNum,
            string soItemNum,
            string lot,
            int pcsNum,
            string temper) {
            string newSoNum = $"{soNum}-{soItemNum}-{lot}";

            return _sqlExecutionStrategy.ExecuteInTransaction(
                  _stackPlanConnectionString,
                  (connection, transaction) =>
                  {
                      DataTable result = _sqlExecutionStrategy.ExecuteDataTable(
                          connection,
                          transaction,
                          EpicsProductionSqlScripts.UpsertEpicsProductionStoredProcedure,
                          120,
                          parameters =>
                          {
                              SqlParameterMapper.Add(parameters, "@pressnum", SqlDbType.Int, pressNum);
                              SqlParameterMapper.Add(parameters, "@die_num", SqlDbType.Int, dieNum);
                              SqlParameterMapper.Add(parameters, "@newSOnum", SqlDbType.VarChar,
                                  string.IsNullOrWhiteSpace(newSoNum) ? (object)DBNull.Value : newSoNum,
                                  100);

                              SqlParameterMapper.Add(parameters, "@pcs_num", SqlDbType.Int, pcsNum);

                              SqlParameterMapper.Add(parameters, "@temper", SqlDbType.VarChar,
                                  string.IsNullOrWhiteSpace(temper) ? (object)DBNull.Value : temper,
                                  50);
                          },
                          CommandType.StoredProcedure);

                      LogReturnedRows(result, pressNum, dieNum, newSoNum);

                      return result;
                  },
                    DataIsolationLevel.ReadCommitted);
        }

        /// <summary>
        /// Logs the rows returned from the upsert operation.
        /// If no rows are returned, logs an informational message.
        /// For each returned row, extracts and logs press number, die, SO number, and production order.
        /// </summary>
        /// <param name="result">The <see cref="DataTable"/> containing the results from the stored procedure.</param>
        /// <param name="pressNum">The press number used in the operation.</param>
        /// <param name="dieNum">The die number used in the operation.</param>
        /// <param name="newSoNum">The composite SO number used in the operation.</param>
        private void LogReturnedRows(DataTable result, int pressNum, int dieNum, string newSoNum) {
            if (result == null || result.Rows.Count == 0)
            {
                _logger.Info($"UpsertEpicsProduction completed. No rows returned. Press={pressNum}, Die={dieNum}, SONum={newSoNum}");
                return;
            }

            foreach (DataRow row in result.Rows)
            {
                int returnedPressNum = row.Table.Columns.Contains("pressnum") && row["pressnum"] != DBNull.Value
                    ? Convert.ToInt32(row["pressnum"])
                    : 0;

                int returnedDie = row.Table.Columns.Contains("die") && row["die"] != DBNull.Value
                    ? Convert.ToInt32(row["die"])
                    : 0;

                string returnedSoNum = row.Table.Columns.Contains("sonum") && row["sonum"] != DBNull.Value
                    ? Convert.ToString(row["sonum"])
                    : string.Empty;

                int productionOrder = row.Table.Columns.Contains("productionorder") && row["productionorder"] != DBNull.Value
                    ? Convert.ToInt32(row["productionorder"])
                    : 0;

                _logger.Info(
                    $"UpsertEpicsProduction returned PressNum={returnedPressNum}, Die={returnedDie}, SONum={returnedSoNum}, ProductionOrder={productionOrder}");
            }
        }
    }
}
