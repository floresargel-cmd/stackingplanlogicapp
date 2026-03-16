using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Common.Data
{
    /// <summary>
    /// Helper methods for creating and adding <see cref="SqlParameter"/> instances to a <see cref="SqlParameterCollection"/>.
    /// </summary>
    public static class SqlParameterMapper
    {
        /// <summary>
        /// Adds a new <see cref="SqlParameter"/> to the supplied <see cref="SqlParameterCollection"/>.
        /// </summary>
        /// <param name="parameters">The target <see cref="SqlParameterCollection"/> to receive the new parameter. Must not be <c>null</c>.</param>
        /// <param name="name">The name of the parameter. Cannot be <c>null</c>, empty, or whitespace. A leading '@' is optional.</param>
        /// <param name="type">The <see cref="SqlDbType"/> of the parameter.</param>
        /// <param name="value">The value to assign to the parameter. If <c>null</c>, <see cref="DBNull.Value"/> will be assigned.</param>
        /// <param name="size">
        /// Optional size for parameter types that require it (for example, <see cref="SqlDbType.VarChar"/>).
        /// When greater than zero the overload <c>parameters.Add(name, type, size)</c> is used.
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="name"/> is <c>null</c>, empty or consists only of white-space characters.</exception>
        /// <remarks>
        /// This method centralizes parameter creation to ensure consistent handling of null values (mapped to <see cref="DBNull.Value"/>)
        /// and optional size-aware overloads. Use this helper to reduce repetitive parameter setup code when creating <see cref="SqlCommand"/> instances.
        /// </remarks>
        /// <example>
        /// <code>
        /// // Add a varchar parameter with explicit size
        /// SqlParameterMapper.Add(command.Parameters, "@Username", SqlDbType.VarChar, username, 50);
        ///
        /// // Add an int parameter (size not required)
        /// SqlParameterMapper.Add(command.Parameters, "@Age", SqlDbType.Int, age);
        /// </code>
        /// </example>
        public static void Add(SqlParameterCollection parameters, string name, SqlDbType type, object value, int size = 0) {
            if (parameters == null)
            {
                throw new ArgumentNullException(nameof(parameters));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Parameter name is required.", nameof(name));
            }

            SqlParameter parameter = size > 0
                ? parameters.Add(name, type, size)
                : parameters.Add(name, type);

            parameter.Value = value ?? DBNull.Value;
        }
    }
}
