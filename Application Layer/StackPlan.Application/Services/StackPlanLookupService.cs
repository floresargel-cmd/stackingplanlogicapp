using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Common.Data;
using StackPlan.Domain.Constants;
using System;
using System.Collections.Generic;
using System.Data;

namespace StackPlan.Application.Services
{
    public sealed class StackPlanLookupService : IStackPlanLookupService
    {
        private readonly string _stackPlanConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        public StackPlanLookupService(string stackPlanConnectionString, ISqlExecutionStrategy sqlExecutionStrategy) {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
        }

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

