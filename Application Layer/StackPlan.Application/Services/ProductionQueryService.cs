using StackPlan.Application.Abstraction;
using StackPlan.Domain.Constants;
using StackPlan.Infrasctructure.Logging;
using System;
using System.Data;

namespace StackPlan.Application.Services
{
    public sealed class ProductionQueryService : IProductionQueryService
    {
        private readonly string _stackPlanConnectionString;

        private readonly ISqlExecutionStrategy _sqlExecutionStrategy;

        private readonly ILogger _logger;

        public ProductionQueryService(
            string stackPlanConnectionString,
            ISqlExecutionStrategy sqlExecutionStrategy,
            ILogger logger)
        {
            _stackPlanConnectionString = stackPlanConnectionString ?? throw new ArgumentNullException(nameof(stackPlanConnectionString));
            _sqlExecutionStrategy = sqlExecutionStrategy ?? throw new ArgumentNullException(nameof(sqlExecutionStrategy));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public DataTable GetEpicsProductionTest()
        {
            DataTable result = _sqlExecutionStrategy.FillDataTable(
                _stackPlanConnectionString,
                ProductionSqlScripts.SelectEpicsProductionTest,
                120);

            _logger.Info("Loaded epicsProduction_Test successfully.");

            return result;
        }

        public DataTable GetEpicsProduction2Ordered()
        {
            DataTable result = _sqlExecutionStrategy.FillDataTable(
                _stackPlanConnectionString,
                ProductionSqlScripts.SelectEpicsProduction2Ordered,
                120);

            _logger.Info("Loaded epicsProduction2 successfully.");

            return result;
        }
    }
}
