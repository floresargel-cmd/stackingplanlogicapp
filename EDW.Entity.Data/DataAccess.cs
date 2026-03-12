using DB.Entities;
using System;
using System.Data;
using System.Data.Entity.Core.EntityClient;
using System.Data.SqlClient;

namespace EDW.Entity.Data
{
    /// <summary>
    /// Provides data access helpers for EDW operations that require an existing <see cref="SqlConnection"/>
    /// and an ambient <see cref="SqlTransaction"/>. Methods in this class create an Entity Framework
    /// <see cref="EDWEntities"/> context from an existing <see cref="SqlConnection"/> and execute
    /// the corresponding stored procedures within the provided <see cref="SqlTransaction"/>.
    /// </summary>
    public static class DataAccess
    {
        /// <summary>
        /// Executes the stored procedure <c>usp_GetStackLoadPlanFromWorkOrder4B</c> using the supplied
        /// <see cref="SqlConnection"/> and <see cref="SqlTransaction"/>.
        /// </summary>
        /// <param name="conn">
        /// The existing <see cref="SqlConnection"/> to use. This connection must be non-null and will be
        /// opened by the method if it is not already in the <see cref="ConnectionState.Open"/> state.
        /// The connection instance is reused to create an <see cref="EntityConnection"/> for the EF context.
        /// </param>
        /// <param name="tx">
        /// The <see cref="SqlTransaction"/> that will be used by Entity Framework. This parameter must be
        /// non-null and must be associated with the same <see cref="SqlConnection"/> instance passed in
        /// via <paramref name="conn"/>. The method calls <see cref="System.Data.Entity.Database.UseTransaction"/>
        /// so EF operations run in the scope of this transaction.
        /// </param>
        /// <remarks>
        /// - The method creates an <see cref="EntityConnection"/> from <paramref name="conn"/> via
        ///   <c>EfEntityConnectionFactory.FromExistingSqlConnection(conn, "EDWEntities")</c> and constructs
        ///   an <see cref="EDWEntities"/> context with <c>contextOwnsConnection: false</c>. Because the context
        ///   does not own the connection, disposing the context will not close the underlying
        ///   <see cref="SqlConnection"/> instance.
        /// - The method invokes <c>context.usp_GetStackLoadPlanFromWorkOrder4B()</c>, which maps to the
        ///   target stored procedure. The method does not return a result; any results produced by the
        ///   stored procedure should be handled by the EF mapping for that procedure.
        /// - Exceptions thrown by ADO.NET or EF may propagate. This implementation catches all exceptions
        ///   and rethrows the caught exception; note that using <c>throw ex;</c> (as in the current code)
        ///   will reset the original stack trace. Prefer <c>throw;</c> to preserve the original stack trace
        ///   if changing the implementation.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="conn"/> or <paramref name="tx"/> is <c>null</c>.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when <paramref name="tx"/> is not associated with the same <see cref="SqlConnection"/>
        /// instance passed in via <paramref name="conn"/>.
        /// </exception>
        public static void Usp_GetStackLoadPlanFromWorkOrder4B(SqlConnection conn, SqlTransaction tx)
        {
            try
            {
                if (conn == null) throw new ArgumentNullException(nameof(conn));
                if (tx == null) throw new ArgumentNullException(nameof(tx));
                if (!object.ReferenceEquals(tx.Connection, conn))
                    throw new InvalidOperationException("The SqlTransaction must belong to the same SqlConnection instance passed in.");

                if (conn.State != ConnectionState.Open)
                    conn.Open();

                using (EntityConnection econn = EfEntityConnectionFactory.FromExistingSqlConnection(conn, "EDWEntities"))
                using (EDWEntities context = new EDWEntities(econn, contextOwnsConnection: false))
                {
                    context.Database.UseTransaction(tx);
                    context.usp_GetStackLoadPlanFromWorkOrder4B();
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
    }
}
