using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Data;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Service responsible for synchronizing production data between epicsProduction_Test and epicsProduction2 tables.
    /// This service handles the transfer of open production records and maintains data consistency through transactional operations.
    /// </summary>
    public sealed class ProductionSyncService : IProductionSyncService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProductionSyncService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string to the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">The strategy for executing SQL commands and transactions.</param>
        /// <param name="logger">The logger for recording operational information and errors.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stackPlanConnectionString"/>, <paramref name="sqlExecutionStrategy"/>, 
        /// or <paramref name="logger"/> is null.
        /// </exception>
        public ProductionSyncService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Synchronizes open production records from epicsProduction_Test to epicsProduction2 table.
        /// This method performs an upsert operation (insert or update) based on the existence of records identified by die and soNum.
        /// All operations are performed within a single database transaction with ReadCommitted isolation level.
        /// After synchronization, updates the admin needs update flag.
        /// </summary>
        /// <remarks>
        /// The synchronization process:
        /// 1. Retrieves all open production records from epicsProduction_Test
        /// 2. For each record, checks if it exists in epicsProduction2 (by die and soNum)
        /// 3. Inserts new records or updates existing ones with all production parameters
        /// 4. Sets the admin needs update flag for administrative notifications
        /// 5. Logs successful completion
        /// </remarks>
        public void SyncEpicsProductionTestToEpicsProduction2() {
            DataTable sourceTable = _sqlExecutionStrategy.FillDataTable(
                _stackPlanConnectionString,
                SyncSqlScripts.SelectOpenProductionTest,
                300);

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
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
                }, IsolationLevel.ReadCommitted);

            _logger.Info("epicsProduction_Test synced to epicsProduction2 successfully.");
        }

        /// <summary>
        /// Adds all production-related parameters from a DataRow to a SQL parameter collection.
        /// This method maps all production fields including press information, die specifications, 
        /// scheduling details, and billet measurements to SQL parameters.
        /// </summary>
        /// <param name="parameters">The SQL parameter collection to add parameters to.</param>
        /// <param name="row">The DataRow containing the production data to be mapped.</param>
        /// <remarks>
        /// Parameters added include:
        /// - Press and die information (pressNum, die, productionOrder, status)
        /// - Quantity and measurement data (totalQuantity, quantityInBaskets, length, linearDencity, profileSpacing)
        /// - Material properties (temper, doubleLength)
        /// - Stacking configuration (inComb, onNextBasket, onNextLayer)
        /// - Scheduling information (scheduleDate, scheduleShift, soNum, isVirtual)
        /// - Billet specifications (billetsNo, billetLength, billetButtLength, scrapFrontLength, scrapRearLength, runOutLength)
        /// - Die configuration (dieMultiplicity, baskets)
        /// </remarks>
        private static void AddProductionParameters(SqlParameterCollection parameters, DataRow row) {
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
