using System;
using System.Configuration;
using System.Data.Entity.Core.EntityClient;
using System.Data.Entity.Core.Metadata.Edm;
using System.Data.SqlClient;

namespace DB.Entities
{
    public static  class EfEntityConnectionFactory
    {
        public static EntityConnection FromExistingSqlConnection(SqlConnection sqlConn, string efConnectionStringName)
        {
            if (sqlConn == null) throw new ArgumentNullException(nameof(sqlConn));

            ConnectionStringSettings cs = ConfigurationManager.ConnectionStrings[efConnectionStringName];
            if (cs == null)
                throw new InvalidOperationException(
                    "Missing EF connection string '" + efConnectionStringName + "' in the STARTUP project's App.config.");

            // Parse the EF (EntityClient) connection string
            var efBuilder = new EntityConnectionStringBuilder(cs.ConnectionString);

            // Build a MetadataWorkspace from the same assembly that contains your EDMX context
            // Replace DB.Entities.EDWEntities with your real context type if different
            var workspace = new MetadataWorkspace(
                efBuilder.Metadata.Split('|'),
                new[] { typeof(DB.Entities.EDWEntities).Assembly }
            );

            // Create EntityConnection that REUSES the SAME SqlConnection instance (does NOT own it)
            return new EntityConnection(workspace, sqlConn, false);
        }
    }
}
