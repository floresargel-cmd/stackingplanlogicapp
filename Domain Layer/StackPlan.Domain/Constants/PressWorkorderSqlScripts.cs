namespace StackPlan.Domain.Constants
{
    public static class PressWorkorderSqlScripts
    {
        public const string SyncPressWorkordersTemplate = @"
            WITH SourceRows AS
            (
                SELECT
                    (wo.wo_item + '-' + CAST(wo.wo_lot AS VARCHAR(50))) AS sonum,
                    wo.press_id AS pressnum,
                    die.name AS die,
                    wo.pcs_num AS totalQuantity,
                    wo.pcs_len AS length,
                    temper.name AS temper,
                    wo.READY_DT,
                    ROW_NUMBER() OVER
                    (
                        PARTITION BY wo.press_id
                        ORDER BY wo.READY_DT, wo.id
                    ) AS rn
                FROM [{0}].[APEX].[dbo].[V_WORKORDER_INFO] info
                INNER JOIN [{0}].[APEX].[dbo].[WORKORDER] wo
                    ON wo.id = info.id
                LEFT JOIN [{0}].[APEX].[dbo].[DIE] die
                    ON wo.die_id = die.id
                LEFT JOIN [{0}].[APEX].[dbo].[TEMPER] temper
                    ON wo.temper_id = temper.id
                WHERE wo.READY = '1'
                  AND wo.WORKORDER_STATUS_ID IN ('1', '40')
                  AND NOT EXISTS
                  (
                      SELECT 1
                      FROM [StackPlan].[dbo].[epicsProduction2] ep
                      WHERE ep.sonum = (wo.wo_item + '-' + CAST(wo.wo_lot AS VARCHAR(50)))
                        AND ep.pressnum = wo.press_id
                        AND ep.die = die.name
                  )
            ),
            CurrentMaxOrder AS
            (
                SELECT
                    pressnum,
                    COALESCE(MAX(productionOrder), 0) AS MaxProductionOrder
                FROM [StackPlan].[dbo].[epicsProduction2]
                GROUP BY pressnum
            )
            INSERT INTO [StackPlan].[dbo].[epicsProduction2]
            (
                sonum,
                pressnum,
                die,
                productionOrder,
                totalQuantity,
                length,
                temper
            )
            SELECT
                s.sonum,
                s.pressnum,
                s.die,
                COALESCE(m.MaxProductionOrder, 0) + s.rn AS productionOrder,
                s.totalQuantity,
                s.length,
                s.temper
            FROM SourceRows s
            LEFT JOIN CurrentMaxOrder m
                ON s.pressnum = m.pressnum
            ORDER BY s.READY_DT;";
    }
}
