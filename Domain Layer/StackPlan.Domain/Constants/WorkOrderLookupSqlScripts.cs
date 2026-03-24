namespace StackPlan.Domain.Constants
{
    public static class WorkOrderLookupSqlScripts
    {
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
