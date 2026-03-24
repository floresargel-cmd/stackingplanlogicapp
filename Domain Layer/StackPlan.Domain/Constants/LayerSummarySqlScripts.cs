namespace StackPlan.Domain.Constants
{
    public static class LayerSummarySqlScripts
    {
        public const string SelectGroupedLayersTemplate = @"
WITH LayerGrouped AS
(
    SELECT
        MAX(id) AS id,
        layer,
        basket_id,
        SUM(pcs) AS total_pcs
    FROM [{0}].[APEX].[dbo].[LAYER]
    WHERE saw_job_id = @sawjob
    GROUP BY layer, basket_id
),
Numbered AS
(
    SELECT
        *,
        (ROW_NUMBER() OVER (PARTITION BY basket_id ORDER BY layer) - 1) AS Ln_basket,
        @sonum AS sonum,
        @dienumber AS dienumber
    FROM LayerGrouped
)
SELECT
    sonum,
    dienumber,
    id,
    layer,
    basket_id,
    total_pcs,
    Ln_basket
FROM Numbered
ORDER BY id DESC;";

        public const string UpsertLayerSummary = @"
IF EXISTS
(
    SELECT 1
    FROM [StackPlan].[dbo].[LayerSummary]
    WHERE sonum = @sonum
      AND dienumber = @dienumber
      AND basket_id = @basket_id
      AND Ln_basket = @ln_basket
)
BEGIN
    UPDATE [StackPlan].[dbo].[LayerSummary]
    SET total_pcs = @total_pcs,
        id = @id,
        layer = @layer,
        sawjob = @sawjob,
        pressnum = @pressnum
    WHERE sonum = @sonum
      AND dienumber = @dienumber
      AND basket_id = @basket_id
      AND Ln_basket = @ln_basket
END
ELSE
BEGIN
    INSERT INTO [StackPlan].[dbo].[LayerSummary]
    (
        sonum,
        dienumber,
        id,
        layer,
        basket_id,
        total_pcs,
        Ln_basket,
        sawjob,
        pressnum
    )
    VALUES
    (
        @sonum,
        @dienumber,
        @id,
        @layer,
        @basket_id,
        @total_pcs,
        @ln_basket,
        @sawjob,
        @pressnum
    )
END";
    }
}
