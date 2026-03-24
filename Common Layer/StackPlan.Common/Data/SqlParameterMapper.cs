using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Common.Data
{
    /// <summary>
    /// Provides utility methods for adding parameters to a <see cref="SqlParameterCollection"/>.
    /// </summary>
    public static class SqlParameterMapper
    {
        /// <summary>
        /// Adds a parameter to the specified <see cref="SqlParameterCollection"/> with the given name, type, value, and optional size.
        /// </summary>
        /// <param name="parameters">The <see cref="SqlParameterCollection"/> to which the parameter will be added.</param>
        /// <param name="name">The name of the parameter.</param>
        /// <param name="type">The SQL data type of the parameter.</param>
        /// <param name="value">The value of the parameter. If <c>null</c>, <see cref="DBNull.Value"/> is used.</param>
        /// <param name="size">The size of the parameter. If zero or less, the size is not set.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="parameters"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException">Thrown if <paramref name="name"/> is null, empty, or whitespace.</exception>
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
