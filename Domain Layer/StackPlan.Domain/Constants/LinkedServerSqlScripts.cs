namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Repository of T-SQL script templates used when interacting with SQL Server linked servers.
    /// Each member is a constant string containing either a complete query or a template that
    /// must be formatted (for example with the linked server name) before execution.
    ///
    /// Consumers MUST execute these scripts using parameterized <see cref="System.Data.SqlClient.SqlCommand"/>
    /// or equivalent and ensure appropriate permissions on the target SQL Server/linked server.
    /// </summary>
    public static class LinkedServerSqlScripts
    {
        /// <summary>
        /// T-SQL that checks whether a linked server with the supplied name exists on the local instance.
        /// Expects a parameter named <c>@linkedServerName</c>.
        /// Returns a scalar count (0 if the linked server does not exist, >0 if it does).
        /// Usage: execute as a scalar query and pass the linked server name as a parameter.
        /// </summary>
        public const string CheckLinkedServerExists = @"
			SELECT COUNT(1)
			FROM sys.servers
			WHERE name = @linkedServerName;";

        /// <summary>
        /// Template T-SQL used to verify basic communication with a linked server.
        /// The template contains a single format placeholder:
        ///   {0} - the linked server name to place in the four-part identifier.
        ///
        /// The query attempts to select from the remote server's <c>master.sys.databases</c>.
        /// If the linked server is reachable and credentials are valid, the query will return a row.
        /// Usage: <c>string.Format(CheckLinkedServerCommunicationTemplate, linkedServerName)</c>
        /// and execute as a scalar or row-returning query.
        /// </summary>
        public const string CheckLinkedServerCommunicationTemplate = @"
			SELECT TOP (1) 1
			FROM [{0}].[master].[sys].[databases];";

        /// <summary>
        /// Template T-SQL that updates local production records' length fields using data from a linked server.
        ///
        /// Behavior:
        /// - Parses <c>ep.soNum</c> to derive <c>wo_item</c> and <c>wo_lot</c>:
        ///     - <c>wo_item</c> is derived from the left portion of <c>soNum</c> up to the second '-' occurrence.
        ///     - <c>wo_lot</c> is derived as the integer value from the right portion after the final '-'.        
        /// - Updates <c>stackplan.dbo.epicsproduction2</c> rows' <c>length</c> to the remote <c>extrude_len</c>
        ///   and sets <c>doubleLength</c> to 0 when a non-null <c>extrude_len</c> is found.
        ///
        /// Template placeholders:
        ///   {0} - linked server name to insert into the four-part object names used to query the remote server.
        ///
        /// Notes and cautions:
        /// - The template relies on the remote view and the <c>ep.soNum</c> format. If the format differs,
        ///   parsing may fail or produce incorrect matches.
        /// - The template uses <c>TRY_CAST</c> to convert the parsed lot to INT; non-integer lots will result in NULL.
        /// - Execute this statement in a controlled transaction and ensure the executing account has appropriate
        ///   permissions on both the local and linked server objects.
        /// - Prefer running as a scheduled or manually reviewed operation; large updates may impact performance.
        /// </summary>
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
