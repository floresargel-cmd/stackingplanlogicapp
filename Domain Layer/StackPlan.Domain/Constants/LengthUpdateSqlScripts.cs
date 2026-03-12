namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script templates for updating length-related fields in the production data.
    /// </summary>
    public static class LengthUpdateSqlScripts
    {
        /// <summary>
        /// SQL script template for updating length and doubleLength fields for a specific sales order number.
        /// </summary>
        /// <remarks>
        /// This script performs the following operations:
        /// <list type="bullet">
        /// <item>Parses the soNum field to extract work order item and lot numbers.</item>
        /// <item>Retrieves the extrude_len from the V_WORKORDER view on a linked server.</item>
        /// <item>Updates the length field with the extrude_len value.</item>
        /// <item>Resets the doubleLength field to 0.</item>
        /// </list>
        /// <para>
        /// Template Parameters:
        /// <list type="table">
        /// <item>
        /// <term>{0}</term>
        /// <description>Linked server name to query the APEX database.</description>
        /// </item>
        /// </list>
        /// </para>
        /// <para>
        /// SQL Parameters:
        /// <list type="table">
        /// <item>
        /// <term>@SoNum</term>
        /// <description>The sales order number to update.</description>
        /// </item>
        /// </list>
        /// </para>
        /// </remarks>
        public const string UpdateLengthForSoNumTemplate = @"
            UPDATE ep
            SET ep.length = vw.extrude_len,
                ep.doubleLength = 0
            FROM [StackPlan].[dbo].[epicsProduction2] ep
            CROSS APPLY
            (
                SELECT
                    LEFT(ep.soNum, CHARINDEX('-', ep.soNum) + CHARINDEX('-', STUFF(ep.soNum, 1, CHARINDEX('-', ep.soNum), '')) - 1) AS wo_item,
                    TRY_CAST(RIGHT(ep.soNum, CHARINDEX('-', REVERSE(ep.soNum)) - 1) AS INT) AS wo_lot
            ) parsed
            OUTER APPLY
            (
                SELECT TOP 1 extrude_len
                FROM [{0}].[APEX].[dbo].[V_WORKORDER] vw
                WHERE vw.wo_item = parsed.wo_item
                  AND vw.wo_lot = parsed.wo_lot
            ) vw
            WHERE vw.extrude_len IS NOT NULL
              AND ep.soNum = @SoNum;";
    }
}
