namespace StackPlan.Domain.Constants
{
    public static class ExtrusionLookupSqlScripts
    {
        public const string SelectLatestStartedExtrusionJobTemplate = @"
            SELECT TOP (1)
                wo.wo_item,
                wo.wo_lot,
                (wo.wo_item + '-' + CAST(wo.wo_lot AS VARCHAR(50))) AS soNum,
                wo.pcs_num,
                die.name AS die_name,
                temper.name AS temper_name
            FROM [{0}].[APEX].[dbo].[V_WORKORDER_INFO] info
            INNER JOIN [{0}].[APEX].[dbo].[V_WORKORDER] wo
                ON wo.id = info.id
            LEFT JOIN [{0}].[APEX].[dbo].[DIE] die
                ON wo.die_id = die.id
            LEFT JOIN [{0}].[APEX].[dbo].[TEMPER] temper
                ON wo.temper_id = temper.id
            WHERE info.workorder_status_name = 'STARTED'
            ORDER BY wo.id DESC;";
    }
}
