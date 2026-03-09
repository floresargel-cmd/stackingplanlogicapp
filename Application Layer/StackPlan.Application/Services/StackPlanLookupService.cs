using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Data;
using System;
using System.Data;
using DataIsolationLevel = System.Data.IsolationLevel;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides lookup and data manipulation services for stack plan operations.
    /// </summary>
    public sealed class StackPlanLookupService : IStackPlanLookupService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        /// <summary>
        /// Initializes a new instance of the <see cref="StackPlanLookupService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The database connection string for stack plan operations.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for database operations.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stackPlanConnectionString"/> or <paramref name="sqlExecutionStrategy"/> is null.
        /// </exception>
        public StackPlanLookupService(string stackPlanConnectionString, ISqlExecutionStrategy sqlExecutionStrategy) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
        }

        /// <summary>
        /// Retrieves the production order for the specified die, sales order number, and press number.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>The production order as a string, or null if no matching record is found.</returns>
        public string GetProductionOrder(string die, string soNum, int pressNum) {
            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _stackPlanConnectionString,
                StackPlanLookupSqlScripts.SelectProductionOrder,
                120,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, die, 50);
                    SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, soNum, 100);
                    SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                });

            return table.Rows.Count > 0 ? Convert.ToString(table.Rows[0]["productionOrder"]) : null;
        }

        /// <summary>
        /// Retrieves the production quantities for the specified die, sales order number, and press number.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>
        /// A <see cref="ProductionQuantities"/> object containing quantity information, 
        /// or an empty object if no matching record is found.
        /// </returns>
        public ProductionQuantities GetProductionQuantities(int die, string soNum, int pressNum) {
            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _stackPlanConnectionString,
                StackPlanLookupSqlScripts.SelectProductionQuantities,
                120,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@die", SqlDbType.Int, die);
                    SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, soNum, 100);
                    SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                });

            if (table.Rows.Count == 0)
            {
                return new ProductionQuantities();
            }

            DataRow row = table.Rows[0];

            return new ProductionQuantities
            {
                QuantityInBaskets = row["quantityInBaskets"] != DBNull.Value ? Convert.ToInt32(row["quantityInBaskets"]) : 0,
                TotalQuantity = row["totalQuantity"] != DBNull.Value ? Convert.ToInt32(row["totalQuantity"]) : 0
            };
        }

        /// <summary>
        /// Retrieves the temper value for the specified die, sales order number, and press number.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>The temper value as a string, or an empty string if no matching record is found.</returns>
        public string GetTemper(string die, string soNum, int pressNum) {
            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _stackPlanConnectionString,
                StackPlanLookupSqlScripts.SelectTemper,
                120,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                    SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, soNum, 100);
                    SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, die, 50);
                });

            return table.Rows.Count > 0 ? Convert.ToString(table.Rows[0]["temper"]) : string.Empty;
        }

        /// <summary>
        /// Updates the temper value for the specified sales order, die, and press number within a database transaction.
        /// </summary>
        /// <param name="temper">The new temper value to set.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number.</param>
        /// <remarks>
        /// This operation is executed within a transaction using <see cref="DataIsolationLevel.ReadCommitted"/> isolation level.
        /// </remarks>
        public void UpdateTemper(string temper, string soNum, string die, int pressNum) {
            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    _ = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        StackPlanLookupSqlScripts.UpdateTemper,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@temper", SqlDbType.VarChar, temper, 50);
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, soNum, 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, die, 50);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                        });
                },
                DataIsolationLevel.ReadCommitted);
        }

        /// <summary>
        /// Inserts a new job into the database if it does not already exist, within a database transaction.
        /// </summary>
        /// <param name="request">The job insert request containing the job details.</param>
        /// <returns>
        /// <c>true</c> if the job was inserted successfully; <c>false</c> if the job already exists.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="request"/> is null.
        /// </exception>
        /// <remarks>
        /// This operation first checks if a job with the same sales order number, die, and press number exists.
        /// If the job does not exist, it is inserted. The operation is executed within a transaction using 
        /// <see cref="DataIsolationLevel.ReadCommitted"/> isolation level.
        /// </remarks>
        public bool InsertJobIfMissing(StackPlanJobInsertRequest request) {
            return request == null
                ? throw new ArgumentNullException(nameof(request))
                : _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int exists = _sqlExecutionStrategy.ExecuteScalar<int>(
                        connection,
                        transaction,
                        StackPlanLookupSqlScripts.CheckJobExists,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, request.SoNum, 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, request.Die, 50);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, request.PressNum);
                        });

                    if (exists > 0)
                    {
                        return false;
                    }

                    _ = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        StackPlanLookupSqlScripts.InsertMissingJob,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, request.SoNum, 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, request.Die, 50);
                            SqlParameterMapper.Add(parameters, "@qty", SqlDbType.Int, request.Quantity);
                            SqlParameterMapper.Add(parameters, "@order", SqlDbType.Int, request.ProductionOrder);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, request.PressNum);
                        });

                    return true;
                },
                DataIsolationLevel.ReadCommitted);
        }
    }
}
