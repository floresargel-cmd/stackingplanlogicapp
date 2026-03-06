using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Infrasctructure.Data
{
    public static class SqlParameterMapper
    {
        public static void Add(SqlParameterCollection parameters, string name, SqlDbType type, object value, int size = 0)
        {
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

        public static object DbValue(object value)
        {
            return value ?? DBNull.Value;
        }

        public static object DbValue(DataRow row, string columnName)
        {
            if (row == null)
            {
                throw new ArgumentNullException(nameof(row));
            }

            return string.IsNullOrWhiteSpace(columnName)
                ? throw new ArgumentException("Column name is required.", nameof(columnName))
                : row.Table.Columns.Contains(columnName) && row[columnName] != DBNull.Value
                ? row[columnName]
                : DBNull.Value;
        }
    }
}
