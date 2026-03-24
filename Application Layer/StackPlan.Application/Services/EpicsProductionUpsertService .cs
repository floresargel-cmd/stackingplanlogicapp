using StackPlan.Application.Abstraction;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    public sealed class EpicsProductionUpsertService : IEpicsProductionUpsertService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public EpicsProductionUpsertService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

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
