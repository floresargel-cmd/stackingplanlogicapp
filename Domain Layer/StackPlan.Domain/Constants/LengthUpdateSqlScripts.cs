namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script templates related to updating length information in the epicsProduction2 table.
    /// </summary>
    public static class LengthUpdateSqlScripts
    {
        /// <summary>
        /// SQL script template for updating the <c>length</c> and <c>doubleLength</c> fields in the <c>epicsProduction2</c> table
        /// for a specific sales order number (<c>soNum</c>).
        /// <para>
        /// The script:
        /// <list type="bullet">
        /// <item>
        /// <description>Parses the <c>soNum</c> to extract <c>wo_item</c> and <c>wo_lot</c> values.</description>
        /// </item>
        /// <item>
        /// <description>Joins with the <c>V_WORKORDER</c> view in the specified APEX database to retrieve the <c>extrude_len</c> value.</description>
        /// </item>
        /// <item>
        /// <description>Updates the <c>length</c> field with <c>extrude_len</c> and sets <c>doubleLength</c> to 0 for the matching <c>soNum</c>.</description>
        /// </item>
        /// </list>
        /// </para>
        /// <para>
        /// The template expects a database name to be provided for the APEX database (as <c>{0}</c>), and a parameter <c>@SoNum</c> for the sales order number.
        /// </para>
        /// </summary>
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
