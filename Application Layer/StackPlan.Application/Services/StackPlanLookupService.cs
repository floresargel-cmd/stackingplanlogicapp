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
    /// Provides lookup and data manipulation services for stack plan production operations.
    /// Handles database queries and transactions for production orders, quantities, temper updates, and job insertions.
    /// </summary>
    public sealed class StackPlanLookupService : IStackPlanLookupService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        /// <summary>
        /// Initializes a new instance of the <see cref="StackPlanLookupService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The database connection string for the stack plan database.</param>
        /// <param name="sqlExecutionStrategy">The SQL execution strategy for database operations.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stackPlanConnectionString"/> or <paramref name="sqlExecutionStrategy"/> is null.
        /// </exception>
        public StackPlanLookupService(string stackPlanConnectionString, ISqlExecutionStrategy sqlExecutionStrategy) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
        }

        /// <summary>
        /// Retrieves the production order for a specified die, sales order number, and press number.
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
        /// Retrieves production quantities (quantity in baskets and total quantity) for a specified die, sales order number, and press number.
        /// </summary>
        /// <param name="die">The die identifier as an integer.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>
        /// A <see cref="ProductionQuantities"/> object containing the quantity in baskets and total quantity.
        /// Returns an empty <see cref="ProductionQuantities"/> object if no matching record is found.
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
        /// Retrieves the temper value for a specified die, sales order number, and press number.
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
        /// Updates the temper value for a specified sales order number, die, and press number.
        /// The operation is executed within a database transaction with ReadCommitted isolation level.
        /// </summary>
        /// <param name="temper">The new temper value to set.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number.</param>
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
        /// Inserts a job into the stack plan if it does not already exist.
        /// The operation is executed within a database transaction with ReadCommitted isolation level.
        /// </summary>
        /// <param name="request">The job insertion request containing sales order number, die, quantity, production order, and press number.</param>
        /// <returns>
        /// <c>true</c> if the job was successfully inserted; <c>false</c> if the job already exists.
        /// </returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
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

        /// <summary>
        /// Updates the total quantity for a production record if the current total quantity is exactly 1.
        /// The operation is executed within a database transaction with ReadCommitted isolation level.
        /// </summary>
        /// <param name="currentTotalQuantityText">The current total quantity as text (must be "1" for update to proceed).</param>
        /// <param name="sawQuantityText">The new total quantity value from saw as text.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number.</param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when no matching production row is found to update.
        /// </exception>
        /// <remarks>
        /// This method performs validation checks and returns early if:
        /// - Current total quantity is not "1"
        /// - Saw quantity cannot be parsed to an integer
        /// - Sales order number or die is null or whitespace
        /// </remarks>
        public void UpdateTotalQuantityIfSingle(
            string currentTotalQuantityText,
            string sawQuantityText,
            string soNum,
            string die,
            int pressNum) {
            if (!string.Equals(currentTotalQuantityText?.Trim(), "1", StringComparison.Ordinal))
            {
                return;
            }

            if (!int.TryParse(sawQuantityText?.Trim(), out int newTotalQty))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(soNum) || string.IsNullOrWhiteSpace(die))
            {
                return;
            }

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        StackPlanLookupSqlScripts.UpdateTotalQuantityIfCurrentIsSingle,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@newQty", SqlDbType.Int, newTotalQty);
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, soNum.Trim(), 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, die.Trim(), 50);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                        });

                    if (rows == 0)
                    {
                        throw new InvalidOperationException("No matching production row was found to update total quantity.");
                    }
                },
                DataIsolationLevel.ReadCommitted);
        }

        /// <summary>
        /// Inserts a previous job into the stack plan if it is missing, based on the current job's position.
        /// The operation is executed within a database transaction with ReadCommitted isolation level.
        /// </summary>
        /// <param name="currentJobExistsInStackPlan">Indicates whether the current job exists in the stack plan.</param>
        /// <param name="previousJobExistsInStackPlan">Indicates whether the previous job already exists in the stack plan.</param>
        /// <param name="currentPositionText">The current job's position as text.</param>
        /// <param name="previousSoNum">The previous job's sales order number.</param>
        /// <param name="previousDie">The previous job's die identifier.</param>
        /// <param name="previousSawQtyText">The previous job's saw quantity as text.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>
        /// <c>true</c> if the previous job was successfully inserted; <c>false</c> if insertion was not performed due to validation failures or if the job already exists.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the previous job row cannot be inserted into the database.
        /// </exception>
        /// <remarks>
        /// The method performs the following validations before attempting insertion:
        /// - Current job must exist in stack plan
        /// - Current position must be parseable and greater than or equal to 1
        /// - Previous job must not already exist, or current position must not be 1
        /// - Previous saw quantity must be parseable to an integer
        /// - Previous sales order number and die must not be null or whitespace
        /// The new previous position is calculated as current position minus 1.
        /// </remarks>
        public bool InsertPreviousJobIfMissing(
           bool currentJobExistsInStackPlan,
           bool previousJobExistsInStackPlan,
           string currentPositionText,
           string previousSoNum,
           string previousDie,
           string previousSawQtyText,
           int pressNum) {
            if (!currentJobExistsInStackPlan)
            {
                return false;
            }

            if (!int.TryParse(currentPositionText?.Trim(), out int currentPosition) || currentPosition < 1)
            {
                return false;
            }

            if (previousJobExistsInStackPlan || currentPosition == 1)
            {
                return false;
            }

            if (!int.TryParse(previousSawQtyText?.Trim(), out int totalQty))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(previousSoNum) || string.IsNullOrWhiteSpace(previousDie))
            {
                return false;
            }

            int newPreviousPosition = currentPosition - 1;

            return _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int count = _sqlExecutionStrategy.ExecuteScalar<int>(
                        connection,
                        transaction,
                        StackPlanLookupSqlScripts.CheckJobExists,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, previousSoNum.Trim(), 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, previousDie.Trim(), 50);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                        });

                    if (count > 0)
                    {
                        return false;
                    }

                    int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        StackPlanLookupSqlScripts.InsertPreviousJobIfMissing,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, previousSoNum.Trim(), 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, previousDie.Trim(), 50);
                            SqlParameterMapper.Add(parameters, "@totalQty", SqlDbType.Int, totalQty);
                            SqlParameterMapper.Add(parameters, "@productionOrder", SqlDbType.Int, newPreviousPosition);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                        });

                    return rows == 0 ? throw new InvalidOperationException("Unable to insert the previous job row.") : true;
                },
                DataIsolationLevel.ReadCommitted);
        }

        /// <summary>
        /// Inserts the current job into the stack plan if it is missing, based on the previous job's position.
        /// The operation is executed within a database transaction with ReadCommitted isolation level.
        /// </summary>
        /// <param name="previousJobExistsInStackPlan">Indicates whether the previous job exists in the stack plan.</param>
        /// <param name="currentJobExistsInStackPlan">Indicates whether the current job already exists in the stack plan.</param>
        /// <param name="previousPositionText">The previous job's position as text.</param>
        /// <param name="currentSoNum">The current job's sales order number.</param>
        /// <param name="currentDie">The current job's die identifier.</param>
        /// <param name="currentSawQtyText">The current job's saw quantity as text.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>
        /// An <see cref="InsertCurrentJobResult"/> object containing:
        /// - <c>Inserted</c>: <c>true</c> if the job was successfully inserted, <c>false</c> otherwise
        /// - <c>NewCurrentPosition</c>: The calculated position for the current job (previous position + 1)
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the current job row cannot be inserted into the database.
        /// </exception>
        /// <remarks>
        /// The method performs the following validations before attempting insertion:
        /// - Previous job must exist in stack plan
        /// - Current job must not already exist in stack plan
        /// - Previous position must be parseable to an integer
        /// - Current saw quantity must be parseable to an integer
        /// - Current sales order number and die must not be null or whitespace
        /// The new current position is calculated as previous position plus 1.
        /// </remarks>
        public InsertCurrentJobResult InsertMissingCurrentJobIfPreviousExists(
             bool previousJobExistsInStackPlan,
             bool currentJobExistsInStackPlan,
             string previousPositionText,
             string currentSoNum,
             string currentDie,
             string currentSawQtyText,
             int pressNum) {
            InsertCurrentJobResult result = new InsertCurrentJobResult
            {
                Inserted = false,
                NewCurrentPosition = 0
            };

            if (!previousJobExistsInStackPlan || currentJobExistsInStackPlan)
            {
                return result;
            }

            if (!int.TryParse(previousPositionText?.Trim(), out int previousPosition))
            {
                return result;
            }

            if (!int.TryParse(currentSawQtyText?.Trim(), out int totalQty))
            {
                return result;
            }

            if (string.IsNullOrWhiteSpace(currentSoNum) || string.IsNullOrWhiteSpace(currentDie))
            {
                return result;
            }

            int newCurrentPosition = previousPosition + 1;

            return _sqlExecutionStrategy.ExecuteInTransaction(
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
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, currentSoNum.Trim(), 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, currentDie.Trim(), 50);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                        });

                    if (exists > 0)
                    {
                        return new InsertCurrentJobResult
                        {
                            Inserted = false,
                            NewCurrentPosition = newCurrentPosition
                        };
                    }

                    int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        StackPlanLookupSqlScripts.InsertMissingJob,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, currentSoNum.Trim(), 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, currentDie.Trim(), 50);
                            SqlParameterMapper.Add(parameters, "@qty", SqlDbType.Int, totalQty);
                            SqlParameterMapper.Add(parameters, "@order", SqlDbType.Int, newCurrentPosition);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                        });

                    return rows == 0
                        ? throw new InvalidOperationException("Unable to insert the current job row.")
                        : new InsertCurrentJobResult
                        {
                            Inserted = true,
                            NewCurrentPosition = newCurrentPosition
                        };
                },
                DataIsolationLevel.ReadCommitted);
        }
    }
}

