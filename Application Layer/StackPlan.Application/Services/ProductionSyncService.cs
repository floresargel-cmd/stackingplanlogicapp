using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Data;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    public sealed class ProductionSyncService : IProductionSyncService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public ProductionSyncService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger)
        {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void SyncEpicsProductionTestToEpicsProduction2()
        {
            DataTable sourceTable = _sqlExecutionStrategy.FillDataTable(
                _stackPlanConnectionString,
                SyncSqlScripts.SelectOpenProductionTest,
                300);

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                IsolationLevel.ReadCommitted,
                (connection, transaction) =>
                {
                    foreach (DataRow row in sourceTable.Rows)
                    {
                        string die = Convert.ToString(row["die"]);
                        string soNum = Convert.ToString(row["soNum"]);

                        int exists = _sqlExecutionStrategy.ExecuteScalar<int>(
                            connection,
                            transaction,
                            SyncSqlScripts.CheckEpicsProduction2Exists,
                            120,
                            parameters =>
                            {
                                SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, die, 50);
                                SqlParameterMapper.Add(parameters, "@soNum", SqlDbType.VarChar, soNum, 100);
                            });

                        _ = exists == 0
                            ? _sqlExecutionStrategy.ExecuteNonQuery(
                                connection,
                                transaction,
                                SyncSqlScripts.InsertEpicsProduction2,
                                120,
                                parameters => AddProductionParameters(parameters, row))
                            : _sqlExecutionStrategy.ExecuteNonQuery(
                                connection,
                                transaction,
                                SyncSqlScripts.UpdateEpicsProduction2,
                                120,
                                parameters => AddProductionParameters(parameters, row));
                    }

                    _ = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        SyncSqlScripts.UpdateAdminNeedsUpdate,
                        60,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@login", SqlDbType.VarChar, "admin", 50);
                        });
                });

            _logger.Info("epicsProduction_Test synced to epicsProduction2 successfully.");
        }

        private static void AddProductionParameters(SqlParameterCollection parameters, DataRow row)
        {
            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, SqlParameterMapper.DbValue(row, "pressNum"));
            SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, SqlParameterMapper.DbValue(row, "die"), 50);
            SqlParameterMapper.Add(parameters, "@productionOrder", SqlDbType.Int, SqlParameterMapper.DbValue(row, "productionOrder"));
            SqlParameterMapper.Add(parameters, "@status", SqlDbType.Int, SqlParameterMapper.DbValue(row, "status"));
            SqlParameterMapper.Add(parameters, "@totalQuantity", SqlDbType.Decimal, SqlParameterMapper.DbValue(row, "totalQuantity"));
            SqlParameterMapper.Add(parameters, "@quantityInBaskets", SqlDbType.Decimal, SqlParameterMapper.DbValue(row, "quantityInBaskets"));
            SqlParameterMapper.Add(parameters, "@temper", SqlDbType.VarChar, SqlParameterMapper.DbValue(row, "temper"), 20);
            SqlParameterMapper.Add(parameters, "@length", SqlDbType.Decimal, SqlParameterMapper.DbValue(row, "length"));
            SqlParameterMapper.Add(parameters, "@linearDencity", SqlDbType.Decimal, SqlParameterMapper.DbValue(row, "linearDencity"));
            SqlParameterMapper.Add(parameters, "@profileSpacing", SqlDbType.Decimal, SqlParameterMapper.DbValue(row, "profileSpacing"));
            SqlParameterMapper.Add(parameters, "@doubleLength", SqlDbType.Bit, SqlParameterMapper.DbValue(row, "doubleLength"));
            SqlParameterMapper.Add(parameters, "@inComb", SqlDbType.Bit, SqlParameterMapper.DbValue(row, "inComb"));
            SqlParameterMapper.Add(parameters, "@onNextBasket", SqlDbType.Bit, SqlParameterMapper.DbValue(row, "onNextBasket"));
            SqlParameterMapper.Add(parameters, "@onNextLayer", SqlDbType.Bit, SqlParameterMapper.DbValue(row, "onNextLayer"));
            SqlParameterMapper.Add(parameters, "@scheduleDate", SqlDbType.DateTime, SqlParameterMapper.DbValue(row, "scheduleDate"));
            SqlParameterMapper.Add(parameters, "@scheduleShift", SqlDbType.VarChar, SqlParameterMapper.DbValue(row, "scheduleShift"), 20);
            SqlParameterMapper.Add(parameters, "@soNum", SqlDbType.VarChar, SqlParameterMapper.DbValue(row, "soNum"), 100);
            SqlParameterMapper.Add(parameters, "@isVirtual", SqlDbType.Bit, SqlParameterMapper.DbValue(row, "isVirtual"));
            SqlParameterMapper.Add(parameters, "@billetsNo", SqlDbType.Int, SqlParameterMapper.DbValue(row, "billetsNo"));
            SqlParameterMapper.Add(parameters, "@billetLength", SqlDbType.Decimal, SqlParameterMapper.DbValue(row, "billetLength"));
            SqlParameterMapper.Add(parameters, "@billetButtLength", SqlDbType.Decimal, SqlParameterMapper.DbValue(row, "billetButtLength"));
            SqlParameterMapper.Add(parameters, "@scrapFrontLength", SqlDbType.Decimal, SqlParameterMapper.DbValue(row, "scrapFrontLength"));
            SqlParameterMapper.Add(parameters, "@scrapRearLength", SqlDbType.Decimal, SqlParameterMapper.DbValue(row, "scrapRearLength"));
            SqlParameterMapper.Add(parameters, "@runOutLength", SqlDbType.Decimal, SqlParameterMapper.DbValue(row, "runOutLength"));
            SqlParameterMapper.Add(parameters, "@dieMultiplicity", SqlDbType.Int, SqlParameterMapper.DbValue(row, "dieMultiplicity"));
            SqlParameterMapper.Add(parameters, "@baskets", SqlDbType.Int, SqlParameterMapper.DbValue(row, "baskets"));
        }
    }
}
