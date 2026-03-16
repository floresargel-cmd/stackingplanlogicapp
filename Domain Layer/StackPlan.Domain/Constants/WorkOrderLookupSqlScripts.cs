namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// SQL script templates used to look up work order related information from the APEX view <c>V_WORKORDER</c>.
    /// </summary>
    /// <remarks>
    /// Each template is a SQL batch that expects:
    /// - The database name to be injected into the template using <c>string.Format(template, databaseName)</c>.
    /// - A parameter named <c>@input</c> supplied by the caller; <c>@input</c> must be a work order "newsonum" in the format
    ///   <c>&lt;wo_item&gt;-&lt;wo_lot&gt;</c> (for example: <c>ITEM123-10</c>).
    ///
    /// The scripts extract <c>wo_item</c> and <c>wo_lot</c> from <c>@input</c> and query the view for the first matching row
    /// (<c>TOP (1)</c>). Callers must use parameterized commands for <c>@input</c> and ensure the database name is validated
    /// before formatting into the template (object names cannot be parameterized).
    /// </remarks>
    public static class WorkOrderLookupSqlScripts
    {
        /// <summary>
        /// SQL template that returns the die number prefix (the portion of <c>die_num</c> before any '-' character)
        /// for the work order identified by the supplied <c>@input</c>.
        /// </summary>
        /// <remarks>
        /// Behavior details:
        /// - Extracts <c>wo_item</c> and <c>wo_lot</c> from <c>@input</c>.
        /// - Queries <c>[{0}].APEX.dbo.V_WORKORDER</c> for <c>wo_item</c> and <c>wo_lot</c>.
        /// - Returns a single column named <c>dienum</c> containing either:
        ///   - the substring of <c>die_num</c> before the first '-', or
        ///   - the entire <c>die_num</c> if no '-' exists.
        /// - Uses <c>SELECT TOP (1)</c>; if multiple rows exist, only the first is returned.
        ///
        /// Example usage:
        /// <code>
        /// var sql = string.Format(WorkOrderLookupSqlScripts.SelectDieNumberPrefixTemplate, databaseName);
        /// using (var cmd = new SqlCommand(sql, conn))
        /// {
        ///     cmd.Parameters.AddWithValue("@input", newsonum); // newsonum like "ITEM123-10"
        ///     var result = cmd.ExecuteScalar();
        /// }
        /// </code>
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
        /// SQL template that returns the <c>PCS_NUM</c> value for the work order identified by the supplied <c>@input</c>.
        /// </summary>
        /// <remarks>
        /// Behavior details:
        /// - Extracts <c>wo_item</c> and <c>wo_lot</c> from <c>@input</c>.
        /// - Queries <c>[{0}].APEX.dbo.V_WORKORDER</c> for <c>wo_item</c> and <c>wo_lot</c>.
        /// - Returns a single column <c>PCS_NUM</c> from the first matching row (<c>TOP (1)</c>).
        ///
        /// Example usage:
        /// <code>
        /// var sql = string.Format(WorkOrderLookupSqlScripts.SelectPcsNumTemplate, databaseName);
        /// using (var cmd = new SqlCommand(sql, conn))
        /// {
        ///     cmd.Parameters.AddWithValue("@input", newsonum);
        ///     var pcsNum = cmd.ExecuteScalar();
        /// }
        /// </code>
        /// </remarks>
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
