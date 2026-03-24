namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script templates for operations involving SQL Server linked servers.
    /// </summary>
    public static class LinkedServerSqlScripts
    {
        /// <summary>
        /// SQL script to check if a linked server with the specified name exists.
        /// Expects a parameter: <c>@linkedServerName</c>.
        /// Returns the count of servers matching the name.
        /// </summary>
        public const string CheckLinkedServerExists = @"
			SELECT COUNT(1)
			FROM sys.servers
			WHERE name = @linkedServerName;";

        /// <summary>
        /// SQL script template to test communication with a linked server.
        /// The template expects the linked server name as a format argument (<c>{0}</c>).
        /// Attempts to select a value from the master database on the linked server.
        /// </summary>
        public const string CheckLinkedServerCommunicationTemplate = @"
			SELECT TOP (1) 1
			FROM [{0}].[master].[sys].[databases];";

        /// <summary>
        /// SQL script template to update the <c>length</c> and <c>doubleLength</c> fields in the <c>epicsproduction2</c> table
        /// using data from a linked server's <c>V_WORKORDER</c> view.
        /// The template expects the linked server name as a format argument (<c>{0}</c>).
        /// </summary>
        /// <remarks>
        /// - Parses <c>soNum</c> to extract <c>wo_item</c> and <c>wo_lot</c>.
        /// - Joins with the linked server's <c>V_WORKORDER</c> to retrieve <c>extrude_len</c>.
        /// - Updates <c>ep.length</c> with <c>extrude_len</c> and sets <c>ep.doubleLength</c> to 0 where applicable.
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
