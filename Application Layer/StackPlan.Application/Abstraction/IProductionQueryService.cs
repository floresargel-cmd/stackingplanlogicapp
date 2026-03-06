using System.Data;

namespace StackPlan.Application.Abstraction
{
    public interface IProductionQueryService
    {
        DataTable GetEpicsProductionTest();
        DataTable GetEpicsProduction2Ordered();
    }
}
