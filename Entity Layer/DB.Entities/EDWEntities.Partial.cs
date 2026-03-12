using System.Data.Entity;
using System.Data.Entity.Core.EntityClient;

namespace DB.Entities
{
    /// <summary>
    /// Entity Framework <see cref="DbContext"/> for the EDW (Enterprise Data Warehouse) model.
    /// </summary>
    /// <remarks>
    /// This is a partial class so the context's DbSet properties and additional configuration
    /// may be defined in other partial declarations. The provided constructor overload allows
    /// creating the context from an existing <see cref="EntityConnection"/> (EDMX metadata),
    /// avoiding automatic Code First behavior.
    /// </remarks>
    public partial class EDWEntities :DbContext
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EDWEntities"/> class using the specified
        /// <see cref="EntityConnection"/>.
        /// </summary>
        /// <param name="entityConnection">
        /// An existing <see cref="EntityConnection"/> that contains the provider connection and
        /// Entity Framework metadata (CSDL/SSDL/MSL). Use this when creating the context from an
        /// EDMX model or when reusing a prepared connection.
        /// </param>
        /// <param name="contextOwnsConnection">
        /// If <c>true</c>, the context will dispose the provided <paramref name="entityConnection"/>
        /// when the context is disposed. If <c>false</c>, disposing the context will not dispose
        /// the provided connection.
        /// </param>
        /// <remarks>
        /// This constructor is useful to prevent Code First initialization and to work directly
        /// with the EDMX-based <see cref="EntityConnection"/>.
        /// </remarks>
        // Allows using an EntityConnection (EDMX metadata) instead of triggering Code First.
        public EDWEntities(EntityConnection entityConnection, bool contextOwnsConnection)
            : base(entityConnection, contextOwnsConnection)
        {
        }
    }
}
