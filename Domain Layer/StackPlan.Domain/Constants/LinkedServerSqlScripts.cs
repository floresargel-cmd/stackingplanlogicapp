namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script templates for linked server operations.
    /// </summary>
    public static class LinkedServerSqlScripts
    {
        /// <summary>
        /// SQL query to check if a linked server exists in the SQL Server instance.
        /// </summary>
        /// <remarks>
        /// Expects a parameter: @linkedServerName (string) - The name of the linked server to check.
        /// Returns the count of matching servers (0 if not exists, 1 if exists).
        /// </remarks>
        public const string CheckLinkedServerExists = @"
			SELECT COUNT(1)
			FROM sys.servers
			WHERE name = @linkedServerName;";

        /// <summary>
        /// SQL query template to verify communication with a linked server.
        /// </summary>
        /// <remarks>
        /// This is a template string that requires string formatting.
        /// Parameter {0} should be replaced with the linked server name.
        /// Tests connectivity by attempting to query the master database on the linked server.
        /// Returns 1 if communication is successful, otherwise throws an exception.
        /// </remarks>
        public const string CheckLinkedServerCommunicationTemplate = @"
			SELECT TOP (1) 1
			FROM [{0}].[master].[sys].[databases];";

        /// <summary>
        /// SQL query template to update extrusion lengths from a linked server's work order data.
        /// </summary>
        /// <remarks>
        /// This is a template string that requires string formatting.
        /// Parameter {0} should be replaced with the linked server name.
        /// Updates the epicsproduction2 table by:
        /// <list type="bullet">
        /// <item>Parsing the soNum field to extract work order item and lot numbers</item>
        /// <item>Retrieving extrusion length from the APEX database's V_WORKORDER view on the linked server</item>
        /// <item>Setting the length field to the retrieved extrude_len value</item>
        /// <item>Resetting the doubleLength field to 0</item>
        /// </list>
        /// Only updates records where a matching work order with a valid extrusion length is found.
        /// </remarks>
        public const string UpdateLengthFromLinkedServerTemplate = @"
			UPDATE ep
			SET
				ep.length = vw.extrude_len,
				ep.doubleLength = 0
			FROM stackplan.dbo.epicsproduction2 ep
			CROSS APPLY
			(
				SELECT
					LEFT(ep.soNum, CHARINDEX('-', ep.soNum) + CHARINDEX('-', STUFF(ep.soNum, 1, CHARINDEX('-', ep.soNum), '')) - 1) AS wo_item,
					TRY_CAST(RIGHT(ep.soNum, CHARINDEX('-', REVERSE(ep.soNum)) - 1) AS INT) AS wo_lot
			) parsed
			OUTER APPLY
			(
				SELECT TOP (1) extrude_len
				FROM [{0}].[APEX].[dbo].[V_WORKORDER] vw
				WHERE vw.wo_item = parsed.wo_item
				  AND vw.wo_lot = parsed.wo_lot
			) vw
			WHERE vw.extrude_len IS NOT NULL;";
    }
}
