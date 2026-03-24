using StackPlan.Common.Data;
using StackPlan.Domain.Constants;
using System;
using System.Data;
using System.Data.SqlClient;

namespace StackPlan.Common.Infrasctructure.Utilities
{
    public static class LinkedServerValidator
    {
        public static void EnsureLinkedServerExists(
            SqlConnection connection,
            SqlTransaction transaction,
            string linkedServerName) {
            int exists = SqlCommandHelper.ExecuteScalar<int>(
                connection,
                transaction,
                 LinkedServerSqlScripts.CheckLinkedServerExists,
                60,
                parameters =>
                {
                    SqlParameterMapper.Add(parameters, "@linkedServerName", SqlDbType.VarChar, linkedServerName, 128);
                });

            if (exists <= 0)
            {
                throw new InvalidOperationException($"Linked server '{linkedServerName}' does not exist.");
            }
        }
    }
}
