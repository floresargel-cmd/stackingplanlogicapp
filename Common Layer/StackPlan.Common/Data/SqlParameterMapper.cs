using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Common.Data
{
    public static class SqlParameterMapper
    {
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
