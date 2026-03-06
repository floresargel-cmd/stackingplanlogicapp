using System.Data;

namespace StackPlan.Application.Abstraction
{
    public interface ISawJobQueryService
    {
        DataTable GetSawJobsFromPress01();
        DataTable GetSawJobsFromPress02();
    }
}
