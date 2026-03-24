namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Provides SQL script templates for operations related to temper synchronization in the StackPlan domain.
    /// </summary>
    public static class TemperSyncSqlScripts
    {
        /// <summary>
        /// SQL template to select the temper name for a specific work order item and lot.
        /// The template expects a database name as a format argument and uses parameters <c>@woItem</c> and <c>@woLot</c>.
        /// </summary>
        public const string SelectTemperNameTemplate = @"
SELECT TOP 1 t.name AS TemperName
FROM [{0}].[APEX].[dbo].[V_WORKORDER] w
INNER JOIN [{0}].[APEX].[dbo].[TEMPER] t
    ON t.id = w.temper_id
WHERE w.WO_ITEM = @woItem
  AND w.WO_LOT = @woLot;";

        /// <summary>
        /// SQL script to upsert (insert or update) the temper value for the current job in the <c>epicsProduction2</c> table.
        /// Uses a MERGE statement to update the <c>temper</c> column if a match is found, or insert a new row otherwise.
        /// Expects parameters: <c>@sonum</c>, <c>@die</c>, <c>@pressNum</c>, and <c>@temper</c>.
        /// </summary>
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
