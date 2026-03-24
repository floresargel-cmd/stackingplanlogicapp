using StackPlan.Application.Abstraction;
using StackPlan.Application.Models;
using StackPlan.Common.Data;
using StackPlan.Common.Infrasctructure.Logging;
using StackPlan.Domain.Constants;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    public sealed class BasketProductionService : IBasketProductionService
    {
        private readonly string _sourceConnectionString;
        private readonly string _targetConnectionString;
        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;
        private readonly ILogger _logger;

        public BasketProductionService(
            string sourceConnectionString,
            string targetConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger) {
            _sourceConnectionString = sourceConnectionString ?? throw new ArgumentNullException(nameof(sourceConnectionString));
            _targetConnectionString = targetConnectionString ?? throw new ArgumentNullException(nameof(targetConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void UpdateProductionFromBasket(BasketProductionUpdateRequest request) {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            string basketCurrent = (request.BasketCurrentText ?? string.Empty).Trim();
            string basketPrevious = (request.BasketPreviousText ?? string.Empty).Trim();

            if (!string.Equals(basketCurrent, basketPrevious, StringComparison.Ordinal))
            {
                _logger.Info("Skipped basket production update because current basket and previous basket do not match.");
                return;
            }

            if (!int.TryParse(request.LayerIdText, out int layerId))
            {
                _logger.Info("Skipped basket production update because layer ID is invalid.");
                return;
            }

            if (!int.TryParse((request.PreviousDieText ?? string.Empty).Trim(), out int die) ||
                !int.TryParse((request.PreviousPositionText ?? string.Empty).Trim(), out int previousPosition))
            {
                _logger.Info("Skipped basket production update because die or production position is invalid.");
                return;
            }

            string soNum = (request.PreviousSoNum ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(soNum))
            {
                _logger.Info("Skipped basket production update because previous SONum is empty.");
                return;
            }

            int sumPcs = GetBasketPcsSum(
                request.PressServerName,
                basketPrevious,
                layerId);

            if (sumPcs <= 0)
            {
                _logger.Info("Skipped basket production update because no PCS sum was found.");
                return;
            }

            _sqlExecutionStrategy.ExecuteInTransaction(
                _targetConnectionString,
                (connection, transaction) =>
                {
                    int updatedRows = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        BasketProductionSqlScripts.UpdateProductionFromBasket,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@sumPCS", SqlDbType.Int, sumPcs);
                            SqlParameterMapper.Add(parameters, "@sonum", SqlDbType.VarChar, soNum, 100);
                            SqlParameterMapper.Add(parameters, "@die", SqlDbType.Int, die);
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, request.PressNum);
                        });

                    _ = _sqlExecutionStrategy.ExecuteNonQuery(
                        connection,
                        transaction,
                        BasketProductionSqlScripts.UpdatePriorStatuses,
                        120,
                        parameters =>
                        {
                            SqlParameterMapper.Add(parameters, "@pressNum", SqlDbType.Int, request.PressNum);
                            SqlParameterMapper.Add(parameters, "@ppos", SqlDbType.Int, previousPosition);
                        });

                    if (updatedRows == 0)
                    {
                        _logger.Info("No matching production row was updated from basket data.");
                    }
                });

            _logger.Info($"Basket production update completed for press {request.PressNum}.");
        }

        private int GetBasketPcsSum(string pressServerName, string basketId, int layerId) {
            string sql = string.Format(
                BasketProductionSqlScripts.SelectBasketPcsSumTemplate,
                SanitizeSqlIdentifier(pressServerName));

            DataTable table = _sqlExecutionStrategy.FillDataTable(
                _sourceConnectionString,
                sql,
                120,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@basketId", SqlDbType.VarChar, basketId, 50);
                    SqlParameterMapper.Add(parameters, "@layerID", SqlDbType.Int, layerId);
                });

            if (table.Rows.Count == 0 || table.Columns.Count == 0)
            {
                return 0;
            }

            object value = table.Rows[0][0];
            return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
        }

        private static string SanitizeSqlIdentifier(string value) {
            return string.IsNullOrWhiteSpace(value)
                ? throw new ArgumentException("SQL identifier is required.", nameof(value))
                : value.Replace("]", "]]");
        }
    }
}
