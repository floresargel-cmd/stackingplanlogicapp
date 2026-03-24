namespace StackPlan.Domain.Constants
{
    public static class LayerLookupSqlScripts
    {
        public const string SelectLayerPcsSumsTemplate = @"
            SELECT
                layer,
                SUM(ISNULL(PCS, 0)) AS SumPCS
            FROM [{0}].[APEX].[dbo].[LAYER]
            WHERE BASKET_ID = @basketId
              AND SAW_JOB_ID = @layerId
            GROUP BY layer
            ORDER BY layer DESC;";
    }
}
