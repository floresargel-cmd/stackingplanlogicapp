namespace StackPlan.Domain.Constants
{
    public static class LinkedServerSqlScripts
    {
        public const string CheckLinkedServerExists = @"
			SELECT COUNT(1)
			FROM sys.servers
			WHERE name = @linkedServerName;";

        public const string CheckLinkedServerCommunicationTemplate = @"
			SELECT TOP (1) 1
			FROM [{0}].[master].[sys].[databases];";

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
