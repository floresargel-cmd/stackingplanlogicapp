using StackPlan.Domain.Entities;

namespace StackPlan.Application.Interfaces
{
    public interface IAppDbSettings
    {
        DatabaseConfig Edw { get; }

        DatabaseConfig StackPlan { get; }

    }
}
