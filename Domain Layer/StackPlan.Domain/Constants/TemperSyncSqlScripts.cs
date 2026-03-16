namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides raw SQL script templates used to synchronize "temper" information
    /// between the APEX database and the StackPlan database.
    /// </summary>
    /// <remarks>
    /// These templates contain parameter placeholders for use with parameterized
    /// commands (e.g., ADO.NET <c>SqlCommand</c>) and, where indicated, a database
    /// name placeholder (<c>{0}</c>) that must be replaced (for example with
    /// <c>string.Format</c>) before executing.
    /// Use parameterized queries to avoid SQL injection and run updates inside
    /// appropriate transactions when required.
    /// </remarks>
    public static class TemperSyncSqlScripts
    {
        /// <summary>
        /// SQL template to retrieve the top matching temper name from the APEX
        /// work order view joined to the TEMPER table.
        /// </summary>
        /// <remarks>
        /// - Replace <c>{0}</c> with the APEX database name (for example,
        ///   <c>string.Format(SelectTemperNameTemplate, "APEX_DB_NAME")</c>).
        /// - Expected SQL parameters:
        ///   - <c>@woItem</c>: work order item identifier to filter <c>V_WORKORDER</c>.
        ///   - <c>@woLot</c>: work order lot identifier to filter <c>V_WORKORDER</c>.
        /// - The query returns a single column named <c>TemperName</c>.
        /// </remarks>
        public const string SelectTemperNameTemplate = @"
SELECT TOP 1 t.name AS TemperName
FROM [{0}].[APEX].[dbo].[V_WORKORDER] w
INNER JOIN [{0}].[APEX].[dbo].[TEMPER] t
    ON t.id = w.temper_id
WHERE w.WO_ITEM = @woItem
  AND w.WO_LOT = @woLot;";

        /// <summary>
        /// SQL statement to update the <c>temper</c> column for a current job row
        /// in the StackPlan <c>epicsProduction2</c> table.
        /// </summary>
        /// <remarks>
        /// - This statement targets the fixed database/schema/table:
        ///   <c>[StackPlan].[dbo].[epicsProduction2]</c>.
        /// - Expected SQL parameters:
        ///   - <c>@temper</c>: new temper value to set.
        ///   - <c>@sonum</c>: sales order / job number to identify the row.
        ///   - <c>@die</c>: die identifier to identify the row.
        ///   - <c>@pressNum</c>: press number to identify the row.
        /// - Execute using a parameterized command and consider wrapping the
        ///   update in a transaction to ensure consistency.
        /// </remarks>
        public const string UpdateTemperForCurrentJob = @"
UPDATE [StackPlan].[dbo].[epicsProduction2]
SET temper = @temper
WHERE sonum = @sonum
  AND DIE = @die
  AND pressNum = @pressNum;";
    }
}
