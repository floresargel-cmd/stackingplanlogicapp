using StackPlan.Domain.Entities;

namespace StackPlan.Common.Application.Interfaces
{
    /// <summary>
    /// Defines the contract for application database configuration settings.
    /// Provides access to database connection configurations used throughout the application.
    /// </summary>
    public interface IAppDbSettings
    {
        /// <summary>
        /// Gets the database configuration for the StackPlan application.
        /// Contains connection string and database-specific settings required for data access operations.
        /// </summary>
        /// <value>
        /// A <see cref="DatabaseConfig"/> instance containing the database configuration details.
        /// </value>
        DatabaseConfig StackPlan { get; }

    }
}
