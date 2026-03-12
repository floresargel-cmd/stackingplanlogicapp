using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides functionality for upserting EPICS production data from grid row input.
    /// Executes database operations within transactions and logs the results.
    /// </summary>
    public sealed class EpicsProductionUpsertService : IEpicsProductionUpsertService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="EpicsProductionUpsertService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and transactions.</param>
        /// <param name="logger">The logger for recording operation information.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stackPlanConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, 
        /// or <paramref name="logger"/> is null.
        /// </exception>
        public EpicsProductionUpsertService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Upserts EPICS production data from a grid row by executing a stored procedure within a transaction.
        /// Combines sales order components into a formatted string and logs the operation results.
        /// </summary>
        /// <param name="pressNum">The press number.</param>
        /// <param name="dieNum">The die number.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="soItemNum">The sales order item number.</param>
        /// <param name="lot">The lot identifier.</param>
        /// <param name="pcsNum">The number of pieces.</param>
        /// <param name="temper">The temper specification.</param>
        /// <returns>
        /// A <see cref="DataTable"/> containing the results returned by the stored procedure, 
        /// including production order details.
        /// </returns>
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
                  });
        }

        /// <summary>
        /// Logs the rows returned from the upsert operation. 
        /// Extracts and logs production details including press number, die number, sales order number, and production order.
        /// </summary>
        /// <param name="result">The <see cref="DataTable"/> containing the result set from the stored procedure.</param>
        /// <param name="pressNum">The press number used in the operation.</param>
        /// <param name="dieNum">The die number used in the operation.</param>
        /// <param name="newSoNum">The formatted sales order number used in the operation.</param>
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
