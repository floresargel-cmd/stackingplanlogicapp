using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Common.Data;
using StackPlan.Domain.Constants;
using System;
using System.Collections.Generic;
using System.Data;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides services for managing stack plan data, including production orders, quantities, 
    /// temper values, and job management operations.
    /// </summary>
    public sealed class StackPlanLookupService : IStackPlanLookupService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        /// <summary>
        /// Initializes a new instance of the <see cref="StackPlanLookupService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">The connection string for the stack plan database.</param>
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
        /// <returns>The production order as a string, or null if not found.</returns>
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
        /// Retrieves production quantities including quantities in baskets and total quantity 
        /// for a specified die, sales order number, and press number.
        /// </summary>
        /// <param name="die">The die identifier.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>
        /// A <see cref="ProductionQuantities"/> object containing the quantities, 
        /// or an empty object if no data is found.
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
        /// <returns>The temper value as a string, or an empty string if not found.</returns>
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
                });
        }

        /// <summary>
        /// Inserts a new job into the stack plan if it does not already exist.
        /// </summary>
        /// <param name="request">The job insert request containing job details.</param>
        /// <returns>
        /// <c>true</c> if the job was inserted; <c>false</c> if the job already exists.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="request"/> is null.
        /// </exception>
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
                });
        }

        /// <summary>
        /// Updates the total quantity to the saw quantity if the current total quantity is exactly 1.
        /// </summary>
        /// <param name="currentTotalQuantityText">The current total quantity as text.</param>
        /// <param name="sawQuantityText">The saw quantity as text to set as the new total.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number.</param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when no matching production row is found to update.
        /// </exception>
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
                });
        }

        /// <summary>
        /// Inserts a previous job into the stack plan if the current job exists, 
        /// the previous job does not exist, and the current position is greater than 1.
        /// </summary>
        /// <param name="currentJobExistsInStackPlan">Indicates whether the current job exists in the stack plan.</param>
        /// <param name="previousJobExistsInStackPlan">Indicates whether the previous job exists in the stack plan.</param>
        /// <param name="currentPositionText">The current position as text.</param>
        /// <param name="previousSoNum">The previous job's sales order number.</param>
        /// <param name="previousDie">The previous job's die identifier.</param>
        /// <param name="previousSawQtyText">The previous job's saw quantity as text.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>
        /// <c>true</c> if the previous job was successfully inserted; otherwise, <c>false</c>.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the insertion fails.
        /// </exception>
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
                });
        }

        /// <summary>
        /// Inserts the current job into the stack plan if the previous job exists 
        /// and the current job does not exist. The new position is calculated as previous position + 1.
        /// </summary>
        /// <param name="previousJobExistsInStackPlan">Indicates whether the previous job exists in the stack plan.</param>
        /// <param name="currentJobExistsInStackPlan">Indicates whether the current job exists in the stack plan.</param>
        /// <param name="previousPositionText">The previous job's position as text.</param>
        /// <param name="currentSoNum">The current job's sales order number.</param>
        /// <param name="currentDie">The current job's die identifier.</param>
        /// <param name="currentSawQtyText">The current job's saw quantity as text.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>
        /// An <see cref="InsertCurrentJobResult"/> indicating whether the job was inserted and the new position.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the insertion fails.
        /// </exception>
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
                });
        }

        /// <summary>
        /// Updates the "onNextBasket" flag based on whether the current and previous temper values 
        /// belong to the same temper group. Sets to 0 if in the same group, 1 if in different groups.
        /// Temper groups: Group 1 (F, T1, T4), Group 2 (T52), Group 3 (T54, T5, T6, T61, T6511).
        /// </summary>
        /// <param name="currentSoNum">The current job's sales order number.</param>
        /// <param name="previousSoNum">The previous job's sales order number (not used in current implementation).</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number.</param>
        /// <param name="currentTemper">The current temper value.</param>
        /// <param name="previousTemper">The previous temper value.</param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when no matching production row is found to update.
        /// </exception>
        public void UpdateOnNextBasketBasedOnTemperGroup(
           string currentSoNum,
           string previousSoNum,
           string die,
           int pressNum,
           string currentTemper,
           string previousTemper) {
            if (string.IsNullOrWhiteSpace(currentTemper) || string.IsNullOrWhiteSpace(previousTemper))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(currentSoNum) || string.IsNullOrWhiteSpace(die))
            {
                return;
            }

            HashSet<string> group1 = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "F", "T1", "T4" };
            HashSet<string> group2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "T52" };
            HashSet<string> group3 = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "T54", "T5", "T6", "T61", "T6511" };

            bool isSameGroup =
                (group1.Contains(currentTemper.Trim()) && group1.Contains(previousTemper.Trim())) ||
                (group2.Contains(currentTemper.Trim()) && group2.Contains(previousTemper.Trim())) ||
                (group3.Contains(currentTemper.Trim()) && group3.Contains(previousTemper.Trim()));

            int onNextBasketValue = isSameGroup ? 0 : 1;

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        StackPlanLookupSqlScripts.UpdateOnNextBasketByTemperGroup,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@onNextBasket", SqlDbType.Int, onNextBasketValue);
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, currentSoNum.Trim(), 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, die.Trim(), 50);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                        });

                    if (rows == 0)
                    {
                        throw new InvalidOperationException("No matching production row was found to update onNextBasket.");
                    }
                });
        }

        /// <summary>
        /// Updates an existing extrusion job's production order if it exists, 
        /// or inserts a new extrusion job if it does not exist.
        /// </summary>
        /// <param name="request">The extrusion upsert request containing job details.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="request"/> is null.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the update or insert operation fails.
        /// </exception>
        public void UpdateOrInsertExtrusionJob(ExtrusionUpsertRequest request) {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (string.IsNullOrWhiteSpace(request.SoNum) ||
                string.IsNullOrWhiteSpace(request.Die) ||
                request.PressNum <= 0)
            {
                return;
            }

            _sqlExecutionStrategy.ExecuteInTransaction(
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
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, request.SoNum.Trim(), 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, request.Die.Trim(), 50);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, request.PressNum);
                        });

                    if (count > 0)
                    {
                        int updated = _sqlExecutionStrategy.ExecuteNonQuery(
                            connection,
                            transaction,
                            StackPlanLookupSqlScripts.UpdateExtrusionJobProductionOrder,
                            120,
                            parameters =>
                            {
                                SqlParameterMapper.Add(parameters, "@productionOrder", SqlDbType.Int, request.ProductionOrder);
                                SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, request.SoNum.Trim(), 100);
                                SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, request.Die.Trim(), 50);
                                SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, request.PressNum);
                            });

                        if (updated == 0)
                        {
                            throw new InvalidOperationException("Unable to update the existing extrusion job row.");
                        }

                        return;
                    }

                    int inserted = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        StackPlanLookupSqlScripts.InsertExtrusionJob,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, request.SoNum.Trim(), 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, request.Die.Trim(), 50);
                            SqlParameterMapper.Add(parameters, "@totalQty", SqlDbType.Int, request.TotalQuantity);
                            SqlParameterMapper.Add(parameters, "@productionOrder", SqlDbType.Int, request.ProductionOrder);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, request.PressNum);
                            SqlParameterMapper.Add(parameters, "@temper", SqlDbType.VarChar, request.Temper, 50);
                        });

                    if (inserted == 0)
                    {
                        throw new InvalidOperationException("Unable to insert the extrusion job row.");
                    }
                });
        }

        /// <summary>
        /// Updates the total quantity to the saw quantity if the current total quantity 
        /// is less than the saw quantity.
        /// </summary>
        /// <param name="currentTotalQuantityText">The current total quantity as text.</param>
        /// <param name="sawQuantityText">The saw quantity as text.</param>
        /// <param name="soNum">The sales order number.</param>
        /// <param name="die">The die identifier.</param>
        /// <param name="pressNum">The press number.</param>
        /// <returns>
        /// <c>true</c> if the quantity was updated; <c>false</c> if no update was necessary 
        /// or input validation failed.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when no matching production row is found to update.
        /// </exception>
        public bool UpdateTotalQuantityIfLessThanSaw(
            string currentTotalQuantityText,
            string sawQuantityText,
            string soNum,
            string die,
            int pressNum) {
            if (!int.TryParse(currentTotalQuantityText?.Trim(), out int currentTotalQuantity))
            {
                return false;
            }

            if (!int.TryParse(sawQuantityText?.Trim(), out int sawQuantity))
            {
                return false;
            }

            if (currentTotalQuantity >= sawQuantity)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(soNum) || string.IsNullOrWhiteSpace(die))
            {
                return false;
            }

            _sqlExecutionStrategy.ExecuteInTransaction(
                _stackPlanConnectionString,
                (connection, transaction) =>
                {
                    int rows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        StackPlanLookupSqlScripts.UpdateTotalQuantityIfLessThanSaw,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@totalQty", SqlDbType.Int, sawQuantity);
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, soNum.Trim(), 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.VarChar, die.Trim(), 50);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, pressNum);
                        });

                    if (rows == 0)
                    {
                        throw new InvalidOperationException("No matching production row was found to update total quantity.");
                    }
                });

            return true;
        }
    }
}

