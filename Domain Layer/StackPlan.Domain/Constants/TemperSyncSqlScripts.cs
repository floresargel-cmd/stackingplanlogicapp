namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains constant SQL scripts used by the temper synchronization workflow
    /// to look up temper names from a press-specific APEX source database and
    /// upsert them into the local <c>StackPlan</c> production table.
    /// </summary>
    public static class TemperSyncSqlScripts
    {
        /// <summary>
        /// A parameterized SQL query template that retrieves the top 1 temper name
        /// from the APEX <c>V_WORKORDER</c> view joined with the <c>TEMPER</c> table.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The placeholder <c>{0}</c> must be replaced (via <see cref="string.Format(string, object)"/>)
        /// with a sanitized press server name to form the fully-qualified linked-server reference
        /// (e.g., <c>[ServerName].[APEX].[dbo]</c>).
        /// </para>
        /// <para>
        /// Expected SQL parameters:
        /// <list type="bullet">
        ///   <item>
        ///     <term>@woItem</term>
        ///     <description>The work-order item identifier (VarChar).</description>
        ///   </item>
        ///   <item>
        ///     <term>@woLot</term>
        ///     <description>The work-order lot number (Int).</description>
        ///   </item>
        /// </list>
        /// </para>
        /// </remarks>
        public const string SelectTemperNameTemplate = @"
SELECT TOP 1 t.name AS TemperName
FROM [{0}].[APEX].[dbo].[V_WORKORDER] w
INNER JOIN [{0}].[APEX].[dbo].[TEMPER] t
    ON t.id = w.temper_id
WHERE w.WO_ITEM = @woItem
  AND w.WO_LOT = @woLot;";

        /// <summary>
        /// A parameterized SQL <c>MERGE</c> statement that upserts a temper value into the
        /// <c>[StackPlan].[dbo].[epicsProduction2]</c> table for the current job.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The statement matches on the composite key (<c>sonum</c>, <c>die</c>, <c>pressNum</c>).
        /// When a matching row exists the <c>temper</c> column is updated; otherwise a new row is inserted.
        /// </para>
        /// <para>
        /// Expected SQL parameters:
        /// <list type="bullet">
        ///   <item>
        ///     <term>@sonum</term>
        ///     <description>The sales-order number (VarChar).</description>
        ///   </item>
        ///   <item>
        ///     <term>@die</term>
        ///     <description>The die identifier (VarChar).</description>
        ///   </item>
        ///   <item>
        ///     <term>@pressNum</term>
        ///     <description>The press number (Int).</description>
        ///   </item>
        ///   <item>
        ///     <term>@temper</term>
        ///     <description>The temper name to insert or update (VarChar).</description>
        ///   </item>
        /// </list>
        /// </para>
        /// </remarks>
        public const string UpsertTemperForCurrentJob = @"
MERGE [StackPlan].[dbo].[epicsProduction2] AS target
USING (
    SELECT 
        @sonum AS sonum,
        @die AS die,
        @pressNum AS pressNum,
        @temper AS temper
) AS source
ON target.sonum = source.sonum
   AND target.die = source.die
   AND target.pressNum = source.pressNum

WHEN MATCHED THEN
    UPDATE SET temper = source.temper

WHEN NOT MATCHED THEN
    INSERT (sonum, die, pressNum, temper)
    VALUES (source.sonum, source.die, source.pressNum, source.temper);";
    }
}
