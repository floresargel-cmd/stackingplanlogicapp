using StackPlan.Application.Abstraction;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;
using System.Data.SqlClient;


namespace StackPlan.Application.Services
{
    public sealed class EpicsProductionSyncService : IEpicsProductionSyncService
    {
        private readonly string _sourceConnectionString;
        private readonly string _targetConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public EpicsProductionSyncService(
            string sourceConnectionString,
            string targetConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            if (string.IsNullOrWhiteSpace(sourceConnectionString))
            {
                throw new ArgumentException("Source connection string is required.", nameof(sourceConnectionString));
            }

            if (string.IsNullOrWhiteSpace(targetConnectionString))
            {
                throw new ArgumentException("Target connection string is required.", nameof(targetConnectionString));
            }

            _sourceConnectionString = sourceConnectionString;
            _targetConnectionString = targetConnectionString;
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void SyncIncompleteProductionRows() {
            _logger.Info("Loading incomplete production rows from source database.");

            DataTable sourceTable = _sqlExecutionStrategy.FillDataTable(
                _sourceConnectionString,
                EpicsProductionSyncSqlScripts.SelectIncompleteSourceRows,
                180);

            if (sourceTable.Rows.Count == 0)
            {
                _logger.Info("No incomplete source rows found.");
                return;
            }

            _logger.Info("Loaded " + sourceTable.Rows.Count + " incomplete source rows. Starting target sync.");

            DataTable bulkTable = BuildBulkTable(sourceTable);

            _sqlExecutionStrategy.ExecuteInTransaction(
                _targetConnectionString,
                (connection, transaction) =>
                {
                    _ = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        EpicsProductionSyncSqlScripts.CreateTempEpicsProductionTable,
                        120);

                    BulkCopySourceRows(connection, transaction, bulkTable);

                    int updatedRows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        EpicsProductionSyncSqlScripts.UpdateExistingTargetRows,
                        180);

                    int insertedRows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        EpicsProductionSyncSqlScripts.InsertMissingTargetRows,
                        180);

                    _ = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        EpicsProductionSyncSqlScripts.MarkAdminNeedsUpdate,
                        60);

                    _logger.Info(
                        "Epics production sync finished. Updated rows: " +
                        updatedRows +
                        ", Inserted rows: " +
                        insertedRows +
                        ".");
                });
        }

        private static DataTable BuildBulkTable(DataTable sourceTable) {
            DataTable table = new DataTable();

            _ = table.Columns.Add("pressNum", typeof(int));
            _ = table.Columns.Add("die", typeof(string));
            _ = table.Columns.Add("productionOrder", typeof(int));
            _ = table.Columns.Add("status", typeof(int));
            _ = table.Columns.Add("totalQuantity", typeof(int));
            _ = table.Columns.Add("quantityInBaskets", typeof(int));
            _ = table.Columns.Add("temper", typeof(string));
            _ = table.Columns.Add("length", typeof(double));
            _ = table.Columns.Add("linearDencity", typeof(double));
            _ = table.Columns.Add("profileSpacing", typeof(double));
            _ = table.Columns.Add("doubleLength", typeof(bool));
            _ = table.Columns.Add("inComb", typeof(bool));
            _ = table.Columns.Add("onNextBasket", typeof(bool));
            _ = table.Columns.Add("onNextLayer", typeof(bool));
            _ = table.Columns.Add("scheduleDate", typeof(DateTime));
            _ = table.Columns.Add("scheduleShift", typeof(string));
            _ = table.Columns.Add("soNum", typeof(string));
            _ = table.Columns.Add("isVirtual", typeof(bool));
            _ = table.Columns.Add("billetsNo", typeof(int));
            _ = table.Columns.Add("billetLength", typeof(double));
            _ = table.Columns.Add("billetButtLength", typeof(double));
            _ = table.Columns.Add("scrapFrontLength", typeof(double));
            _ = table.Columns.Add("scrapRearLength", typeof(double));
            _ = table.Columns.Add("runOutLength", typeof(double));
            _ = table.Columns.Add("dieMultiplicity", typeof(int));
            _ = table.Columns.Add("baskets", typeof(int));

            foreach (DataRow row in sourceTable.Rows)
            {
                DataRow newRow = table.NewRow();

                newRow["pressNum"] = GetValueOrDbNull(row, "pressNum");
                newRow["die"] = GetValueOrDbNull(row, "die");
                newRow["productionOrder"] = GetValueOrDbNull(row, "productionOrder");
                newRow["status"] = GetValueOrDbNull(row, "status");
                newRow["totalQuantity"] = GetValueOrDbNull(row, "totalQuantity");
                newRow["quantityInBaskets"] = GetValueOrDbNull(row, "quantityInBaskets");
                newRow["temper"] = GetValueOrDbNull(row, "temper");
                newRow["length"] = GetValueOrDbNull(row, "length");
                newRow["linearDencity"] = GetValueOrDbNull(row, "linearDencity");
                newRow["profileSpacing"] = GetValueOrDbNull(row, "profileSpacing");
                newRow["doubleLength"] = GetValueOrDbNull(row, "doubleLength");
                newRow["inComb"] = GetValueOrDbNull(row, "inComb");
                newRow["onNextBasket"] = GetValueOrDbNull(row, "onNextBasket");
                newRow["onNextLayer"] = GetValueOrDbNull(row, "onNextLayer");
                newRow["scheduleDate"] = GetValueOrDbNull(row, "scheduleDate");
                newRow["scheduleShift"] = GetValueOrDbNull(row, "scheduleShift");
                newRow["soNum"] = GetValueOrDbNull(row, "soNum");
                newRow["isVirtual"] = GetValueOrDbNull(row, "isVirtual");
                newRow["billetsNo"] = GetValueOrDbNull(row, "billetsNo");
                newRow["billetLength"] = GetValueOrDbNull(row, "billetLength");
                newRow["billetButtLength"] = GetValueOrDbNull(row, "billetButtLength");
                newRow["scrapFrontLength"] = GetValueOrDbNull(row, "scrapFrontLength");
                newRow["scrapRearLength"] = GetValueOrDbNull(row, "scrapRearLength");
                newRow["runOutLength"] = GetValueOrDbNull(row, "runOutLength");
                newRow["dieMultiplicity"] = GetValueOrDbNull(row, "dieMultiplicity");
                newRow["baskets"] = GetValueOrDbNull(row, "baskets");

                table.Rows.Add(newRow);
            }

            return table;
        }

        private static object GetValueOrDbNull(DataRow row, string columnName) {
            return row.Table.Columns.Contains(columnName) && row[columnName] != DBNull.Value
                ? row[columnName]
                : DBNull.Value;
        }

        private static void BulkCopySourceRows(
            SqlConnection connection,
            SqlTransaction transaction,
            DataTable bulkTable) {
            using (SqlBulkCopy bulkCopy = new SqlBulkCopy(
                connection,
                SqlBulkCopyOptions.Default,
                transaction))
            {
                bulkCopy.DestinationTableName = "#SourceEpicsProduction";
                bulkCopy.BulkCopyTimeout = 180;

                _ = bulkCopy.ColumnMappings.Add("pressNum", "pressNum");
                _ = bulkCopy.ColumnMappings.Add("die", "die");
                _ = bulkCopy.ColumnMappings.Add("productionOrder", "productionOrder");
                _ = bulkCopy.ColumnMappings.Add("status", "status");
                _ = bulkCopy.ColumnMappings.Add("totalQuantity", "totalQuantity");
                _ = bulkCopy.ColumnMappings.Add("quantityInBaskets", "quantityInBaskets");
                _ = bulkCopy.ColumnMappings.Add("temper", "temper");
                _ = bulkCopy.ColumnMappings.Add("length", "length");
                _ = bulkCopy.ColumnMappings.Add("linearDencity", "linearDencity");
                _ = bulkCopy.ColumnMappings.Add("profileSpacing", "profileSpacing");
                _ = bulkCopy.ColumnMappings.Add("doubleLength", "doubleLength");
                _ = bulkCopy.ColumnMappings.Add("inComb", "inComb");
                _ = bulkCopy.ColumnMappings.Add("onNextBasket", "onNextBasket");
                _ = bulkCopy.ColumnMappings.Add("onNextLayer", "onNextLayer");
                _ = bulkCopy.ColumnMappings.Add("scheduleDate", "scheduleDate");
                _ = bulkCopy.ColumnMappings.Add("scheduleShift", "scheduleShift");
                _ = bulkCopy.ColumnMappings.Add("soNum", "soNum");
                _ = bulkCopy.ColumnMappings.Add("isVirtual", "isVirtual");
                _ = bulkCopy.ColumnMappings.Add("billetsNo", "billetsNo");
                _ = bulkCopy.ColumnMappings.Add("billetLength", "billetLength");
                _ = bulkCopy.ColumnMappings.Add("billetButtLength", "billetButtLength");
                _ = bulkCopy.ColumnMappings.Add("scrapFrontLength", "scrapFrontLength");
                _ = bulkCopy.ColumnMappings.Add("scrapRearLength", "scrapRearLength");
                _ = bulkCopy.ColumnMappings.Add("runOutLength", "runOutLength");
                _ = bulkCopy.ColumnMappings.Add("dieMultiplicity", "dieMultiplicity");
                _ = bulkCopy.ColumnMappings.Add("baskets", "baskets");

                bulkCopy.WriteToServer(bulkTable);
            }
        }
    }
}
