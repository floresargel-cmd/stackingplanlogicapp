namespace StackPlan.Domain.Constants
{
    public static class TemperSyncSqlScripts
    {
        public const string SelectTemperNameTemplate = @"
SELECT TOP 1 t.name AS TemperName
FROM [{0}].[APEX].[dbo].[V_WORKORDER] w
INNER JOIN [{0}].[APEX].[dbo].[TEMPER] t
    ON t.id = w.temper_id
WHERE w.WO_ITEM = @woItem
  AND w.WO_LOT = @woLot;";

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
