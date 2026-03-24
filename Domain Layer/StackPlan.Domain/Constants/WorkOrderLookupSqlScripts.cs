namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script templates for work order lookups in the APEX database.
    /// </summary>
    public static class WorkOrderLookupSqlScripts
    {
        /// <summary>
        /// SQL template to select the die number prefix for a given work order.
        /// <para>
        /// Usage: Format the template with the database name, then execute with an <c>@input</c> parameter containing the work order number.
        /// </para>
        /// <para>
        /// The script extracts <c>wo_item</c> and <c>wo_lot</c> from the input, then queries <c>V_WORKORDER</c> for the die number.
        /// If the die number contains a dash, only the prefix before the dash is returned; otherwise, the full die number is returned.
        /// </para>
        /// </summary>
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
        /// SQL template to select the PCS_NUM (piece number) for a given work order.
        /// <para>
        /// Usage: Format the template with the database name, then execute with an <c>@input</c> parameter containing the work order number.
        /// </para>
        /// <para>
        /// The script extracts <c>wo_item</c> and <c>wo_lot</c> from the input, then queries <c>V_WORKORDER</c> for the <c>PCS_NUM</c> value.
        /// </para>
        /// </summary>
        public const string SelectPcsNumTemplate = @"
            DECLARE @newsonum NVARCHAR(50) = @input;
            DECLARE @wo_item NVARCHAR(50) = LEFT(@newsonum, LEN(@newsonum) - CHARINDEX('-', REVERSE(@newsonum)));
            DECLARE @wo_lot INT = CAST(RIGHT(@newsonum, CHARINDEX('-', REVERSE(@newsonum)) - 1) AS INT);

            SELECT TOP (1) PCS_NUM
            FROM [{0}].[APEX].[dbo].[V_WORKORDER]
            WHERE wo_item = @wo_item
              AND wo_lot = @wo_lot;";
    }
}
