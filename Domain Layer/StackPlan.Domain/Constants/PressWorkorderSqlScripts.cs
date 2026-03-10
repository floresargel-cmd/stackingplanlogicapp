namespace StackPlan.Domain.Constants
{
    /// <summary>
    /// Contains SQL script templates for managing press work orders synchronization operations.
    /// </summary>
    public static class PressWorkorderSqlScripts
    {
        /// <summary>
        /// SQL template for synchronizing press work orders from APEX database to StackPlan database.
        /// Inserts new work orders into the epicsProduction2 table while avoiding duplicates.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This script performs the following operations:
        /// </para>
        /// <list type="bullet">
        /// <item>
        /// <description>Retrieves ready work orders from APEX database with status IDs 1 or 40</description>
        /// </item>
        /// <item>
        /// <description>Generates unique production order numbers per press using sequential numbering</description>
        /// </item>
        /// <item>
        /// <description>Joins with DIE and TEMPER tables to get related information</description>
        /// </item>
        /// <item>
        /// <description>Prevents duplicate entries by checking existing sonum, pressnum, and die combinations</description>
        /// </item>
        /// <item>
        /// <description>Orders results by ready date (READY_DT) for chronological insertion</description>
        /// </item>
        /// </list>
        /// <para>
        /// <strong>Template Parameters:</strong>
        /// </para>
        /// <list type="table">
        /// <item>
        /// <term>{0}</term>
        /// <description>The APEX database name/server identifier to be formatted into the query</description>
        /// </item>
        /// </list>
        /// <para>
        /// <strong>Target Columns:</strong> sonum (work order identifier), pressnum (press ID),
        /// die (die name), productionOrder (sequential order number), totalQuantity (piece count),
        /// length (piece length), temper (temper type)
        /// </para>
        /// </remarks>
        public const string SyncPressWorkordersTemplate = @"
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
            (wo.wo_item + '-' + CAST(wo.wo_lot AS VARCHAR(50))) AS sonum,
            wo.press_id AS pressnum,
            die.name AS die,
            (
                SELECT COALESCE(MAX(ep.productionOrder), 0) + 1
                FROM [StackPlan].[dbo].[epicsProduction2] ep
                WHERE ep.pressnum = wo.press_id
            ) AS productionOrder,
            wo.pcs_num,
            wo.pcs_len,
            temper.name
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
        ORDER BY wo.READY_DT;";
    }
}
