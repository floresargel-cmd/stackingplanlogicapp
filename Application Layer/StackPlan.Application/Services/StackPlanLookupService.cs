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
    /// Provides lookup and upsert operations against the StackPlan data store.
    /// This service uses an <see cref="ISqlExecutionStrategy"/> to execute parameterized
    /// SQL scripts defined in <see cref="StackPlanLookupSqlScripts"/> and performs
    /// simple validation and conversion of incoming values.
    /// </summary>
    public sealed class StackPlanLookupService : IStackPlanLookupService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        /// <summary>
        /// Initializes a new instance of the <see cref="StackPlanLookupService"/> class.
        /// </summary>
        /// <param name="stackPlanConnectionString">Connection string used to access the StackPlan database.</param>
        /// <param name="sqlExecutionStrategy">Strategy used to execute SQL commands and queries.</param>
        /// <exception cref="ArgumentNullException">Thrown when either parameter is null.</exception>
        public StackPlanLookupService(string stackPlanConnectionString, ISqlExecutionStrategy sqlExecutionStrategy) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
        }

        /// <summary>
        /// Retrieves the production order for a job identified by die, sales order number and press number.
        /// </summary>
        /// <param name="die">Die identifier (can be null/empty, will be passed to SQL as-is).</param>
        /// <param name="soNum">Sales order number.</param>
        /// <param name="pressNum">Press number.</param>
        /// <returns>
        /// The production order as a string if a matching row exists; otherwise null.
        /// </returns>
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
        /// Retrieves production quantities (quantity in baskets and total quantity) for the specified job.
        /// </summary>
        /// <param name="die">Die identifier (integer overload used by the SQL script).</param>
        /// <param name="soNum">Sales order number.</param>
        /// <param name="pressNum">Press number.</param>
        /// <returns>
        /// A <see cref="ProductionQuantities"/> instance populated with values from the database.
        /// If no matching row is found, an empty <see cref="ProductionQuantities"/> (zeros) is returned.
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
        /// Retrieves the temper value for a job identified by die, sales order number and press number.
        /// </summary>
        /// <param name="die">Die identifier.</param>
        /// <param name="soNum">Sales order number.</param>
        /// <param name="pressNum">Press number.</param>
        /// <returns>The temper string if found; otherwise an empty string.</returns>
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
        /// Inserts a job row into the StackPlan table if it does not already exist.
        /// The check and insert are executed inside a transaction.
        /// </summary>
        /// <param name="request">Request containing job data to insert.</param>
        /// <returns>True if a new row was inserted; false if the job already exists.</returns>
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
                });
        }

        /// <summary>
        /// If the current total quantity text equals "1", attempts to update the total quantity
        /// to the parsed <paramref name="sawQuantityText"/> value. The update is only performed
        /// when <paramref name="soNum"/> and <paramref name="die"/> are provided.
        /// </summary>
        /// <param name="currentTotalQuantityText">Current total quantity value as text (expected "1").</param>
        /// <param name="sawQuantityText">Saw quantity text to parse and use as the new total quantity.</param>
        /// <param name="soNum">Sales order number identifying the row to update.</param>
        /// <param name="die">Die identifying the row to update.</param>
        /// <param name="pressNum">Press number identifying the row to update.</param>
        /// <remarks>
        /// If the database update affects zero rows an <see cref="InvalidOperationException"/> is thrown.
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
                });
        }

        /// <summary>
        /// Inserts a previous job row when the current job exists in StackPlan but the previous job does not.
        /// Performs validation on inputs and uses database checks to avoid duplicates. The check and insert
        /// are executed in a single transaction.
        /// </summary>
        /// <param name="currentJobExistsInStackPlan">Indicates whether the current job already exists in StackPlan.</param>
        /// <param name="previousJobExistsInStackPlan">Indicates whether the previous job already exists in StackPlan.</param>
        /// <param name="currentPositionText">Current job position as text. Required to compute previous position.</param>
        /// <param name="previousSoNum">Sales order number of the previous job.</param>
        /// <param name="previousDie">Die of the previous job.</param>
        /// <param name="previousSawQtyText">Saw quantity text for the previous job (parsed as total quantity).</param>
        /// <param name="pressNum">Press number.</param>
        /// <returns>True if a previous job row was inserted; false otherwise.</returns>
        /// <exception cref="InvalidOperationException">Thrown when insertion fails unexpectedly (rows == 0).</exception>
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
        /// Inserts the current job when the previous job exists but the current job does not.
        /// Returns an <see cref="InsertCurrentJobResult"/> that indicates whether an insert occurred
        /// and the new computed position for the current job.
        /// </summary>
        /// <param name="previousJobExistsInStackPlan">Indicates whether the previous job exists in StackPlan.</param>
        /// <param name="currentJobExistsInStackPlan">Indicates whether the current job already exists in StackPlan.</param>
        /// <param name="previousPositionText">Previous job position as text, used to compute current position.</param>
        /// <param name="currentSoNum">Sales order number for the current job.</param>
        /// <param name="currentDie">Die for the current job.</param>
        /// <param name="currentSawQtyText">Saw quantity text for the current job (parsed as total quantity).</param>
        /// <param name="pressNum">Press number.</param>
        /// <returns>
        /// An <see cref="InsertCurrentJobResult"/> where <see cref="InsertCurrentJobResult.Inserted"/>
        /// is true when an insert occurred and <see cref="InsertCurrentJobResult.NewCurrentPosition"/>
        /// contains the computed position.
        /// </returns>
        /// <exception cref="InvalidOperationException">Thrown when insertion fails unexpectedly (rows == 0).</exception>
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
        /// Updates the <c>onNextBasket</c> flag for the current job based on temper grouping.
        /// Jobs that belong to the same temper group will have <c>onNextBasket</c> set to 0,
        /// otherwise it will be set to 1. The method validates input and executes the update
        /// inside a transaction.
        /// </summary>
        /// <param name="currentSoNum">Sales order number of the current job.</param>
        /// <param name="previousSoNum">Sales order number of the previous job (unused in grouping logic but kept for symmetry).</param>
        /// <param name="die">Die of the current job.</param>
        /// <param name="pressNum">Press number.</param>
        /// <param name="currentTemper">Temper value for the current job.</param>
        /// <param name="previousTemper">Temper value for the previous job.</param>
        /// <exception cref="InvalidOperationException">Thrown when the update affects zero rows.</exception>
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
        /// Updates an existing extrusion job's production order if it exists, otherwise inserts a new extrusion job row.
        /// The routine validates the request, uses the existence check to determine whether to update or insert,
        /// and executes the operations in a transaction.
        /// </summary>
        /// <param name="request">Request containing extrusion job data.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when an expected update or insert affects zero rows (indicates operation failure).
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
        /// Updates the total quantity for a job when the parsed current total quantity is less than the saw quantity.
        /// Validates inputs and executes the update in a transaction.
        /// </summary>
        /// <param name="currentTotalQuantityText">Current total quantity as text.</param>
        /// <param name="sawQuantityText">Saw quantity as text (used as the new total quantity when greater).</param>
        /// <param name="soNum">Sales order number of the job to update.</param>
        /// <param name="die">Die of the job to update.</param>
        /// <param name="pressNum">Press number.</param>
        /// <returns>True if an update was performed; false for validation failures or when no update is needed.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the database update affects zero rows.</exception>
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

