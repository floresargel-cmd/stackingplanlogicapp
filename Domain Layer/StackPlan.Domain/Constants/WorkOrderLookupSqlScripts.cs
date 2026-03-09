namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script templates for querying work order information from the APEX database.
    /// These templates use parameterized queries and include database name placeholder formatting.
    /// </summary>
    public static class WorkOrderLookupSqlScripts
    {
        /// <summary>
        /// SQL template for retrieving the die number prefix from a work order.
        /// Parses the work order number (format: item-lot) and extracts the die number prefix
        /// by removing any suffix after a hyphen in the die_num field.
        /// </summary>
        /// <remarks>
        /// <para>Parameters:</para>
        /// <list type="bullet">
        /// <item><description>@input: The complete work order number in format "item-lot" (e.g., "ABC123-5")</description></item>
        /// </list>
        /// <para>Format placeholder:</para>
        /// <list type="bullet">
        /// <item><description>{0}: Database name to be replaced at runtime</description></item>
        /// </list>
        /// <para>Returns: The die number prefix (everything before the first hyphen in die_num, or the entire die_num if no hyphen exists)</para>
        /// </remarks>
        public const string SelectDieNumberPrefixTemplate = @"
            DECLARE @newsonum NVARCHAR(50) = @input;
            DECLARE @wo_item NVARCHAR(50) = LEFT(@newsonum, LEN(@newsonum) - CHARINDEX('-', REVERSE(@newsonum)));
            DECLARE @wo_lot INT = CAST(RIGHT(@newsonum, CHARINDEX('-', REVERSE(@newsonum)) - 1) AS INT);

            SELECT TOP (1)
                CASE
                    WHEN CHARINDEX('-', die_num) > 0
                    THEN LEFT(die_num, CHARINDEX('-', die_num) - 1)
                    ELSE die_num
                END AS dienum
            FROM [{0}].[APEX].[dbo].[V_WORKORDER]
            WHERE wo_item = @wo_item
              AND wo_lot = @wo_lot;";

        /// <summary>
        /// SQL template for retrieving the piece count (PCS_NUM) from a work order.
        /// Parses the work order number to extract item and lot components for querying.
        /// </summary>
        /// <remarks>
        /// <para>Parameters:</para>
        /// <list type="bullet">
        /// <item><description>@input: The complete work order number in format "item-lot" (e.g., "ABC123-5")</description></item>
        /// </list>
        /// <para>Format placeholder:</para>
        /// <list type="bullet">
        /// <item><description>{0}: Database name to be replaced at runtime</description></item>
        /// </list>
        /// <para>Returns: The PCS_NUM (piece count) for the specified work order</para>
        /// </remarks>
        public const string SelectPcsNumTemplate = @"
            DECLARE @newsonum NVARCHAR(50) = @input;
            DECLARE @wo_item NVARCHAR(50) = LEFT(@newsonum, LEN(@newsonum) - CHARINDEX('-', REVERSE(@newsonum)));
            DECLARE @wo_lot INT = CAST(RIGHT(@newsonum, CHARINDEX('-', REVERSE(@newsonum)) - 1) AS INT);

            SELECT TOP (1) PCS_NUM
            FROM [{0}].[APEX].[dbo].[V_WORKORDER]
            WHERE wo_item = @wo_item
              AND wo_lot = @wo_lot;";

        /// <summary>
        /// SQL template for retrieving the temper name associated with a work order.
        /// Joins the work order view with the temper table to get the descriptive temper name.
        /// </summary>
        /// <remarks>
        /// <para>Parameters:</para>
        /// <list type="bullet">
        /// <item><description>@woItem: The work order item identifier</description></item>
        /// <item><description>@woLot: The work order lot number</description></item>
        /// </list>
        /// <para>Format placeholder:</para>
        /// <list type="bullet">
        /// <item><description>{0}: Database name to be replaced at runtime</description></item>
        /// </list>
        /// <para>Returns: The temper name from the TEMPER table associated with the specified work order</para>
        /// </remarks>
        public const string SelectTemperNameTemplate = @"
            SELECT TOP (1) t.name AS TemperName
            FROM [{0}].[APEX].[dbo].[V_WORKORDER] w
            INNER JOIN [{0}].[APEX].[dbo].[TEMPER] t
                ON t.id = w.temper_id
            WHERE w.WO_ITEM = @woItem
              AND w.WO_LOT = @woLot;";
    }
}
